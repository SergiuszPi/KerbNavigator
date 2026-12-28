using System;
using System.Collections.Generic;
using System.Reflection;
using KSP.Localization;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>Страницы «Игни» на вкладке «Kerb Моды», по порядку показа.</summary>
    internal enum IgniPage
    {
        Forecast,
        Atmo,
        Surface,
        Volcano,
        Crystal,
        Fountain,
        Season
    }

    /// <summary>
    /// Связь с модом «Игни» (2026-12-23, просьба автора): его ползунки - на вкладке «Kerb Моды», его история - в «Атласе».
    /// Ссылки на его сборку нет: классы и методы ищутся по именам, рисует страницы он сам.
    /// Прежняя связь (<c>IgniDebug</c>, 2026-12-16) включала его отдельные окна и умерла вместе с ними: класса
    /// <c>IgniSettings</c> у Игни больше нет. Чего-то не нашлось (другая версия) - вкладки нет, в журнале строка.
    /// Звездолёт, «Детали» и озвучка с 2026-12-23 в моде KerbRelic (<see cref="RelicLink"/>): пока они искались здесь,
    /// без них пропадала вся вкладка «Игни».
    /// </summary>
    internal static class IgniLink
    {
        public const string BodyId = "Igni";

        private const string Tag = "[KerbNavigator]";
        private const string HideKey = "igniHidden";
        private const string StoryPrefix = "#LOC_KerbIgni_Story_";

        // По порядку IgniPage.
        private static readonly ModPage[] Pages =
        {
            new ModPage("KerbIgni.ForecastPage", "Draw", "DrawButtons", "NoteFlight"),
            new ModPage("KerbIgni.AtmoTuner", "Draw", "DrawButtons", "NoteAtmo"),
            new ModPage("KerbIgni.SurfaceTuner", "Draw", "DrawButtons", "NoteFlight"),
            new ModPage("KerbIgni.VolcanoTuner", "Draw", "DrawButtons", "NoteFlight"),
            new ModPage("KerbIgni.VolcanoTuner", "DrawCrystals", "DrawCrystalButtons", "NoteFlight"),
            new ModPage("KerbIgni.VolcanoTuner", "DrawFountains", "DrawFountainButtons", "NoteFlight"),
            new ModPage("KerbIgni.VolcanoTuner", "DrawSeason", "DrawSeasonButtons", "NoteFlight"),
        };

        private static readonly ModSkin Skin = new ModSkin();

        private static bool _searched;
        private static bool _pagesFound;
        private static FieldInfo _surfaceOpened;
        private static bool _windowYields;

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
        /// Можно ли предложить убрать кнопку Игни с панели: здесь есть всё, что в его окне, - ползунки, история и
        /// справка, - и эта версия Игни умеет кнопку убирать.
        /// </summary>
        public static bool CanReplaceWindow
        {
            get { return Available && _windowYields && Text("Planet1Text") != null; }
        }

        /// <summary>Настройка игрока «Убрать кнопку Игни», общая для всех сохранений; сначала выключена.</summary>
        public static bool HideWindow
        {
            get { return LocalSettings.Get(HideKey); }
            set { LocalSettings.Set(HideKey, value); }
        }

        /// <summary>
        /// Кнопки Игни на панели нет, и её заменяет наша, со спутником. Читает и сам Игни, по имени (2026-12-23), раз в
        /// полсекунды, поэтому <b>не переименовывать</b> ни класс, ни свойство.
        /// </summary>
        public static bool ReplacesWindow
        {
            get { return HideWindow && CanReplaceWindow; }
        }

        /// <summary>
        /// Рисует страницу ползунков. <c>null</c> - нарисована; иначе надпись вместо неё: где эти настройки доступны
        /// или <paramref name="error"/>.
        /// </summary>
        public static string Draw(IgniPage page, string error)
        {
            ModPage current = Pages[(int)page];
            if (current.Failed)
            {
                return error;
            }
            return current.Draw(Skin) ? null : Text(current.Note);
        }

        /// <summary>Нужен ли странице нижний ряд под кнопки.</summary>
        public static bool HasButtons(IgniPage page)
        {
            return Pages[(int)page].HasButtons;
        }

        /// <summary>Кнопки страницы в нижний ряд окна (2026-12-23), см. <see cref="ModPage.DrawButtons"/>.</summary>
        public static void DrawButtons(IgniPage page)
        {
            Pages[(int)page].DrawButtons(Skin);
        }

        /// <summary>
        /// Каждый кадр, пока открыта страница «Земля»: Игни готовит цвета поверхности только после первого её показа.
        /// </summary>
        public static void KeepSurface()
        {
            MonoBehaviour current = Pages[(int)IgniPage.Surface].Current();
            if (current != null && _surfaceOpened != null)
            {
                _surfaceOpened.SetValue(current, true);
            }
        }

        /// <summary>
        /// История для «Атласа»: заголовок и текст по разделам, на языке игры - тексты лежат в переводах Игни. Разделы о
        /// звездолёте дописывает KerbRelic, когда он установлен и найденный корабль лежит на Игни. В конце
        /// справка из окна Игни: своей кнопки у него рядом с нами может не быть. <c>null</c> - мода или текстов нет.
        /// </summary>
        public static List<KeyValuePair<string, string>> Story()
        {
            var parts = new List<KeyValuePair<string, string>>();
            Add(parts, "Planet", 1, 4);
            if (parts.Count == 0)
            {
                return null;
            }
            RelicLink.AddStory(parts, BodyId);
            Add(parts, "Route");
            Add(parts, "Help3");
            return parts;
        }

        /// <summary>Справка о ползунках и о том, где лежат их числа: в «Атласе» ей не место, она под самими ползунками.</summary>
        public static List<KeyValuePair<string, string>> TunerHelp()
        {
            var parts = new List<KeyValuePair<string, string>>();
            Add(parts, "Help", 4, 5);
            return parts;
        }

        internal static void Add(List<KeyValuePair<string, string>> parts, string prefix, int from, int to)
        {
            for (int i = from; i <= to; i++)
            {
                Add(parts, prefix + i);
            }
        }

        private static void Add(List<KeyValuePair<string, string>> parts, string key)
        {
            string text = Text(key + "Text");
            if (text != null)
            {
                parts.Add(new KeyValuePair<string, string>(Text(key + "Title"), text));
            }
        }

        /// <summary>Текст Игни или KerbRelic на языке игры, начало ключей у них общее; <c>null</c> - такого ключа нет.</summary>
        internal static string Text(string key, params object[] args)
        {
            string text = args.Length == 0 ? Localizer.Format(StoryPrefix + key) : Localizer.Format(StoryPrefix + key, args);
            return string.IsNullOrEmpty(text) || text.StartsWith("#LOC_", StringComparison.Ordinal) ? null : text;
        }

        private static bool BodyExists()
        {
            // В цехе FlightGlobals может не быть: тогда тела берутся у PSystemManager, он живёт во всех сценах.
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
            bool found = Skin.Bind(assembly, "KerbIgni.IgniSkin");
            foreach (ModPage page in Pages)
            {
                found &= page.Bind(assembly);
            }
            _pagesFound = found;
            if (!_pagesFound)
            {
                Debug.LogWarning(Tag + " мод Игни есть, но страниц настроек в этой версии не нашлось: вкладки «Игни» не будет");
            }

            Type surface = assembly.GetType("KerbIgni.SurfaceTuner");
            _surfaceOpened = surface != null ? surface.GetField("Opened", ModPage.Members) : null;

            Type window = assembly.GetType("KerbIgni.IgniWindow");
            _windowYields = window != null && window.GetMethod("NavigatorReplaces", ModPage.Statics) != null;
        }
    }
}
