using System;
using System.Collections.Generic;
using System.Reflection;
using KSP.Localization;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>Подвкладки настроек «Игни», по порядку показа.</summary>
    internal enum IgniPage
    {
        Atmo,
        Surface,
        Volcano,
        Crystal,
        Fountain,
        Voice,
        Parts
    }

    /// <summary>
    /// Связь с модом «Игни» (2026-12-23, просьба автора): его ползунки - во вкладке настроек, его история - в «Атласе».
    /// Ссылки на его сборку нет, и сам он об этом не знает: классы и методы ищутся по именам, рисует страницы он сам.
    /// Прежняя связь (<c>IgniDebug</c>, 2026-12-16) включала его отдельные окна и умерла вместе с ними: класса
    /// <c>IgniSettings</c> у Игни больше нет. Чего-то не нашлось (другая версия) - вкладки нет, в журнале строка.
    /// </summary>
    internal static class IgniLink
    {
        public const string BodyId = "Igni";

        private const string Tag = "[KerbNavigator]";
        private const string StoryPrefix = "#LOC_KerbIgni_Story_";

        /// <summary>Начало имён полей ввода у деталей Игни (<c>PartTuner.FocusPrefix</c>).</summary>
        private const string FieldPrefix = "kerbIgniPart.";

        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>Страница ползунков: у какого класса и каким методом рисуется, и надпись, когда её здесь нет.</summary>
        private sealed class Tuner
        {
            public Tuner(string type, string draw, string note)
            {
                _type = type;
                _drawName = draw;
                Note = note;
            }

            private readonly string _type;
            private readonly string _drawName;
            private PropertyInfo _instance;
            private PropertyInfo _ready;
            private MethodInfo _draw;
            private MonoBehaviour _drawFor;
            private Action _drawCall;

            public readonly string Note;
            public bool Failed;

            public bool Bind(Assembly assembly)
            {
                Type type = assembly.GetType(_type);
                if (type == null)
                {
                    return false;
                }
                _instance = type.GetProperty("Instance", Statics);
                _ready = type.GetProperty("Ready", Members);
                _draw = type.GetMethod(_drawName, Members, null, Type.EmptyTypes, null);
                return _instance != null && _ready != null && _draw != null;
            }

            /// <summary>Объект этой сцены; <c>null</c> - его нет или он ещё не готов.</summary>
            public MonoBehaviour Current()
            {
                var current = _instance.GetValue(null, null) as MonoBehaviour;
                return current != null && (bool)_ready.GetValue(current, null) ? current : null;
            }

            public void Draw(MonoBehaviour current)
            {
                // Делегат, а не Invoke: исключение приходит как есть, без обёртки. У каждой сцены объект свой.
                if (_drawFor != current)
                {
                    _drawFor = current;
                    _drawCall = (Action)Delegate.CreateDelegate(typeof(Action), current, _draw);
                }
                _drawCall();
            }
        }

        // По порядку IgniPage.
        private static readonly Tuner[] Tuners =
        {
            new Tuner("KerbIgni.AtmoTuner", "Draw", "NoteAtmo"),
            new Tuner("KerbIgni.SurfaceTuner", "Draw", "NoteFlight"),
            new Tuner("KerbIgni.VolcanoTuner", "Draw", "NoteFlight"),
            new Tuner("KerbIgni.VolcanoTuner", "DrawCrystals", "NoteFlight"),
            new Tuner("KerbIgni.VolcanoTuner", "DrawFountains", "NoteFlight"),
            // Выбор голоса истории; появился у Игни позже остальных, поэтому необязателен.
            new Tuner("KerbIgni.StoryVoice", "Draw", null),
            new Tuner("KerbIgni.PartTuner", "Draw", "NoteParts"),
        };

        private static bool _searched;
        private static bool _pagesFound;
        private static bool _voiceFound;
        private static Action _voiceTest;
        private static Type _skinType;
        private static FieldInfo _skinField;
        private static PropertyInfo _skinStale;
        private static object _skin;
        private static FieldInfo _surfaceOpened;
        private static MethodInfo _teleport;
        private static PropertyInfo _teleportReady;
        private static PropertyInfo _storyInstance;
        private static FieldInfo _storyFound;
        private static FieldInfo _storyStudied;
        private static PropertyInfo _storyStudying;
        private static PropertyInfo _storyRemaining;

        /// <summary>
        /// Стоит ли сам мод. Для значка на панели: он рисуется ещё в главном меню, где тел нет, а подвкладки
        /// настроек ему не нужны.
        /// </summary>
        public static bool Installed
        {
            get
            {
                foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
                {
                    if (loaded.assembly.GetName().Name == "KerbIgni")
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// Есть и мод, и планета: без планеты (сломан Kopernicus или конфиг) настраивать нечего. Тела появляются после
        /// загрузки сохранения, поэтому ответ не запоминается.
        /// </summary>
        public static bool Available
        {
            get
            {
                Search();
                return _pagesFound && BodyExists();
            }
        }

        /// <summary>
        /// Есть ли подвкладка сейчас. Числа деталей меняют баланс, поэтому только под отладкой, как в окне самого Игни.
        /// </summary>
        public static bool Shown(IgniPage page)
        {
            return page == IgniPage.Parts ? DebugMode.On : page != IgniPage.Voice || _voiceFound;
        }

        /// <summary>
        /// Рисует страницу ползунков. <c>null</c> - нарисована; иначе надпись вместо неё: где эти настройки доступны
        /// или <paramref name="error"/>.
        /// </summary>
        public static string Draw(IgniPage page, string error)
        {
            Tuner tuner = Tuners[(int)page];
            if (tuner.Failed)
            {
                return error;
            }

            GUISkin was = GUI.skin;
            try
            {
                MonoBehaviour current = tuner.Current();
                if (current == null)
                {
                    return tuner.Note != null ? Text(tuner.Note) : null;
                }
                // Стиль Игни создаётся до смены GUI.skin: его основа - обычный скин Unity.
                GUI.skin = Skin();
                tuner.Draw(current);
                // Кнопки диалогов раскрывают сюжет.
                if (page == IgniPage.Voice && DebugMode.On && _voiceTest != null)
                {
                    _voiceTest();
                }
                return null;
            }
            catch (ExitGUIException)
            {
                throw;
            }
            catch (Exception e)
            {
                // Чужая страница не должна ронять окно: дальше на её месте надпись.
                tuner.Failed = true;
                Debug.LogError(Tag + " страница Игни «" + page + "» отключена: " + e);
                return null;
            }
            finally
            {
                GUI.skin = was;
            }
        }

        /// <summary>
        /// Каждый кадр, пока открыта страница «Земля»: Игни готовит цвета поверхности только после первого её показа.
        /// </summary>
        public static void KeepSurface()
        {
            MonoBehaviour current = Tuners[(int)IgniPage.Surface].Current();
            if (current != null && _surfaceOpened != null)
            {
                _surfaceOpened.SetValue(current, true);
            }
        }

        /// <summary>Под фокусом поле числа детали. Только из OnGUI.</summary>
        public static bool Typing
        {
            get { return GUI.GetNameOfFocusedControl().StartsWith(FieldPrefix, StringComparison.Ordinal); }
        }

        /// <summary>Перенос к звездолёту (2026-12-17): активен в полёте на Игни.</summary>
        public static bool TeleportAvailable
        {
            get
            {
                Search();
                return _teleport != null && _teleportReady != null && (bool)_teleportReady.GetValue(null, null);
            }
        }

        public static void Teleport()
        {
            if (TeleportAvailable)
            {
                _teleport.Invoke(null, null);
            }
        }

        /// <summary>
        /// История для «Атласа»: заголовок и текст по разделам, на языке игры - тексты лежат в переводах Игни. О
        /// звездолёте ни слова, пока его не нашли, и не больше, чем открыто в этом сохранении: правила те же, что в окне
        /// Игни. <c>null</c> - мода или текстов нет.
        /// </summary>
        public static List<KeyValuePair<string, string>> Story()
        {
            Search();
            var parts = new List<KeyValuePair<string, string>>();
            Add(parts, "Planet", 1, 3);
            if (parts.Count == 0)
            {
                return null;
            }

            object story = StoryState();
            if (story == null || !(bool)_storyFound.GetValue(story))
            {
                return parts;
            }
            Add(parts, "Ship", 1, 1);
            if ((bool)_storyStudied.GetValue(story))
            {
                Add(parts, "Ship", 2, 4);
            }
            else
            {
                string wait = (bool)_storyStudying.GetValue(story, null) ? Text("Studying", Remaining(story)) : Text("GoThere");
                if (wait != null)
                {
                    parts.Add(new KeyValuePair<string, string>(null, wait));
                }
            }
            return parts;
        }

        /// <summary>Докуда открыта история: сменилось - статью собрать заново.</summary>
        public static string StoryStage()
        {
            Search();
            object story = StoryState();
            if (story == null || !(bool)_storyFound.GetValue(story))
            {
                return "planet";
            }
            if ((bool)_storyStudied.GetValue(story))
            {
                return "all";
            }
            return (bool)_storyStudying.GetValue(story, null) ? Remaining(story) : "found";
        }

        private static object StoryState()
        {
            if (_storyInstance == null)
            {
                return null;
            }
            var story = _storyInstance.GetValue(null, null) as MonoBehaviour;
            return story != null ? story : null;
        }

        private static string Remaining(object story)
        {
            var left = (double)_storyRemaining.GetValue(story, null);
            return KSPUtil.PrintDateDelta(left, left < KSPUtil.dateTimeFormatter.Day, false, true);
        }

        private static void Add(List<KeyValuePair<string, string>> parts, string prefix, int from, int to)
        {
            for (int i = from; i <= to; i++)
            {
                string text = Text(prefix + i + "Text");
                if (text != null)
                {
                    parts.Add(new KeyValuePair<string, string>(Text(prefix + i + "Title"), text));
                }
            }
        }

        /// <summary>Текст Игни на языке игры; <c>null</c> - такого ключа нет.</summary>
        private static string Text(string key, params object[] args)
        {
            string text = args.Length == 0 ? Localizer.Format(StoryPrefix + key) : Localizer.Format(StoryPrefix + key, args);
            return string.IsNullOrEmpty(text) || text.StartsWith("#LOC_", StringComparison.Ordinal) ? null : text;
        }

        /// <summary>Unity могла выгрузить текстуры при смене сцены - тогда стиль создаётся заново.</summary>
        private static GUISkin Skin()
        {
            if (_skin == null || (bool)_skinStale.GetValue(_skin, null))
            {
                _skin = Activator.CreateInstance(_skinType, true);
            }
            return (GUISkin)_skinField.GetValue(_skin);
        }

        private static bool BodyExists()
        {
            // В цехе FlightGlobals может не быть, а детали Игни настраивают именно там (2026-12-22): тогда тела
            // берутся у PSystemManager, он живёт во всех сценах.
            List<CelestialBody> bodies = FlightGlobals.fetch != null ? FlightGlobals.Bodies
                : PSystemManager.Instance != null ? PSystemManager.Instance.localBodies : null;
            if (bodies == null)
            {
                return false;
            }
            foreach (CelestialBody body in bodies)
            {
                if (body != null && body.bodyName == BodyId)
                {
                    return true;
                }
            }
            return false;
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
                if (loaded.assembly.GetName().Name != "KerbIgni")
                {
                    continue;
                }
                try
                {
                    Bind(loaded.assembly);
                }
                catch (Exception e)
                {
                    _pagesFound = false;
                    Debug.LogError(Tag + " связь с модом Игни не удалась: " + e);
                }
                return;
            }
        }

        private static void Bind(Assembly assembly)
        {
            bool found = true;
            for (int i = 0; i < Tuners.Length; i++)
            {
                bool bound = Tuners[i].Bind(assembly);
                if (i == (int)IgniPage.Voice)
                {
                    _voiceFound = bound;
                }
                else
                {
                    found &= bound;
                }
            }
            Type voice = assembly.GetType("KerbIgni.StoryVoice");
            MethodInfo test = voice != null ? voice.GetMethod("DrawTest", Statics, null, Type.EmptyTypes, null) : null;
            _voiceTest = test != null ? (Action)Delegate.CreateDelegate(typeof(Action), test) : null;
            _skinType = assembly.GetType("KerbIgni.IgniSkin");
            if (_skinType != null)
            {
                _skinField = _skinType.GetField("Skin", Members);
                _skinStale = _skinType.GetProperty("Stale", Members);
            }
            _pagesFound = found && _skinField != null && _skinStale != null;
            if (!_pagesFound)
            {
                Debug.LogWarning(Tag + " мод Игни есть, но страниц настроек в этой версии не нашлось: вкладки «Игни» не будет");
            }

            Type surface = assembly.GetType("KerbIgni.SurfaceTuner");
            _surfaceOpened = surface != null ? surface.GetField("Opened", Members) : null;

            Type teleport = assembly.GetType("KerbIgni.RuinsTeleport");
            if (teleport != null)
            {
                _teleport = teleport.GetMethod("Teleport", Statics, null, Type.EmptyTypes, null);
                _teleportReady = teleport.GetProperty("Available", Statics);
            }

            Type story = assembly.GetType("KerbIgni.KerbIgniStory");
            if (story != null)
            {
                _storyFound = story.GetField("found", Members);
                _storyStudied = story.GetField("studied", Members);
                _storyStudying = story.GetProperty("Studying", Members);
                _storyRemaining = story.GetProperty("Remaining", Members);
                // Последним и только целиком: есть Instance - есть и остальное.
                if (_storyFound != null && _storyStudied != null && _storyStudying != null && _storyRemaining != null)
                {
                    _storyInstance = story.GetProperty("Instance", Statics);
                }
            }
        }
    }
}
