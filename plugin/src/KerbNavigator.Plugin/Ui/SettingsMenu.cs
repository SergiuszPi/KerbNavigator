using System;
using System.Collections.Generic;
using KerbNavigator.Domain;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Tours;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Настройки под шестерёнкой в заголовке окна: «туристы только в системе родной планеты»
    /// (<see cref="TourPatch"/>, <see cref="TourFilter"/>), с пояснением и счётчиком снятых туров; место окон
    /// (<see cref="WindowPlace"/>); «Включить отладку» (<see cref="DebugMode"/>) и «Скачать логи»
    /// (<see cref="LogDownload"/>); «Сообщить о проблеме» и отзыв - своей страницей (<see cref="FeedbackPage"/>); внизу - «Поддержать автора» (<see cref="SupportLink"/>).
    /// <para>
    /// С 2026-12-10 это панель вместо содержимого вкладки, как «ИИ» и справка (просьба автора): выпадающее меню
    /// рисовалось абсолютными координатами, и с выбором места не поместилось бы в окно. Рисование только ставит
    /// намерения, применяет <see cref="Update"/>.
    /// </para>
    /// <para>
    /// С 2026-12-23 - вкладками (просьба автора): «Общие», «Отладка» и, если кнопка мода «Игни» убрана с панели и включена отладка, «Игни» с подвкладками
    /// его ползунков (<see cref="IgniLink"/>). Одной лентой они не читались бы. «Детали» - числа деталей мода KerbRelic
    /// (<see cref="RelicLink"/>): видны при включённой отладке и только когда звездолёт в этом сохранении найден.
    /// </para>
    /// </summary>
    internal sealed class SettingsMenu
    {
        public const float Height = 600f;

        /// <summary>Пояснения начинаются там же, где текст переключателя: <c>Toggle.padding.left</c> плюс <c>contentOffset.x</c>.</summary>
        private const float TextIndent = 33f;

        private const string PlaceKey = "windowPlace";

        private const float StripGap = 4f;
        private const float PageHeight = 30f;
        private const float IgniPageHeight = 28f;

        private enum Page
        {
            General,
            Debug,
            Igni,
            Parts
        }

        /// <summary>Строки сетки выбора: слева левый край экрана, справа правый.</summary>
        private static readonly WindowPlace[][] Places =
        {
            new[] { Domain.WindowPlace.LeftTop, Domain.WindowPlace.RightTop },
            new[] { Domain.WindowPlace.LeftMiddle, Domain.WindowPlace.RightMiddle },
            new[] { Domain.WindowPlace.LeftBottom, Domain.WindowPlace.RightBottom },
        };

        private readonly LogDownload _logs = new LogDownload();
        private readonly DebugCheats _cheats = new DebugCheats();
        private readonly FeedbackPage _feedback = new FeedbackPage();

        private bool _open;
        private bool? _pendingOpen;
        private Vector2 _scroll;

        // --- Клики в отрисовке; применяет Update.
        private bool _toggleTours;
        private bool _toggleDebug;
        private bool _downloadLogs;
        private bool _report;
        private bool _toggleIgniButton;
        private WindowPlace? _pendingPlace;
        private Page? _pendingPage;
        private IgniPage? _pendingIgniPage;

        // --- Открытая вкладка и подвкладка; живут до перезапуска игры.
        private Page _page;
        private IgniPage _igniPage;
        private bool _igniTuners;
        private const int IgniPagesInRow = 4;

        /// <summary>Кнопка «Игни» убрана с панели, и включена отладка (просьба автора 2026-12-23): пока у Игни есть своё окно, то же самое здесь лишнее. Меняется в Update: между проходами кадра число вкладок меняться не должно.</summary>
        private bool _igni;

        /// <summary>Видна вкладка «Детали»; тоже меняется в Update.</summary>
        private bool _parts;

        /// <summary>Игни умеет убирать свою кнопку с панели.</summary>
        private bool _igniButton;

        public static WindowPlace WindowPlace
        {
            get { return WindowPlaces.From(LocalSettings.GetInt(PlaceKey)); }
        }

        public bool Open
        {
            get { return _open; }
        }

        /// <summary>Открыт вопрос о смене науки или денег или о звездолёте KerbRelic.</summary>
        public bool HidesWindow
        {
            get { return _cheats.DialogOpen || RelicLink.DialogOpen; }
        }

        public bool Typing
        {
            get
            {
                return _open && (_feedback.Open
                    ? _feedback.Typing
                    : _cheats.Typing || _page == Page.Parts && RelicLink.Typing);
            }
        }

        public void Request(bool open)
        {
            _pendingOpen = open;
            // Шестерёнка и ярлыки вкладок ведут из настроек, а не на их прошлую страницу.
            _feedback.Close();
        }

        /// <summary>Страница отзыва поверх чего угодно: кнопка «Оценить плагин» и звёзды окна оценки. Не из отрисовки.</summary>
        public void ShowReview(int score)
        {
            _pendingOpen = null;
            _open = true;
            _feedback.ShowReview(score);
        }

        /// <summary>Только по закрытию окна, а не при смене сцены: окно после неё остаётся. Не из отрисовки.</summary>
        public void ClearFeedback()
        {
            _feedback.Clear();
        }

        /// <summary>Окно мода закрыли или сменилась сцена. Не из отрисовки.</summary>
        public void Close()
        {
            _pendingOpen = null;
            _open = false;
            _feedback.Close();
            _cheats.Reset();
        }

        /// <summary>Каждый кадр, из Update хозяина окна.</summary>
        public void Update()
        {
            if (_pendingOpen.HasValue)
            {
                _open = _pendingOpen.Value;
                _pendingOpen = null;
            }
            if (_toggleTours)
            {
                _toggleTours = false;
                TourFilter.On = !TourFilter.On;
            }
            if (_toggleDebug)
            {
                _toggleDebug = false;
                DebugMode.On = !DebugMode.On;
            }
            if (_toggleIgniButton)
            {
                _toggleIgniButton = false;
                IgniLink.HideWindow = !IgniLink.HideWindow;
            }
            if (_downloadLogs)
            {
                _downloadLogs = false;
                _logs.Start();
            }
            if (_pendingPlace.HasValue)
            {
                LocalSettings.SetInt(PlaceKey, (int)_pendingPlace.Value);
                _pendingPlace = null;
            }
            if (_report)
            {
                _report = false;
                _feedback.ShowReport();
            }
            int score;
            if (RatingPrompt.TakeRequest(out score))
            {
                ShowReview(score);
            }
            _feedback.Update();
            UpdatePages();
            if (_open && _page == Page.Debug && DebugMode.On)
            {
                _cheats.Update();
            }
            else
            {
                _cheats.Reset();
            }
            _logs.Update();
        }

        /// <summary>Смена вкладок и то, что исчезло само: мод без планеты, вкладки «Игни» и «Детали» после выключения отладки.</summary>
        private void UpdatePages()
        {
            if (_pendingPage.HasValue || _pendingIgniPage.HasValue)
            {
                _page = _pendingPage ?? _page;
                _igniPage = _pendingIgniPage ?? _igniPage;
                _pendingPage = null;
                _pendingIgniPage = null;
                _scroll = Vector2.zero;
                // Поле под фокусом с закрытой вкладки держало бы клавиатуру.
                GUIUtility.keyboardControl = 0;
            }
            if (!_open)
            {
                return;
            }
            // Прогноз - для игрока, поэтому вкладка есть и без отладки; под отладкой только настройки планеты (2026-12-24).
            _igni = IgniLink.ReplacesWindow;
            _igniTuners = DebugMode.On;
            if (!_igniTuners)
            {
                _igniPage = IgniPage.Forecast;
            }
            _igniButton = IgniLink.CanReplaceWindow;
            // Отладка нужна и здесь: числа меняют баланс.
            _parts = DebugMode.On && RelicLink.PartsShown;
            if (_page == Page.Igni && !_igni || _page == Page.Parts && !_parts)
            {
                _page = Page.General;
            }
            if (_page == Page.Igni && _igniPage == IgniPage.Surface)
            {
                IgniLink.KeepSurface();
            }
        }

        public void Draw(WindowStyles styles, KerbNavigatorLauncher host)
        {
            float width = host.WindowWidth - styles.Window.padding.left - styles.Window.padding.right
                          - host.ScrollbarWidth - 2f;
            float full = width + host.ScrollbarWidth + 2f;
            if (_feedback.Open)
            {
                _feedback.Draw(styles, width);
                return;
            }
            GUILayout.Label(SettingsStrings.T("title"), styles.SectionHeader, GUILayout.Width(width));
            var pages = new List<Page> { Page.General, Page.Debug };
            if (_igni)
            {
                pages.Add(Page.Igni);
            }
            if (_parts)
            {
                pages.Add(Page.Parts);
            }
            var labels = new List<string>();
            foreach (Page item in pages)
            {
                labels.Add(SettingsStrings.T("tab" + item));
            }
            int page = Strip(styles, labels, pages.IndexOf(_page), full, PageHeight);
            if (page >= 0)
            {
                _pendingPage = pages[page];
            }
            styles.DrawSeparator();
            if (_page == Page.Igni && _igniTuners)
            {
                DrawIgniPages(styles, full);
            }

            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            switch (_page)
            {
                case Page.Debug:
                    DrawDebug(styles, width);
                    break;
                case Page.Igni:
                    DrawIgni(styles, width);
                    break;
                case Page.Parts:
                    DrawParts(styles, width);
                    break;
                default:
                    DrawGeneral(styles, width);
                    break;
            }
            GUILayout.EndScrollView();

            styles.DrawSeparator();
            bool back;
            if (_page == Page.Igni || _page == Page.Parts)
            {
                GUILayout.BeginHorizontal(GUILayout.Width(full));
                if (_page == Page.Igni)
                {
                    IgniLink.DrawButtons(_igniPage);
                }
                else
                {
                    RelicLink.DrawPartsButtons();
                }
                GUILayout.FlexibleSpace();
                back = GUILayout.Button(SettingsStrings.T("back"), styles.FooterButton, GUILayout.MinWidth(WindowStyles.CloseWidth));
                GUILayout.EndHorizontal();
            }
            else
            {
                back = GUILayout.Button(SettingsStrings.T("back"), styles.Button);
            }
            if (back)
            {
                Request(false);
            }
        }

        /// <summary>
        /// Ряд вкладок: ширина по подписям, лишняя поровну, как у ярлыков окна. Возвращает номер нажатой, <c>-1</c> -
        /// ничего; нажатие по открытой ничего не меняет.
        /// </summary>
        private static int Strip(WindowStyles styles, List<string> labels, int current, float width, float height)
        {
            var widths = new float[labels.Count];
            float extra = width - StripGap * (labels.Count - 1);
            for (int i = 0; i < widths.Length; i++)
            {
                // Меряется жирным: им пишется открытая.
                widths[i] = styles.TabActive.CalcSize(new GUIContent(labels[i])).x;
                extra -= widths[i];
            }

            int pressed = -1;
            GUILayout.BeginHorizontal(GUILayout.Width(width), GUILayout.Height(height));
            for (int i = 0; i < widths.Length; i++)
            {
                if (i > 0)
                {
                    GUILayout.Space(StripGap);
                }
                if (GUILayout.Button(labels[i], i == current ? styles.TabActive : styles.Tab,
                        GUILayout.Width(widths[i] + extra / widths.Length), GUILayout.Height(height)) && i != current)
                {
                    pressed = i;
                }
            }
            GUILayout.EndHorizontal();
            return pressed;
        }

        private void DrawIgniPages(WindowStyles styles, float width)
        {
            var labels = new List<string>();
            foreach (IgniPage item in Enum.GetValues(typeof(IgniPage)))
            {
                labels.Add(SettingsStrings.T("igni" + item));
            }
            // Семь подписей в один ряд не помещаются: два ряда.
            for (int from = 0; from < labels.Count; from += IgniPagesInRow)
            {
                List<string> row = labels.GetRange(from, Math.Min(IgniPagesInRow, labels.Count - from));
                int pressed = Strip(styles, row, (int)_igniPage - from, width, IgniPageHeight);
                if (pressed >= 0)
                {
                    _pendingIgniPage = (IgniPage)(from + pressed);
                }
            }
            GUILayout.Space(4f);
        }

        private void DrawIgni(WindowStyles styles, float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            string note = IgniLink.Draw(_igniPage, SettingsStrings.T("igniError"));
            GUILayout.EndVertical();
            if (note != null)
            {
                GUILayout.Label(note, styles.MutedLabel, GUILayout.Width(width));
            }
            // Справка о ползунках под прогнозом ни к чему.
            if (_igniPage == IgniPage.Forecast)
            {
                return;
            }
            styles.DrawSeparator();
            foreach (KeyValuePair<string, string> part in IgniLink.TunerHelp())
            {
                GUILayout.Label(part.Key, styles.SectionHeader, GUILayout.Width(width));
                GUILayout.Label(part.Value, styles.Paragraph, GUILayout.Width(width));
            }
        }

        private static void DrawParts(WindowStyles styles, float width)
        {
            GUILayout.BeginVertical(GUILayout.Width(width));
            string note = RelicLink.DrawParts(SettingsStrings.T("partsError"));
            GUILayout.EndVertical();
            if (note != null)
            {
                GUILayout.Label(note, styles.MutedLabel, GUILayout.Width(width));
            }
        }

        private void DrawGeneral(WindowStyles styles, float width)
        {
            // Вне карьеры и в редакторе переключатель бледный: настройку там
            // не прочесть и не сменить - см. TourFilter.Available.
            bool available = TourFilter.Available;
            bool was = GUI.enabled;
            GUI.enabled = was && available;
            if (styles.Check(TourFilter.On, Label(), width) != TourFilter.On)
            {
                _toggleTours = true;
            }
            GUI.enabled = was;
            Note(styles, Hint(), width);
            string note = ToursNote();
            if (note != null)
            {
                Note(styles, note, width);
            }

            styles.DrawSeparator();
            GUILayout.Label(SettingsStrings.T("place"), styles.Label, GUILayout.Width(width));
            Note(styles, SettingsStrings.T("placeHint"), width);
            WindowPlace chosen = WindowPlace;
            float column = (width - TextIndent) / 2f;
            foreach (WindowPlace[] row in Places)
            {
                GUILayout.BeginHorizontal(GUILayout.Width(width));
                GUILayout.Space(TextIndent);
                foreach (WindowPlace place in row)
                {
                    GUILayout.BeginHorizontal(GUILayout.Width(column));
                    // Нажатие по уже выбранному ничего не меняет.
                    if (styles.Check(place == chosen, SettingsStrings.T("place" + place), column) && place != chosen)
                    {
                        _pendingPlace = place;
                    }
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndHorizontal();
            }

            // Не под отладкой: лишнюю кнопку убирает обычный игрок.
            if (_igniButton)
            {
                styles.DrawSeparator();
                if (styles.Check(IgniLink.HideWindow, SettingsStrings.T("igniHide"), width) != IgniLink.HideWindow)
                {
                    _toggleIgniButton = true;
                }
                Note(styles, SettingsStrings.T("igniHideHint"), width);
            }

            if (FeedbackPage.ReportConfigured)
            {
                styles.DrawSeparator();
                DrawReportButton(styles);
            }

            if (RatingPrompt.Configured && !SupportLink.Visible)
            {
                styles.DrawSeparator();
                if (GUILayout.Button(SettingsStrings.T("rateButton"), styles.Button, GUILayout.ExpandWidth(false)))
                {
                    RatingPrompt.RequestRate();
                }
            }

            if (SupportLink.Visible)
            {
                styles.DrawSeparator();
                SupportLink.DrawInHelp(styles, width);
            }
        }

        private void DrawDebug(WindowStyles styles, float width)
        {
            bool was = GUI.enabled;
            if (styles.Check(DebugMode.On, SettingsStrings.T("debug"), width) != DebugMode.On)
            {
                _toggleDebug = true;
            }
            Note(styles, SettingsStrings.T("debugHint"), width);

            if (DebugMode.On)
            {
                _cheats.Draw(styles, width, TextIndent);
            }

            styles.DrawSeparator();
            // Пока архив собирается, кнопка бледная.
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Space(TextIndent);
            GUI.enabled = was && !_logs.Busy;
            if (GUILayout.Button(SettingsStrings.T("logsDownload"), styles.Button, GUILayout.ExpandWidth(false)))
            {
                _downloadLogs = true;
            }
            GUI.enabled = was;
            if (FeedbackPage.ReportConfigured)
            {
                DrawReportButton(styles);
            }
            GUILayout.EndHorizontal();
            if (_logs.Status != null)
            {
                Note(styles, _logs.Status, width);
            }
        }

        private void DrawReportButton(WindowStyles styles)
        {
            if (GUILayout.Button(FeedbackStrings.T("reportButton"), styles.Button, GUILayout.ExpandWidth(false)))
            {
                _report = true;
            }
        }

        /// <summary>Бледная строка под переключателем, с отступом до его подписи.</summary>
        private static void Note(WindowStyles styles, string text, float width)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Space(TextIndent);
            GUILayout.Label(text, styles.MutedLabel, GUILayout.Width(width - TextIndent));
            GUILayout.EndHorizontal();
        }

        private static string Label()
        {
            return SettingsStrings.T("homeTours");
        }

        /// <summary>
        /// Пояснение: какие цели - списком, затем как: с правкой выбора тел
        /// туры ближние у самой игры, без неё (нет Harmony) дальние только
        /// снимаются - см. <see cref="TourPatch"/>.
        /// </summary>
        private static string Hint()
        {
            string how = SettingsStrings.T(TourPatch.Active ? "homeToursHint" : "homeToursNoHarmony");
            string targets = Targets();
            return targets != null ? targets + "\n" + how : how;
        }

        /// <summary>
        /// «Цели: Кербин, Муна, Минмус; Кербол - пролёт и орбита…»: система
        /// родной планеты по порядку игры и тело над ней. Имена - в
        /// именительном, как во вкладках: так строка верна для любого пака.
        /// </summary>
        private static string Targets()
        {
            List<CelestialBody> home = TourFilter.HomeSystem();
            CelestialBody above = TourFilter.AboveHome;
            if (home.Count == 0 || above == null)
            {
                return null;
            }

            var names = new string[home.Count];
            for (int i = 0; i < home.Count; i++)
            {
                names[i] = BodyName(home[i]);
            }
            return string.Format(SettingsStrings.T("homeToursTargets"), string.Join(", ", names), BodyName(above));
        }

        /// <summary>
        /// Строка под пояснением: где настройка доступна - когда здесь нет; при
        /// включённой - сколько туров снято.
        /// </summary>
        private static string ToursNote()
        {
            if (!TourFilter.Available)
            {
                return SettingsStrings.T("homeToursUnavailable");
            }
            return TourFilter.On ? string.Format(SettingsStrings.T("homeToursCount"), TourFilter.Withdrawn) : null;
        }

        /// <summary>
        /// Тело - как его называют вкладки: переведённое игрой имя, пока язык
        /// окна совпадает с её языком, иначе внутреннее; стоковое светило -
        /// Кербол (<see cref="StarName"/>).
        /// </summary>
        private static string BodyName(CelestialBody body)
        {
            if (StarName.IsStockSun(body))
            {
                return StarName.Name;
            }
            return ModLanguage.GameNamesFit && !string.IsNullOrEmpty(body.displayName)
                ? GameText.Clean(body.displayName)
                : body.bodyName;
        }
    }
}
