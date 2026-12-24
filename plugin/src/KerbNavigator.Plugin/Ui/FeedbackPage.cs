using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using KerbNavigator.Domain;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;
using UnityEngine.Networking;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// «Сообщить о проблеме» и отзыв с оценкой (2026-12-24, просьба автора): своя страница в настройках, отправка в
    /// Google Форму прямо из игры. Писать issue на GitHub игроку неудобно, а форма отзыва открывалась в браузере.
    /// Без нажатия «Отправить» мод ничего не шлёт. Рисование только ставит намерения, всё меняет <see cref="Update"/>.
    /// </summary>
    internal sealed class FeedbackPage
    {
        private enum Kind
        {
            Report,
            Review
        }

        /// <summary>
        /// Форма отчётов: адрес <c>.../viewform</c> и номера полей. Пока адрес пуст, кнопки «Сообщить о проблеме» в
        /// окне нет. Форму и номера даёт скрипт <c>tools/report-form.gs</c>.
        /// </summary>
        private const string ReportForm = 
            "https://docs.google.com/forms/d/e/1FAIpQLSfErsk8Yrj0Bkzm1kUDKSMDLaJubwAmNyA9sL1q7_Pf7RDgQQ/viewform";
        private const string ModEntry = "entry.613217954";
        private const string VersionEntry = "entry.1592959492";
        private const string GameEntry = "entry.384337917";
        private const string LanguageEntry = "entry.805984916";
        private const string TextEntry = "entry.2011149783";
        private const string ContactEntry = "entry.434302178";
        private const string LogEntry = "entry.33059440";

        /// <summary>Имя мода в отчёте: та же форма потом примет Igni и Relic.</summary>
        private const string ModName = "Kerb Navigator";

        private const string TextName = "feedbackText";
        private const string ContactName = "feedbackContact";
        private const int TextLimit = 4000;
        private const int TimeoutSeconds = 30;
        private const float StarSize = 36f;

        /// <summary>Конца журнала такой длины хватает на тысячи строк мода, а читается он мгновенно.</summary>
        private const int LogTailBytes = 4 * 1024 * 1024;

        private static readonly Color Dim = new Color(1f, 1f, 1f, 0.25f);

        private bool _open;
        private Kind _kind;
        private Vector2 _scroll;
        private bool _typing;

        private string _report = string.Empty;
        private string _contact = string.Empty;
        private string _review = string.Empty;
        private bool _attach = true;
        private int _score;

        private int? _pendingScore;
        private bool _toggleAttach;
        private bool _send;
        private bool _back;

        private UnityWebRequest _request;
        private Kind _sentKind;

        /// <summary>Ключ строки под кнопкой; <c>null</c> - ничего.</summary>
        private string _status;

        private Texture2D _star;
        private GUIStyle _area;
        private GUIStyle _field;
        private WindowStyles _areaOf;
        private static string _version;

        public static bool ReportConfigured
        {
            get { return FeedbackPost.Endpoint(ReportForm).Length > 0; }
        }

        public bool Open
        {
            get { return _open; }
        }

        public bool Typing
        {
            get { return _open && _typing; }
        }

        /// <summary>Не из отрисовки: из Update хозяина и после окна оценки.</summary>
        public void ShowReport()
        {
            Show(Kind.Report);
        }

        public void ShowReview(int score)
        {
            Show(Kind.Review);
            if (score > 0)
            {
                _score = score;
            }
        }

        private void Show(Kind kind)
        {
            _open = true;
            _kind = kind;
            _scroll = Vector2.zero;
            if (_request == null)
            {
                _status = null;
            }
        }

        /// <summary>Набранное остаётся до перезапуска игры: окно закрывают и случайно.</summary>
        public void Close()
        {
            _open = false;
            _typing = false;
            _back = false;
            _send = false;
        }

        /// <summary>Каждый кадр, и при закрытом окне: ответ на отправку приходит позже.</summary>
        public void Update()
        {
            if (_request != null && _request.isDone)
            {
                Finish();
            }
            if (_pendingScore.HasValue)
            {
                _score = _pendingScore.Value;
                _pendingScore = null;
            }
            if (_toggleAttach)
            {
                _toggleAttach = false;
                _attach = !_attach;
            }
            if (_send)
            {
                _send = false;
                Send();
            }
            if (_back)
            {
                Close();
                // Поле под фокусом с закрытой страницы держало бы клавиатуру.
                GUIUtility.keyboardControl = 0;
            }
        }

        private void Send()
        {
            if (_request != null)
            {
                return;
            }
            try
            {
                string url;
                List<KeyValuePair<string, string>> fields;
                if (_kind == Kind.Report)
                {
                    url = FeedbackPost.Endpoint(ReportForm);
                    fields = ReportFields();
                }
                else
                {
                    RatingPrompt.FormInfo form = RatingPrompt.Form;
                    url = FeedbackPost.Endpoint(form.Url);
                    fields = new List<KeyValuePair<string, string>>
                    {
                        Field(form.ScoreEntry, _score.ToString()),
                        Field(form.ReviewEntry, _review.Trim()),
                        Field(form.VersionEntry, RatingPrompt.Version()),
                    };
                }
                byte[] body = new UTF8Encoding(false).GetBytes(FeedbackPost.Body(fields));
                _request = new UnityWebRequest(url, "POST");
                _request.uploadHandler = new UploadHandlerRaw(body);
                _request.downloadHandler = new DownloadHandlerBuffer();
                _request.SetRequestHeader("Content-Type", "application/x-www-form-urlencoded");
                // Форма с обязательным входом ответила бы переадресацией на вход: это не «отправлено».
                _request.redirectLimit = 0;
                _request.timeout = TimeoutSeconds;
                _request.SendWebRequest();
                _sentKind = _kind;
                _status = "sending";
                Debug.Log("[KerbNavigator] сообщение автору: отправляю, байт " + body.Length);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] сообщение автору не отправилось: " + e);
                Abort();
                _status = "failed";
            }
        }

        private void Finish()
        {
            long code = _request.responseCode;
            string error = _request.error;
            bool ok = code == 200 && string.IsNullOrEmpty(error);
            Abort();
            Debug.Log("[KerbNavigator] сообщение автору: статус " + code + (ok ? "" : ", " + error));
            _status = ok ? "sent" : "failed";
            if (!ok)
            {
                return;
            }
            if (_sentKind == Kind.Report)
            {
                _report = string.Empty;
            }
            else
            {
                _review = string.Empty;
                LocalSettings.SetInt(RatingPrompt.StateKey, RatingPolicy.Rated);
            }
        }

        private void Abort()
        {
            if (_request == null)
            {
                return;
            }
            _request.Dispose();
            _request = null;
        }

        private List<KeyValuePair<string, string>> ReportFields()
        {
            return new List<KeyValuePair<string, string>>
            {
                Field(ModEntry, ModName),
                Field(VersionEntry, FullVersion()),
                Field(GameEntry, Versioning.GetVersionString()),
                Field(LanguageEntry, ModLanguage.Current.ToString()),
                Field(TextEntry, _report.Trim()),
                Field(ContactEntry, _contact.Trim()),
                Field(LogEntry, _attach ? Log() : ""),
            };
        }

        private static KeyValuePair<string, string> Field(string entry, string value)
        {
            return new KeyValuePair<string, string>(entry, value);
        }

        /// <summary>Не прочитался журнал - отчёт уходит без него, но с причиной: сообщение важнее.</summary>
        private static string Log()
        {
            try
            {
                var lines = new List<string>();
                string path = Path.Combine(KSPUtil.ApplicationRootPath, "KSP.log");
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    if (file.Length > LogTailBytes)
                    {
                        file.Seek(-LogTailBytes, SeekOrigin.End);
                    }
                    using (var reader = new StreamReader(file, Encoding.UTF8))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            lines.Add(line);
                        }
                    }
                }
                return LogExcerpt.Build(lines, Environment.UserName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] сообщение автору: журнал не прочитан: " + e.Message);
                return "KSP.log: " + e.GetType().Name;
            }
        }

        /// <summary>Версия с коротким коммитом, как в строке «загружен» журнала.</summary>
        private static string FullVersion()
        {
            if (_version == null)
            {
                Assembly assembly = typeof(FeedbackPage).Assembly;
                var info = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                    assembly, typeof(AssemblyInformationalVersionAttribute));
                string version = info != null ? info.InformationalVersion : assembly.GetName().Version.ToString();
                int plus = version.IndexOf('+');
                _version = plus >= 0 && version.Length > plus + 8 ? version.Substring(0, plus + 8) : version;
            }
            return _version;
        }

        public void Draw(WindowStyles styles, float width)
        {
            if (_area == null || _areaOf != styles)
            {
                _area = new GUIStyle(styles.TextField) { alignment = TextAnchor.UpperLeft, wordWrap = true };
                _field = new GUIStyle(styles.TextField) { alignment = TextAnchor.MiddleLeft };
                _areaOf = styles;
            }
            bool report = _kind == Kind.Report;
            GUILayout.Label(FeedbackStrings.T(report ? "reportTitle" : "reviewTitle"), styles.SectionHeader,
                GUILayout.Width(width));

            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            bool was = GUI.enabled;
            Fixed(styles, "mod", ModName, width);
            Fixed(styles, "version", report ? FullVersion() : RatingPrompt.Version(), width);

            if (!report)
            {
                DrawStars(styles, width);
            }

            GUILayout.Label(FeedbackStrings.T(report ? "what" : "review"), styles.Label, GUILayout.Width(width));
            GUI.SetNextControlName(TextName);
            if (report)
            {
                _report = GUILayout.TextArea(_report, TextLimit, _area, GUILayout.Width(width), GUILayout.MinHeight(140f));
                GUILayout.Label(FeedbackStrings.T("contact"), styles.Label, GUILayout.Width(width));
                GUI.SetNextControlName(ContactName);
                _contact = GUILayout.TextField(_contact, 200, _field, GUILayout.Width(width));
                if (styles.Check(_attach, FeedbackStrings.T("attachLog"), width) != _attach)
                {
                    _toggleAttach = true;
                }
                GUILayout.Label(FeedbackStrings.T("logNote"), styles.MutedLabel, GUILayout.Width(width));
            }
            else
            {
                _review = GUILayout.TextArea(_review, TextLimit, _area, GUILayout.Width(width), GUILayout.MinHeight(110f));
            }
            string focused = GUI.GetNameOfFocusedControl();
            _typing = focused == TextName || focused == ContactName;

            GUILayout.Space(6f);
            // В отчёте нужен текст, в отзыве - оценка: без неё форма ответ не примет.
            bool ready = report ? _report.Trim().Length > 0 : _score > 0;
            GUI.enabled = was && ready && _status != "sending";
            if (GUILayout.Button(FeedbackStrings.T("send"), styles.Button, GUILayout.ExpandWidth(false)))
            {
                _send = true;
            }
            GUI.enabled = was;
            if (_status != null)
            {
                GUILayout.Label(FeedbackStrings.T(_status), styles.Paragraph, GUILayout.Width(width));
            }
            GUILayout.Label(FeedbackStrings.T("where"), styles.MutedLabel, GUILayout.Width(width));
            GUILayout.EndScrollView();

            styles.DrawSeparator();
            if (GUILayout.Button(SettingsStrings.T("back"), styles.Button))
            {
                _back = true;
            }
        }

        /// <summary>Заполненное модом: видно, но не меняется.</summary>
        private static void Fixed(WindowStyles styles, string label, string value, float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(FeedbackStrings.T(label), styles.Label, GUILayout.Width(110f));
            GUILayout.Label(value, styles.MutedLabel);
            GUILayout.EndHorizontal();
        }

        private void DrawStars(WindowStyles styles, float width)
        {
            if (_star == null)
            {
                _star = StarIcon.BigFilled(72);
            }
            GUILayout.Label(FeedbackStrings.T("score"), styles.Label, GUILayout.Width(width));
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            for (int i = 1; i <= 5; i++)
            {
                Rect rect = GUILayoutUtility.GetRect(StarSize, StarSize, GUILayout.Width(StarSize));
                Color color = GUI.color;
                if (i > _score)
                {
                    GUI.color = color * Dim;
                }
                GUI.DrawTexture(rect, _star);
                GUI.color = color;
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    _pendingScore = i;
                }
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }
    }
}
