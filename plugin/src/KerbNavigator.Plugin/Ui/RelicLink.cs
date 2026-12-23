using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Связь с модом KerbRelic (2026-12-23, просьба автора): звездолёт вынесен туда из Игни, и «Детали» с историей корабля
    /// теперь его. Ссылки на его сборку нет, всё ищется по именам. Пока корабль в этом сохранении не найден, здесь нет ни
    /// вкладки, ни строки о нём: иначе сюжет раскрылся бы раньше времени. Нет мода - тоже.
    /// </summary>
    internal static class RelicLink
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Начало имён полей ввода у деталей (<c>PartTuner.FocusPrefix</c>).</summary>
        private const string FieldPrefix = "kerbIgniPart.";

        private static readonly ModPage Parts = new ModPage("KerbRelic.PartTuner", "Draw", "DrawButtons", "NoteParts");
        private static readonly ModSkin Skin = new ModSkin();

        private static bool _searched;
        private static bool _partsFound;
        private static Func<bool> _shipDialog;
        private static PropertyInfo _storyInstance;
        private static FieldInfo _storyFound;
        private static FieldInfo _storyStudied;
        private static PropertyInfo _storyStudying;
        private static PropertyInfo _storyRemaining;

        /// <summary>Есть что показать на вкладке «Детали»: мод стоит, и звездолёт в этом сохранении найден.</summary>
        public static bool PartsShown
        {
            get
            {
                Search();
                return _partsFound && FoundStory() != null;
            }
        }

        /// <summary>
        /// Рисует числа деталей. <c>null</c> - нарисованы; иначе надпись вместо них: где они доступны или
        /// <paramref name="error"/>.
        /// </summary>
        public static string DrawParts(string error)
        {
            if (Parts.Failed)
            {
                return error;
            }
            return Parts.Draw(Skin) ? null : IgniLink.Text(Parts.Note);
        }

        public static void DrawPartsButtons()
        {
            Parts.DrawButtons(Skin);
        }

        /// <summary>Под фокусом поле числа детали. Только из OnGUI.</summary>
        public static bool Typing
        {
            get { return GUI.GetNameOfFocusedControl().StartsWith(FieldPrefix, StringComparison.Ordinal); }
        }

        /// <summary>Мод спрашивает о телепорте или новом месте звездолёта: IMGUI рисуется поверх диалогов игры.</summary>
        public static bool DialogOpen
        {
            get
            {
                Search();
                return _shipDialog != null && _shipDialog();
            }
        }

        /// <summary>
        /// Дописывает в статью историю корабля: не больше, чем открыто в этом сохранении, по тем же правилам, что в окне
        /// KerbRelic. Не найден - ничего.
        /// </summary>
        public static void AddStory(List<KeyValuePair<string, string>> parts)
        {
            Search();
            object story = FoundStory();
            if (story == null)
            {
                return;
            }
            // Ключи начинаются с KerbIgni и в новом моде: при переносе их не переименовывали.
            IgniLink.Add(parts, "Ship", 1, 1);
            if ((bool)_storyStudied.GetValue(story))
            {
                IgniLink.Add(parts, "Ship", 2, 4);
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

        /// <summary>Докуда открыта история: сменилось - статью собрать заново.</summary>
        public static string StoryStage()
        {
            Search();
            object story = FoundStory();
            if (story == null)
            {
                return "none";
            }
            if ((bool)_storyStudied.GetValue(story))
            {
                return "all";
            }
            return (bool)_storyStudying.GetValue(story, null) ? Remaining(story) : "found";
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
                    _partsFound = false;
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
                _storyStudying = story.GetProperty("Studying", ModPage.Members);
                _storyRemaining = story.GetProperty("Remaining", ModPage.Members);
                // Последним и только целиком: есть Instance - есть и остальное.
                if (_storyFound != null && _storyStudied != null && _storyStudying != null && _storyRemaining != null)
                {
                    _storyInstance = story.GetProperty("Instance", ModPage.Statics);
                }
            }

            _partsFound = Parts.Bind(assembly) & Skin.Bind(assembly, "KerbRelic.RelicSkin");
            if (!_partsFound || _storyInstance == null)
            {
                Debug.LogWarning(Tag + " мод KerbRelic есть, но в этой версии не нашлось чисел деталей или истории");
            }

            Type ship = assembly.GetType("KerbRelic.ShipControls");
            PropertyInfo dialog = ship != null ? ship.GetProperty("DialogOpen", ModPage.Statics) : null;
            if (dialog != null)
            {
                _shipDialog = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), dialog.GetGetMethod(true));
            }
        }
    }
}
