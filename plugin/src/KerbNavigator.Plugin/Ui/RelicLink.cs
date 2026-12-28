using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Связь с модом KerbRelic (2026-12-23, просьба автора): звездолёт вынесен туда из Игни, и история корабля теперь его.
    /// Ссылки на его сборку нет, всё ищется по именам. Пока корабль в этом сохранении не найден, в «Атласе» нет ни строки
    /// о нём: иначе сюжет раскрылся бы раньше времени. Нет мода - тоже.
    /// <para>
    /// С 2026-12-28 кнопку мода можно убрать с панели (просьба автора): тогда всё его окно - на вкладке «Kerb Моды», и рисует
    /// его сам мод (<c>RelicWindow.DrawPage</c>), поэтому копия не расходится с окном. Окно «Оцените мод» без кнопки
    /// вызываем мы; счёт показов ведёт мод, так что дважды оно не приходит.
    /// </para>
    /// </summary>
    internal static class RelicLink
    {
        private const string Tag = "[KerbNavigator]";

        private static readonly ModSkin Skin = new ModSkin();
        private static readonly ModPage Window = new ModPage("KerbRelic.RelicWindow", "DrawPage", null, null);
        private const string HideKey = "relicHidden";

        private static bool _searched;
        private static Func<bool> _shipDialog;
        private static bool _windowYields;
        private static PropertyInfo _windowInstance, _windowBusy, _windowTyping, _windowAside, _windowRatingDue, _ratingAsked;
        private static MethodInfo _windowLeave, _windowAskRating, _holdRating;
        private static PropertyInfo _storyInstance;
        private static FieldInfo _storyFound;
        private static FieldInfo _storyStudied;
        private static FieldInfo _storyBody;
        private static PropertyInfo _storyStudying;
        private static PropertyInfo _storyRemaining;

        /// <summary>Эта версия мода умеет убирать свою кнопку и рисоваться в нашем окне.</summary>
        public static bool CanReplaceWindow
        {
            get
            {
                Search();
                // Копия упала - кнопка мода возвращается: без неё игрок остался бы без окна.
                return _windowYields && !Window.Failed;
            }
        }

        /// <summary>Настройка игрока «Убрать кнопку Kerb Relic», общая для всех сохранений; сначала выключена.</summary>
        public static bool HideWindow
        {
            get { return LocalSettings.Get(HideKey); }
            set { LocalSettings.Set(HideKey, value); }
        }

        /// <summary>
        /// Кнопки KerbRelic на панели нет, и её заменяет наша, со звездолётом. Читает и сам мод, по имени, раз в
        /// полсекунды, поэтому <b>не переименовывать</b> ни класс, ни свойство.
        /// </summary>
        public static bool ReplacesWindow
        {
            get { return HideWindow && CanReplaceWindow; }
        }

        /// <summary>Всё окно мода на нашей вкладке. Только из OnGUI.</summary>
        public static void DrawWindow()
        {
            if (!Window.Failed)
            {
                Window.Draw(Skin);
            }
        }

        /// <summary>Открыты справка или настройки мода: у них своё «Назад».</summary>
        public static bool WindowAside
        {
            get { return Flag(_windowAside); }
        }

        /// <summary>Под фокусом поле окна мода. Только из OnGUI.</summary>
        public static bool WindowTyping
        {
            get { return Flag(_windowTyping); }
        }

        /// <summary>
        /// Наше окно закрыли или кнопка мода сейчас вернётся: набранное в отчёте и отзыве копии стирается. Пока кнопка
        /// мода на месте, копии нет, и набранное в его окне не наше.
        /// </summary>
        public static void LeaveWindow()
        {
            if (ReplacesWindow)
            {
                Call(_windowLeave, Instance(), null);
            }
        }

        /// <summary>Пора спросить об оценке мода за него: его кнопки нет, и сам он не спросит.</summary>
        public static bool RatingDue
        {
            get { return ReplacesWindow && Flag(_windowRatingDue); }
        }

        /// <summary>Мод в этот запуск игры уже спрашивал об оценке.</summary>
        public static bool RatingAsked
        {
            get
            {
                Search();
                return _ratingAsked != null && (bool)_ratingAsked.GetValue(null, null);
            }
        }

        /// <summary>Мы спросили об оценке себя: мод в этот запуск игры не спрашивает.</summary>
        public static void HoldRating()
        {
            Search();
            Call(_holdRating, null, null);
        }

        /// <summary>Окно оценки мода; <paramref name="rated"/> - щёлкнули по звезде, страница отзыва в копии.</summary>
        public static void AskRating(Action rated)
        {
            Call(_windowAskRating, Instance(), new object[] { rated });
        }

        private static object Instance()
        {
            Search();
            var window = _windowInstance == null ? null : _windowInstance.GetValue(null, null) as MonoBehaviour;
            return window != null ? window : null;
        }

        private static bool Flag(PropertyInfo property)
        {
            object window = Instance();
            return property != null && window != null && (bool)property.GetValue(window, null);
        }

        private static void Call(MethodInfo method, object target, object[] args)
        {
            if (method == null || target == null && !method.IsStatic)
            {
                return;
            }
            try
            {
                method.Invoke(target, args);
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + " KerbRelic." + method.Name + " упал: " + e);
            }
        }

        /// <summary>
        /// Мод спрашивает о телепорте, новом месте звездолёта или оценке: IMGUI рисуется поверх диалогов игры.
        /// </summary>
        public static bool DialogOpen
        {
            get
            {
                Search();
                return Flag(_windowBusy) || _shipDialog != null && _shipDialog();
            }
        }

        /// <summary>История корабля для статьи тела <paramref name="bodyId"/>; <c>null</c> - писать в ней нечего.</summary>
        public static List<KeyValuePair<string, string>> Story(string bodyId)
        {
            var parts = new List<KeyValuePair<string, string>>();
            AddStory(parts, bodyId);
            return parts.Count > 0 ? parts : null;
        }

        /// <summary>
        /// Дописывает в статью тела историю корабля, если он лежит там: не больше, чем открыто в этом сохранении, по тем
        /// же правилам, что в окне KerbRelic. Не найден - ничего.
        /// </summary>
        public static void AddStory(List<KeyValuePair<string, string>> parts, string bodyId)
        {
            Search();
            object story = FoundStory();
            if (story == null || BodyOf(story) != bodyId)
            {
                return;
            }
            // Ключи начинаются с KerbIgni и в новом моде: при переносе их не переименовывали.
            IgniLink.Add(parts, "Ship", 1, 1);
            if ((bool)_storyStudied.GetValue(story))
            {
                // Ship2 и Ship3 - история корабля именно на Игни, на других телах от них только общий раздел.
                IgniLink.Add(parts, "Ship", bodyId == IgniLink.BodyId ? 2 : 4, 4);
                return;
            }
            string wait = (bool)_storyStudying.GetValue(story, null)
                ? IgniLink.Text("Studying", Remaining(story))
                : IgniLink.Text("GoThere");
            if (wait != null)
            {
                parts.Add(new KeyValuePair<string, string>(null, wait));
            }
        }

        /// <summary>Где и докуда открыта история: сменилось - статью собрать заново. В журнал не писать: тут тело.</summary>
        public static string StoryStage()
        {
            Search();
            object story = FoundStory();
            if (story == null)
            {
                return "none";
            }
            string stage = (bool)_storyStudied.GetValue(story) ? "all"
                : (bool)_storyStudying.GetValue(story, null) ? Remaining(story) : "found";
            // Тело - тоже: кнопка отладки переносит корабль, не меняя хода истории.
            return BodyOf(story) + " " + stage;
        }

        /// <summary>
        /// Имя тела, где лежит корабль; пусто - место ещё не выбрано. С 2026-12-24 тело у каждого сохранения своё, а в
        /// версии KerbRelic без поля корабль всегда на Игни.
        /// </summary>
        private static string BodyOf(object story)
        {
            return _storyBody == null ? IgniLink.BodyId : (string)_storyBody.GetValue(story);
        }

        /// <summary>Ход истории этого сохранения; <c>null</c> - звездолёт не найден, мода или сохранения нет.</summary>
        private static object FoundStory()
        {
            if (_storyInstance == null)
            {
                return null;
            }
            var story = _storyInstance.GetValue(null, null) as MonoBehaviour;
            return story != null && (bool)_storyFound.GetValue(story) ? story : null;
        }

        private static string Remaining(object story)
        {
            var left = (double)_storyRemaining.GetValue(story, null);
            return KSPUtil.PrintDateDelta(left, left < KSPUtil.dateTimeFormatter.Day, false, true);
        }

        private static void Search()
        {
            if (_searched)
            {
                return;
            }
            _searched = true;
            foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
            {
                if (loaded.assembly.GetName().Name != "KerbRelic")
                {
                    continue;
                }
                try
                {
                    Bind(loaded.assembly);
                }
                catch (Exception e)
                {
                    _windowYields = false;
                    _storyInstance = null;
                    Debug.LogError(Tag + " связь с модом KerbRelic не удалась: " + e);
                }
                return;
            }
        }

        private static void Bind(Assembly assembly)
        {
            Type story = assembly.GetType("KerbRelic.KerbIgniStory");
            if (story != null)
            {
                _storyFound = story.GetField("found", ModPage.Members);
                _storyStudied = story.GetField("studied", ModPage.Members);
                _storyBody = story.GetField("shipBody", ModPage.Members);
                _storyStudying = story.GetProperty("Studying", ModPage.Members);
                _storyRemaining = story.GetProperty("Remaining", ModPage.Members);
                // Последним и только целиком: есть Instance - есть и остальное.
                if (_storyFound != null && _storyStudied != null && _storyStudying != null && _storyRemaining != null)
                {
                    _storyInstance = story.GetProperty("Instance", ModPage.Statics);
                }
            }

            BindWindow(assembly);
            if (!_windowYields || _storyInstance == null)
            {
                Debug.LogWarning(Tag + " мод KerbRelic есть, но в этой версии не нашлось истории или окна");
            }

            Type ship = assembly.GetType("KerbRelic.ShipControls");
            PropertyInfo dialog = ship != null ? ship.GetProperty("DialogOpen", ModPage.Statics) : null;
            if (dialog != null)
            {
                _shipDialog = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), dialog.GetGetMethod(true));
            }
        }

        // Прежняя версия мода без этих имён: настройки «Убрать кнопку» тогда просто нет.
        private static void BindWindow(Assembly assembly)
        {
            Type window = assembly.GetType("KerbRelic.RelicWindow");
            if (window == null || window.GetMethod("NavigatorReplaces", ModPage.Statics) == null
                || !Window.Bind(assembly) || !Skin.Bind(assembly, "KerbRelic.RelicSkin"))
            {
                return;
            }
            _windowInstance = window.GetProperty("Instance", ModPage.Statics);
            _windowBusy = window.GetProperty("Busy", ModPage.Members);
            _windowTyping = window.GetProperty("Typing", ModPage.Members);
            _windowAside = window.GetProperty("Aside", ModPage.Members);
            _windowRatingDue = window.GetProperty("RatingDue", ModPage.Members);
            _ratingAsked = window.GetProperty("RatingAsked", ModPage.Statics);
            _windowLeave = window.GetMethod("LeavePage", ModPage.Members);
            _windowAskRating = window.GetMethod("AskRating", ModPage.Members);
            _holdRating = window.GetMethod("HoldRating", ModPage.Statics);
            _windowYields = _windowBusy != null && _windowTyping != null && _windowAside != null && _windowRatingDue != null
                            && _ratingAsked != null && _windowLeave != null && _windowAskRating != null && _holdRating != null;
        }
    }
}
