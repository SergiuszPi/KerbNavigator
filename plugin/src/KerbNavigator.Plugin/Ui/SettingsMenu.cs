using System.Collections.Generic;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Tours;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Меню настроек под шестерёнкой в заголовке окна (2026-10-30): «туристы
    /// только в системе родной планеты» (<see cref="TourPatch"/>,
    /// <see cref="TourFilter"/>), с пояснением и счётчиком снятых туров; с 2026-11-02 -
    /// «Включить отладку» (<see cref="DebugMode"/>) и кнопка «Скачать логи»
    /// (<see cref="LogDownload"/>), что с архивом - строкой под ней; с 2026-12-04 внизу - «Поддержать автора»
    /// (<see cref="SupportLink"/>): кнопка со ссылкой и «Больше не показывать».
    /// <para>
    /// Устроено как меню языков у хозяина окна: рисуется абсолютными
    /// координатами и последним - поверх вкладки, а клик при открытом меню
    /// забирает оно, где бы клик ни был: по переключателю - смена, мимо меню -
    /// закрытие. Смена - намерение, применяет <see cref="Update"/>.
    /// Переключатель меню не закрывает: результат виден тут же, в счётчике.
    /// </para>
    /// </summary>
    internal sealed class SettingsMenu
    {
        private const float Width = 380f;
        private const float Pad = 10f;

        /// <summary>Отступ между настройками.</summary>
        private const float Gap = 10f;

        /// <summary>Пояснения начинаются там же, где текст переключателя: <c>Toggle.padding.left</c> плюс <c>contentOffset.x</c>.</summary>
        private const float TextIndent = 33f;

        private readonly LogDownload _logs = new LogDownload();

        // --- Клики в отрисовке; применяет Update.
        private bool _toggleTours;
        private bool _toggleDebug;
        private bool _downloadLogs;
        private bool _openSupport;
        private bool _hideSupport;

        /// <summary>Места частей меню.</summary>
        private struct Parts
        {
            public Rect Panel;
            public Rect Toggle;
            public Rect Hint;
            public Rect Note;
            public Rect Debug;
            public Rect DebugHint;
            public Rect Download;
            public Rect LogStatus;
            public Rect SupportText;
            public Rect SupportOpen;
            public Rect SupportHide;
        }

        public bool Open { get; set; }

        /// <summary>Каждый кадр, из Update хозяина окна.</summary>
        public void Update()
        {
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
            if (_downloadLogs)
            {
                _downloadLogs = false;
                _logs.Start();
            }
            if (_openSupport)
            {
                _openSupport = false;
                SupportLink.RequestOpen();
            }
            if (_hideSupport)
            {
                _hideSupport = false;
                SupportLink.RequestHide();
            }
            _logs.Update();
        }

        /// <summary>Нажатие мыши при открытом меню - из начала отрисовки окна, раньше всего остального.</summary>
        public void Click(Event e, float windowWidth, WindowStyles styles)
        {
            Parts parts = Layout(windowWidth, styles);

            if (parts.Toggle.Contains(e.mousePosition))
            {
                _toggleTours = TourFilter.Available;
            }
            else if (parts.Debug.Contains(e.mousePosition))
            {
                _toggleDebug = true;
            }
            else if (parts.Download.Contains(e.mousePosition))
            {
                _downloadLogs = !_logs.Busy;
            }
            else if (parts.SupportOpen.Contains(e.mousePosition))
            {
                _openSupport = true;
            }
            else if (parts.SupportHide.Contains(e.mousePosition))
            {
                _hideSupport = true;
            }
            else if (!parts.Panel.Contains(e.mousePosition))
            {
                Open = false;
            }
            e.Use();
        }

        /// <summary>Картинка меню, только в перерисовке. Клики разбирает <see cref="Click"/>.</summary>
        public void Draw(float windowWidth, WindowStyles styles)
        {
            if (!Open || Event.current.type != EventType.Repaint)
            {
                return;
            }

            Parts parts = Layout(windowWidth, styles);
            GUI.Box(parts.Panel, GUIContent.none, styles.Panel);
            Vector2 mouse = Event.current.mousePosition;

            // Вне карьеры и в редакторе переключатель бледный: настройку там
            // не прочесть и не сменить - см. TourFilter.Available.
            bool available = TourFilter.Available;
            bool was = GUI.enabled;
            GUI.enabled = was && available;
            bool hover = available && parts.Toggle.Contains(mouse);
            styles.Toggle.Draw(parts.Toggle, new GUIContent(Label()), hover, false, TourFilter.On, false);
            GUI.enabled = was;

            GUI.Label(parts.Hint, Hint(), styles.MutedLabel);
            string text = Note();
            if (text != null)
            {
                GUI.Label(parts.Note, text, styles.MutedLabel);
            }

            styles.Toggle.Draw(parts.Debug, new GUIContent(SettingsStrings.T("debug")), parts.Debug.Contains(mouse), false,
                DebugMode.On, false);
            GUI.Label(parts.DebugHint, SettingsStrings.T("debugHint"), styles.MutedLabel);

            // Пока архив собирается, кнопка бледная.
            GUI.enabled = was && !_logs.Busy;
            styles.Button.Draw(parts.Download, new GUIContent(SettingsStrings.T("logsDownload")),
                !_logs.Busy && parts.Download.Contains(mouse), false, false, false);
            GUI.enabled = was;
            if (_logs.Status != null)
            {
                GUI.Label(parts.LogStatus, _logs.Status, styles.MutedLabel);
            }

            if (!SupportLink.Visible)
            {
                return;
            }
            GUI.Label(parts.SupportText, SupportLink.T(SupportLink.Hidden ? "thanks" : "text"), styles.MutedLabel);
            if (!SupportLink.Hidden)
            {
                styles.Button.Draw(parts.SupportOpen, new GUIContent(SupportLink.T("button")),
                    parts.SupportOpen.Contains(mouse), false, false, false);
                if (SupportLink.CanHide)
                {
                    styles.Button.Draw(parts.SupportHide, new GUIContent(SupportLink.T("hide")),
                        parts.SupportHide.Contains(mouse), false, false, false);
                }
            }
        }

        /// <summary>
        /// Места частей меню - одни и те же для клика и для картинки. Под
        /// кнопками заголовка, у правого края окна, как меню языков.
        /// </summary>
        private Parts Layout(float windowWidth, WindowStyles styles)
        {
            float x = windowWidth - Width - 12f;
            const float y = 42f;
            float inner = Width - 2f * Pad;
            float text = inner - TextIndent;
            var parts = new Parts();

            float toggleHeight = styles.Toggle.CalcHeight(new GUIContent(Label()), inner);
            parts.Toggle = new Rect(x + Pad, y + Pad, inner, toggleHeight);

            float hintHeight = styles.MutedLabel.CalcHeight(new GUIContent(Hint()), text);
            parts.Hint = new Rect(parts.Toggle.x + TextIndent, parts.Toggle.yMax + 2f, text, hintHeight);

            string noteText = Note();
            float noteHeight = noteText != null ? styles.MutedLabel.CalcHeight(new GUIContent(noteText), text) : 0f;
            parts.Note = new Rect(parts.Hint.x, parts.Hint.yMax + 4f, text, noteHeight);

            float debugHeight = styles.Toggle.CalcHeight(new GUIContent(SettingsStrings.T("debug")), inner);
            parts.Debug = new Rect(parts.Toggle.x, parts.Note.yMax + Gap, inner, debugHeight);

            float debugHintHeight = styles.MutedLabel.CalcHeight(new GUIContent(SettingsStrings.T("debugHint")), text);
            parts.DebugHint = new Rect(parts.Hint.x, parts.Debug.yMax + 2f, text, debugHintHeight);

            Vector2 button = styles.Button.CalcSize(new GUIContent(SettingsStrings.T("logsDownload")));
            parts.Download = new Rect(parts.Hint.x, parts.DebugHint.yMax + Gap, Mathf.Min(button.x, text), button.y);

            string status = _logs.Status;
            float statusHeight = status != null ? styles.MutedLabel.CalcHeight(new GUIContent(status), text) : 0f;
            parts.LogStatus = new Rect(parts.Hint.x, parts.Download.yMax + 4f, text, statusHeight);

            // «Поддержать автора»: пояснение и две кнопки; после «Больше не показывать» - одна благодарность.
            // До 5-го запуска игры блока нет совсем, до 10-го нет и «Больше не показывать» (SupportLink).
            float bottom = parts.LogStatus.yMax;
            if (SupportLink.Visible)
            {
                bool supportHidden = SupportLink.Hidden;
                string supportText = SupportLink.T(supportHidden ? "thanks" : "text");
                float supportHeight = styles.MutedLabel.CalcHeight(new GUIContent(supportText), text);
                parts.SupportText = new Rect(parts.Hint.x, parts.LogStatus.yMax + Gap, text, supportHeight);
                bottom = parts.SupportText.yMax;
                if (!supportHidden)
                {
                    Vector2 open = styles.Button.CalcSize(new GUIContent(SupportLink.T("button")));
                    parts.SupportOpen = new Rect(parts.Hint.x, bottom + 4f, Mathf.Min(open.x, text), open.y);
                    bottom = parts.SupportOpen.yMax;
                    if (SupportLink.CanHide)
                    {
                        Vector2 hide = styles.Button.CalcSize(new GUIContent(SupportLink.T("hide")));
                        parts.SupportHide = new Rect(parts.Hint.x, bottom + 4f, Mathf.Min(hide.x, text), hide.y);
                        bottom = parts.SupportHide.yMax;
                    }
                }
            }

            parts.Panel = new Rect(x, y, Width, bottom + Pad - y);
            return parts;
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
        private string Note()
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
