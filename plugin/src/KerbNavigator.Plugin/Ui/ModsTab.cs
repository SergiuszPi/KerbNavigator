using System;
using System.Collections.Generic;
using KerbNavigator.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// «Kerb Моды» (2026-12-28, просьба автора): окна модов семейства, чьи кнопки убраны с панели. Убраны обе - две
    /// подвкладки, одна - сразу её мод, ни одной - ярлыка нет. До этого «Игни» и «Kerb Relic» были вкладками настроек
    /// под шестерёнкой, и окно мода приходилось искать в настройках.
    /// <para>
    /// Kerb Relic рисует своё окно целиком сам (<see cref="RelicLink"/>). У Игни здесь прогноз, а под отладкой и
    /// настройки планеты (<see cref="IgniLink"/>); история и справка - в «Атласе». Рисование только ставит намерения,
    /// применяет <see cref="Update"/>.
    /// </para>
    /// </summary>
    internal sealed class ModsTab : NavigatorTab
    {
        private const float IgniPageHeight = 28f;
        private const int IgniPagesInRow = 4;

        private readonly TabHelp _help;
        private WindowStyles _styles;
        private Vector2 _scroll;

        // Меняются в Update: между проходами кадра число рядов меняться не должно.
        private bool _igni;
        private bool _relic;
        private bool _tuners;

        /// <summary>Открыт Kerb Relic, а не Игни; с одним модом - он.</summary>
        private bool _relicChosen;
        private IgniPage _igniPage;

        // --- Клики в отрисовке.
        private bool? _pendingRelic;
        private IgniPage? _pendingIgniPage;

        public ModsTab()
        {
            _help = new TabHelp(ModsHelp.Texts, i => i == ModsHelp.Igni ? _igni : i != ModsHelp.Relic || _relic);
        }

        public override bool HasHelp
        {
            get { return true; }
        }

        public override bool HelpOpen
        {
            get { return _help.Open; }
            set { _help.Request(value); }
        }

        public override string Title
        {
            get { return TabNames.Mods; }
        }

        public override bool Listed
        {
            get { return _igni || _relic; }
        }

        public override float Height
        {
            get { return SettingsMenu.Height; }
        }

        /// <summary>
        /// Kerb Relic спрашивает своим диалогом, о звездолёте или об оценке, - и при другой открытой вкладке.
        /// </summary>
        public override bool HidesWindow
        {
            get { return RelicLink.DialogOpen; }
        }

        public override bool Typing
        {
            get { return !_help.Open && _relic && _relicChosen && RelicLink.WindowTyping; }
        }

        public override void Update()
        {
            _igni = IgniLink.ReplacesWindow;
            _relic = RelicLink.ReplacesWindow;
            // Прогноз - для игрока и без отладки; настройки планеты только под ней (2026-12-24).
            _tuners = DebugMode.On;
            if (_help.Update())
            {
                // Поле под фокусом с закрытой страницы держало бы клавиатуру.
                GUIUtility.keyboardControl = 0;
            }

            if (_pendingRelic.HasValue || _pendingIgniPage.HasValue)
            {
                _relicChosen = _pendingRelic ?? _relicChosen;
                _igniPage = _pendingIgniPage ?? _igniPage;
                _pendingRelic = null;
                _pendingIgniPage = null;
                _scroll = Vector2.zero;
                // Поле под фокусом с закрытой страницы держало бы клавиатуру.
                GUIUtility.keyboardControl = 0;
            }
            if (!_igni || !_relic)
            {
                _relicChosen = _relic;
            }
            if (!_tuners)
            {
                _igniPage = IgniPage.Forecast;
            }
            if (Shown && _igni && !_relicChosen && _igniPage == IgniPage.Surface)
            {
                IgniLink.KeepSurface();
            }
        }

        public override void Draw()
        {
            // Кнопки модов только что вернули: переключит хозяин в следующем кадре.
            if (!Listed)
            {
                return;
            }
            if (_styles == null || _styles.IsStale)
            {
                _styles = new WindowStyles();
            }

            if (_help.Open)
            {
                _help.Draw(_styles, Host);
                return;
            }

            RectOffset pad = _styles.Window.padding;
            float width = Host.WindowWidth - pad.left - pad.right - Host.ScrollbarWidth - 2f;
            float full = width + Host.ScrollbarWidth + 2f;
            if (_igni && _relic)
            {
                var mods = new List<string> { SettingsStrings.T("tabIgni"), SettingsStrings.T("tabRelic") };
                int pressed = TabStrip.Draw(_styles, mods, _relicChosen ? 1 : 0, full);
                if (pressed >= 0)
                {
                    _pendingRelic = pressed == 1;
                }
                _styles.DrawSeparator();
            }

            // Прокрутка, ряды и «Назад» у копии свои. «Закрыть» она в чужом окне не рисует: это наше дело (2027-01-01,
            // замечание автора: на вкладке её не было). У её справки, настроек и отзыва только своё «Назад», как у нашей
            // справки.
            if (_relicChosen)
            {
                RelicLink.DrawWindow();
                if (!RelicLink.WindowAside)
                {
                    DrawFooter(full, false);
                }
                return;
            }
            DrawIgni(width, full);
        }

        private void DrawIgni(float width, float full)
        {
            if (_tuners)
            {
                DrawIgniPages(full);
            }

            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, _styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            GUILayout.BeginVertical(GUILayout.Width(width));
            string note = IgniLink.Draw(_igniPage, SettingsStrings.T("igniError"));
            GUILayout.EndVertical();
            if (note != null)
            {
                GUILayout.Label(note, _styles.MutedLabel, GUILayout.Width(width));
            }
            // Справка о ползунках под прогнозом ни к чему.
            if (_igniPage != IgniPage.Forecast)
            {
                _styles.DrawSeparator();
                foreach (KeyValuePair<string, string> part in IgniLink.TunerHelp())
                {
                    GUILayout.Label(part.Key, _styles.SectionHeader, GUILayout.Width(width));
                    GUILayout.Label(part.Value, _styles.Paragraph, GUILayout.Width(width));
                }
            }
            GUILayout.EndScrollView();

            DrawFooter(full, IgniLink.HasButtons(_igniPage));
        }

        /// <summary>
        /// Нижний ряд под чертой, как на остальных вкладках: «Закрыть» справа, слева кнопки страницы Игни - они внизу и не
        /// прокручиваются (просьба автора 2026-12-23).
        /// </summary>
        private void DrawFooter(float width, bool igniButtons)
        {
            _styles.DrawSeparator();
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            if (igniButtons)
            {
                IgniLink.DrawButtons(_igniPage);
            }
            GUILayout.FlexibleSpace();
            ManeuversTab.DrawClose(_styles, Host);
            GUILayout.EndHorizontal();
        }

        private void DrawIgniPages(float width)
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
                int pressed = TabStrip.Draw(_styles, row, (int)_igniPage - from, width, IgniPageHeight);
                if (pressed >= 0)
                {
                    _pendingIgniPage = (IgniPage)(from + pressed);
                }
            }
            GUILayout.Space(4f);
        }
    }
}
