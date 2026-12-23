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
    /// (<see cref="LogDownload"/>); внизу - «Поддержать автора» (<see cref="SupportLink"/>).
    /// <para>
    /// С 2026-12-10 это панель вместо содержимого вкладки, как «ИИ» и справка (просьба автора): выпадающее меню
    /// рисовалось абсолютными координатами, и с выбором места не поместилось бы в окно. Рисование только ставит
    /// намерения, применяет <see cref="Update"/>.
    /// </para>
    /// </summary>
    internal sealed class SettingsMenu
    {
        public const float Height = 600f;

        /// <summary>Пояснения начинаются там же, где текст переключателя: <c>Toggle.padding.left</c> плюс <c>contentOffset.x</c>.</summary>
        private const float TextIndent = 33f;

        private const string PlaceKey = "windowPlace";

        /// <summary>Строки сетки выбора: слева левый край экрана, справа правый.</summary>
        private static readonly WindowPlace[][] Places =
        {
            new[] { Domain.WindowPlace.LeftTop, Domain.WindowPlace.RightTop },
            new[] { Domain.WindowPlace.LeftMiddle, Domain.WindowPlace.RightMiddle },
            new[] { Domain.WindowPlace.LeftBottom, Domain.WindowPlace.RightBottom },
        };

        private readonly LogDownload _logs = new LogDownload();
        private readonly DebugCheats _cheats = new DebugCheats();

        private bool _open;
        private bool? _pendingOpen;
        private Vector2 _scroll;

        // --- Клики в отрисовке; применяет Update.
        private bool _toggleTours;
        private bool _toggleDebug;
        private bool _downloadLogs;
        private IgniDebug.Toggle _toggleIgni;
        private bool _teleportIgni;
        private WindowPlace? _pendingPlace;

        public static WindowPlace WindowPlace
        {
            get { return WindowPlaces.From(LocalSettings.GetInt(PlaceKey)); }
        }

        public bool Open
        {
            get { return _open; }
        }

        /// <summary>Открыт вопрос о смене науки или денег.</summary>
        public bool HidesWindow
        {
            get { return _cheats.DialogOpen; }
        }

        public bool Typing
        {
            get { return _open && _cheats.Typing; }
        }

        public void Request(bool open)
        {
            _pendingOpen = open;
        }

        /// <summary>Окно мода закрыли или сменилась сцена. Не из отрисовки.</summary>
        public void Close()
        {
            _pendingOpen = null;
            _open = false;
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
            if (_toggleIgni != null)
            {
                _toggleIgni.On = !_toggleIgni.On;
                _toggleIgni = null;
            }
            if (_teleportIgni)
            {
                _teleportIgni = false;
                IgniDebug.TeleportToRuins();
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
            if (_open && DebugMode.On)
            {
                _cheats.Update();
            }
            else
            {
                _cheats.Reset();
            }
            _logs.Update();
        }

        public void Draw(WindowStyles styles, KerbNavigatorLauncher host)
        {
            float width = host.WindowWidth - styles.Window.padding.left - styles.Window.padding.right
                          - host.ScrollbarWidth - 2f;
            _scroll = GUILayout.BeginScrollView(_scroll, false, false,
                GUIStyle.none, styles.VerticalScrollbar, GUILayout.ExpandHeight(true));
            GUILayout.Label(SettingsStrings.T("title"), styles.SectionHeader, GUILayout.Width(width));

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

            styles.DrawSeparator();
            if (styles.Check(DebugMode.On, SettingsStrings.T("debug"), width) != DebugMode.On)
            {
                _toggleDebug = true;
            }
            Note(styles, SettingsStrings.T("debugHint"), width);

            if (DebugMode.On)
            {
                _cheats.Draw(styles, width, TextIndent);
                foreach (IgniDebug.Toggle toggle in IgniDebug.Toggles)
                {
                    if (styles.Check(toggle.On, SettingsStrings.T(toggle.Label), width) != toggle.On)
                    {
                        _toggleIgni = toggle;
                    }
                }
                // Под панелями Игни (просьба автора 2026-12-17); бледная, пока аппарат не в полёте на Игни.
                if (IgniDebug.Toggles.Length > 0)
                {
                    GUILayout.BeginHorizontal(GUILayout.Width(width));
                    GUILayout.Space(TextIndent);
                    GUI.enabled = was && IgniDebug.TeleportAvailable;
                    if (GUILayout.Button(SettingsStrings.T("igniTeleport"), styles.Button, GUILayout.ExpandWidth(false)))
                    {
                        _teleportIgni = true;
                    }
                    GUI.enabled = was;
                    GUILayout.EndHorizontal();
                }
            }

            // Пока архив собирается, кнопка бледная.
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Space(TextIndent);
            GUI.enabled = was && !_logs.Busy;
            if (GUILayout.Button(SettingsStrings.T("logsDownload"), styles.Button, GUILayout.ExpandWidth(false)))
            {
                _downloadLogs = true;
            }
            GUI.enabled = was;
            GUILayout.EndHorizontal();
            if (_logs.Status != null)
            {
                Note(styles, _logs.Status, width);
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
            GUILayout.EndScrollView();

            styles.DrawSeparator();
            if (GUILayout.Button(SettingsStrings.T("back"), styles.Button))
            {
                Request(false);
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
