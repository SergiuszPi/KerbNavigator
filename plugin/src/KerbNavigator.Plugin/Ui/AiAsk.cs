using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using KerbNavigator.Domain.Ai;
using KerbNavigator.PathFinder.Export;
using UnityEngine;
using UnityEngine.Networking;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Запрос по своему ключу в панели ИИ (2026-12-10, просьба автора): адрес, модель и ключ игрока, запрос и ответ.
    /// В сеть выходит только по кнопке «Спросить» после согласия с предупреждением (второе такое место -
    /// отчёт и отзыв, <see cref="FeedbackPage"/>). Ключ уходит лишь по указанному адресу и не попадает в журнал: в нём только статус ответа.
    /// Рисование ставит намерения, всё меняют <see cref="Poll"/> и <see cref="Update"/>.
    /// </summary>
    internal sealed class AiAsk
    {
        private const string Tag = "[KerbNavigator]";
        private const string FileName = "ai-settings.txt";
        private const string FieldPrefix = "aiAsk";
        private const int TimeoutSeconds = 120;
        private const int ChunkLimit = 3000;
        private const float LabelWidth = 110f;

        private AiSettings _settings;
        /// <summary>Что сейчас в файле: пишется, только когда разошлось.</summary>
        private string _saved;

        private bool _expanded;
        private bool _typing;

        private bool _toggle;
        private bool _forget;
        private bool _ask;
        private bool _stop;
        private bool? _pendingRemember;
        private bool? _pendingAgreed;

        private UnityWebRequest _request;
        private string _url;
        private string _prompt;
        /// <summary>Отправленный вопрос: встаёт над ответом.</summary>
        private string _asked;
        /// <summary>Ответ пришёл, а панель ещё не забрала вопрос из поля.</summary>
        private bool _fresh;

        // Места ответа в содержимом прокрутки - из Repaint.
        private bool _scrollWanted;
        private bool _measured;
        private float _questionTop;
        private float _answerBottom;
        private float _viewHeight;
        private bool _retried;
        private float _started;

        /// <summary>Есть вопрос, и окно запуска досчитано.</summary>
        private bool _canAsk;
        /// <summary>Вписаны адрес, модель и ключ, и принято предупреждение.</summary>
        private bool _configured;
        private string _waitLine;
        private string _error;
        private List<string> _answer;
        private bool _cut;

        private GUIStyle _field;
        private GUIStyle _label;
        private GUIStyle _text;
        private WindowStyles _stylesOf;

        public bool Typing
        {
            get { return _expanded && _typing; }
        }

        private static string SettingsPath
        {
            get { return Path.Combine(BodyExport.Folder, FileName); }
        }

        /// <summary>Вопрос, на который только что пришёл ответ, - один раз; иначе <c>null</c>.</summary>
        public string TakeAnswered()
        {
            if (!_fresh)
            {
                return null;
            }
            _fresh = false;
            return _asked;
        }

        /// <summary>Из отрисовки, сразу после конца прокрутки: её высота на экране.</summary>
        public void MeasureView()
        {
            if (_scrollWanted && Event.current.type == EventType.Repaint)
            {
                _viewHeight = GUILayoutUtility.GetLastRect().height;
                _measured = true;
            }
        }

        /// <summary>Куда прокрутить к новому ответу, когда всё измерено, - один раз.</summary>
        public bool TakeScroll(out float y)
        {
            y = 0f;
            if (!_scrollWanted || !_measured)
            {
                return false;
            }
            _scrollWanted = false;
            y = AiScroll.ToAnswer(_questionTop, _answerBottom, _viewHeight);
            return true;
        }

        public void Opened()
        {
            if (_settings == null)
            {
                Load();
            }
        }

        /// <summary>Панель закрыта: запрос отменяется, ответ стирается. Ключ остаётся до выхода из игры.</summary>
        public void Closed()
        {
            Abort();
            _answer = null;
            _error = null;
            _fresh = false;
            _scrollWanted = false;
            _typing = false;
            _toggle = false;
            _forget = false;
            _ask = false;
            _stop = false;
            Save();
        }

        /// <summary>Ждём ответ - каждый кадр, пока панель открыта, и при открытой справке тоже.</summary>
        public void Poll()
        {
            if (_request == null)
            {
                return;
            }
            if (!_request.isDone)
            {
                _waitLine = string.Format(AiStrings.T("waiting"), (int)(Time.realtimeSinceStartup - _started));
                return;
            }
            Finish();
        }

        /// <param name="build">Текст вопроса с данными - собирается только в момент отправки.</param>
        public void Update(string question, bool waitingWindow, Func<string> build)
        {
            if (_settings == null)
            {
                return;
            }
            if (_toggle)
            {
                _toggle = false;
                _expanded = !_expanded;
            }
            if (_pendingRemember.HasValue)
            {
                _settings.Remember = _pendingRemember.Value;
                _pendingRemember = null;
                Save();
            }
            if (_pendingAgreed.HasValue)
            {
                _settings.Agreed = _pendingAgreed.Value;
                _pendingAgreed = null;
                Save();
            }
            if (_forget)
            {
                _forget = false;
                _settings.Key = "";
                Save();
            }
            if (_stop)
            {
                _stop = false;
                Abort();
            }

            _canAsk = question.Trim().Length > 0 && !waitingWindow;
            _configured = _settings.Agreed && Filled(_settings.Address) && Filled(_settings.Model)
                          && Filled(_settings.Key);

            if (_ask)
            {
                _ask = false;
                if (!_canAsk || _request != null)
                {
                    return;
                }
                if (_configured)
                {
                    Start(question.Trim(), build);
                }
                // Ничего не вписано или запрос не ушёл - раскрыть настройки; ушёл - свернуть: ответ встаёт под ними.
                _expanded = _request == null;
            }
        }

        private static bool Filled(string value)
        {
            return !string.IsNullOrEmpty(value) && value.Trim().Length > 0;
        }

        private void Start(string question, Func<string> build)
        {
            _answer = null;
            _error = null;
            _fresh = false;
            _scrollWanted = false;
            _url = AiService.Endpoint(_settings.Address);
            if (_url == null)
            {
                _error = AiStrings.T("badAddress");
                return;
            }
            Save();
            _asked = question;
            _prompt = build();
            _retried = false;
            Send(false);
        }

        private void Send(bool completionTokens)
        {
            try
            {
                string body = AiService.Body(_settings.Model.Trim(), _prompt, completionTokens);
                _request = new UnityWebRequest(_url, "POST");
                _request.uploadHandler = new UploadHandlerRaw(new UTF8Encoding(false).GetBytes(body));
                _request.downloadHandler = new DownloadHandlerBuffer();
                _request.SetRequestHeader("Content-Type", "application/json");
                _request.SetRequestHeader("Authorization", "Bearer " + _settings.Key.Trim());
                // Переадресация увела бы ключ не туда, куда указал игрок.
                _request.redirectLimit = 0;
                _request.timeout = TimeoutSeconds;
                _request.SendWebRequest();
                _started = Time.realtimeSinceStartup;
                _waitLine = string.Format(AiStrings.T("waiting"), 0);
                Debug.Log(Tag + " ИИ: запрос отправлен");
            }
            catch (Exception e)
            {
                // Только тип: в тексте исключения мог бы оказаться ключ.
                Debug.LogWarning(Tag + " ИИ: запрос не отправился, " + e.GetType().Name);
                Abort();
                _error = AiStrings.T(AiOutcome.Other.ToString());
            }
        }

        private void Finish()
        {
            AiReply reply = AiService.Read(_request.responseCode, _request.downloadHandler.text, _request.error);
            Abort();
            Debug.Log(Tag + " ИИ: статус " + reply.Status + ", " + reply.Outcome);

            if (!_retried && AiService.WantsCompletionTokens(reply))
            {
                _retried = true;
                Send(true);
                return;
            }
            if (reply.Outcome == AiOutcome.Answer)
            {
                _answer = AiService.Chunks(reply.Text, ChunkLimit);
                _cut = reply.Cut;
                _fresh = true;
                _scrollWanted = true;
                _measured = false;
                return;
            }

            _error = AiStrings.T(reply.Outcome.ToString());
            if (!string.IsNullOrEmpty(reply.Detail))
            {
                _error += "\n" + AiService.Hide(reply.Detail, _settings.Key.Trim());
            }
        }

        private void Abort()
        {
            _waitLine = null;
            if (_request == null)
            {
                return;
            }
            if (!_request.isDone)
            {
                _request.Abort();
            }
            _request.Dispose();
            _request = null;
        }

        private void Load()
        {
            string text = null;
            try
            {
                if (File.Exists(SettingsPath))
                {
                    text = File.ReadAllText(SettingsPath);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " ИИ: настройки не прочитались: " + e.Message);
            }
            _settings = AiSettings.Parse(text);
            _saved = _settings.ToText();
        }

        private void Save()
        {
            if (_settings == null || _settings.ToText() == _saved)
            {
                return;
            }
            try
            {
                Directory.CreateDirectory(BodyExport.Folder);
                string text = _settings.ToText();
                File.WriteAllText(SettingsPath, text, new UTF8Encoding(false));
                _saved = text;
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " ИИ: настройки не записались: " + e.Message);
            }
        }

        /// <summary>
        /// «Спросить» или «Остановить» - в одном ряду с копированием. Сначала кнопка стояла под полями ключа и
        /// предупреждением, и до неё приходилось долго листать (2026-12-10, автор).
        /// </summary>
        public void DrawButton(WindowStyles styles)
        {
            if (_request != null)
            {
                if (GUILayout.Button(AiStrings.T("stop"), styles.Button))
                {
                    _stop = true;
                }
                return;
            }
            bool was = GUI.enabled;
            GUI.enabled = was && _canAsk;
            if (GUILayout.Button(AiStrings.T("ask"), styles.Button))
            {
                _ask = true;
            }
            GUI.enabled = was;
        }

        /// <summary>Свёрнутые настройки ключа, под ними ожидание, ошибка и ответ.</summary>
        public void Draw(WindowStyles styles, float width)
        {
            if (_settings == null)
            {
                return;
            }
            Styles(styles);
            GUILayout.Space(6f);
            if (GUILayout.Button(AiStrings.T("direct") + "   ▾", styles.Button, GUILayout.Width(width)))
            {
                _toggle = true;
            }
            if (_expanded)
            {
                DrawSettings(styles, width);
            }
            DrawResult(styles, width);
        }

        private void DrawSettings(WindowStyles styles, float width)
        {
            float field = width - LabelWidth - 16f;

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(AiStrings.T("address"), _label, GUILayout.Width(LabelWidth));
            GUI.SetNextControlName(FieldPrefix + "Address");
            _settings.Address = GUILayout.TextField(_settings.Address, 300, _field, GUILayout.Width(field));
            Frame(styles, "Address");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(AiStrings.T("model"), _label, GUILayout.Width(LabelWidth));
            GUI.SetNextControlName(FieldPrefix + "Model");
            _settings.Model = GUILayout.TextField(_settings.Model, 100, _field, GUILayout.Width(field));
            Frame(styles, "Model");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(AiStrings.T("key"), _label, GUILayout.Width(LabelWidth));
            GUI.SetNextControlName(FieldPrefix + "Key");
            _settings.Key = GUILayout.PasswordField(_settings.Key, '*', 400, _field, GUILayout.Width(field - 130f));
            Frame(styles, "Key");
            if (GUILayout.Button(AiStrings.T("forget"), styles.Button, GUILayout.Width(124f)))
            {
                _forget = true;
            }
            GUILayout.EndHorizontal();
            _typing = GUI.GetNameOfFocusedControl().StartsWith(FieldPrefix, StringComparison.Ordinal);

            bool remember = styles.Check(_settings.Remember, AiStrings.T("remember"), width);
            if (remember != _settings.Remember)
            {
                _pendingRemember = remember;
            }
            // Видно всегда, пока раздел раскрыт (2026-12-10, автор): после согласия текст негде было перечитать, а
            // снять галочку нечем - «Забыть» стирает только ключ.
            GUILayout.Label(AiStrings.T("terms"), styles.Paragraph, GUILayout.Width(width));
            bool agreed = styles.Check(_settings.Agreed, AiStrings.T("agree"), width);
            if (agreed != _settings.Agreed)
            {
                _pendingAgreed = agreed;
            }

            if (!_configured)
            {
                GUILayout.Label(AiStrings.T("needAll"), styles.MutedLabel, GUILayout.Width(width));
            }
        }

        private void DrawResult(WindowStyles styles, float width)
        {
            if (_request != null)
            {
                GUILayout.Label(_waitLine ?? string.Empty, styles.Label, GUILayout.Width(width));
            }
            if (_error != null)
            {
                GUILayout.Label(_error, _text, GUILayout.Width(width));
            }
            if (_answer != null)
            {
                GUILayout.Label(AiStrings.T("asked"), styles.SectionHeader, GUILayout.Width(width));
                if (_scrollWanted && Event.current.type == EventType.Repaint)
                {
                    _questionTop = GUILayoutUtility.GetLastRect().y;
                }
                GUILayout.Label(_asked, _text, GUILayout.Width(width));
                GUILayout.Label(AiStrings.T("answer"), styles.SectionHeader, GUILayout.Width(width));
                foreach (string chunk in _answer)
                {
                    GUILayout.Label(chunk, _text, GUILayout.Width(width));
                }
                if (_cut)
                {
                    GUILayout.Label(AiStrings.T("cut"), styles.MutedLabel, GUILayout.Width(width));
                }
                if (_scrollWanted && Event.current.type == EventType.Repaint)
                {
                    _answerBottom = GUILayoutUtility.GetLastRect().yMax;
                }
            }
        }

        private void Styles(WindowStyles styles)
        {
            if (_field != null && _stylesOf == styles)
            {
                return;
            }
            _stylesOf = styles;
            _field = new GUIStyle(styles.TextField);
            _field.alignment = TextAnchor.MiddleLeft;
            _field.wordWrap = false;
            _field.clipping = TextClipping.Clip;
            _label = new GUIStyle(styles.Label);
            _label.alignment = TextAnchor.MiddleLeft;
            // Чужой текст: угловые скобки в нём - буквы, а не разметка Unity.
            _text = new GUIStyle(styles.Paragraph);
            _text.richText = false;
        }

        private static void Frame(WindowStyles styles, string name)
        {
            if (Event.current.type == EventType.Repaint && GUI.GetNameOfFocusedControl() == FieldPrefix + name)
            {
                styles.FieldFocus.Draw(GUILayoutUtility.GetLastRect(), false, false, false, false);
            }
        }
    }
}
