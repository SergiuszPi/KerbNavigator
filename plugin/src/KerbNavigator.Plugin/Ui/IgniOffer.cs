using System;
using System.IO;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Предложение поставить мод Kerb.Igni тому, у кого его нет (2027-01-01, просьба автора): один раз абзацем в окне
    /// «Что нового» (<see cref="StartNotices"/>) и постоянной строкой на «Общих» в настройках. Поставить мод из игры
    /// нельзя, поэтому кнопка только открывает его страницу в браузере. Адрес зашит, из сети ничего не берётся.
    /// <para>
    /// Не на Windows молчим: шейдеры лавы у Kerb.Igni собраны только под неё.
    /// </para>
    /// </summary>
    internal static class IgniOffer
    {
        private const string Url = "https://sergiuszpi.github.io/KerbIgni/";

        /// <summary>
        /// Свой ключ, а не номер версии в <see cref="StartNotices"/>: абзац видят и те, у кого мод уже стоял, и новые
        /// игроки, и он не пропадает, когда у следующей версии появляются свои новости.
        /// </summary>
        private const string SeenKey = "igniOffered";

        private static bool? _available;
        private static bool _openRequested;

        /// <summary>
        /// Предлагать ли вообще. Смотрим и сборку, и папку: без своих зависимостей игра сборку мода не загружает, а
        /// предлагать поставленное незачем. Считается раз за запуск, поэтому разметка окна не меняется между проходами.
        /// </summary>
        public static bool Available
        {
            get
            {
                if (!_available.HasValue)
                {
                    _available = Application.platform == RuntimePlatform.WindowsPlayer && !Installed();
                }
                return _available.Value;
            }
        }

        /// <summary>Ждёт ли абзац в окне «Что нового».</summary>
        public static bool NewsPending
        {
            get { return Available && !LocalSettings.Get(SeenKey); }
        }

        public static void MarkShown()
        {
            LocalSettings.Set(SeenKey, true);
        }

        /// <summary>Кнопка в настройках: только намерение, браузер открывает <see cref="Update"/>.</summary>
        public static void RequestOpen()
        {
            _openRequested = true;
        }

        /// <summary>Каждый кадр, из Update хозяина окна.</summary>
        public static void Update()
        {
            if (_openRequested)
            {
                _openRequested = false;
                Open();
            }
        }

        public static void Open()
        {
            try
            {
                Application.OpenURL(Url);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] ссылка не открыта: " + e.Message);
            }
        }

        private static bool Installed()
        {
            foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
            {
                if (loaded.assembly.GetName().Name == "KerbIgni")
                {
                    return true;
                }
            }
            return Directory.Exists(Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbIgni"));
        }
    }
}
