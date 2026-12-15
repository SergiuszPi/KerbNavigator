using System;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Окно «Что нового в этой версии» (2026-12-15). Показывается в игре, при первом нажатии кнопки плагина
    /// после смены версии, а не при запуске: игрок к тому времени загрузил сохранение и сам пришёл к плагину.
    /// Единственная кнопка - «Закрыть», после неё открывается окно плагина.
    /// <para>
    /// Один раз на версию: номер версии, для которой окно показали, лежит в <see cref="LocalSettings"/>
    /// (ключ <see cref="SeenKey"/>) и общий для всех сохранений. Текст одной версии - ключи <c>newsTitle</c>
    /// и <c>newsText</c> в <see cref="SettingsStrings"/>.
    /// <b>При каждом релизе</b> их надо переписать и поднять <see cref="NewsVersion"/> до номера
    /// выпускаемой версии: пока номера не совпадают, окно не показывается, чтобы игроку не пришёл текст
    /// прошлой версии под новым номером.
    /// </para>
    /// </summary>
    internal static class StartNotices
    {
        private const string SeenKey = "newsSeen";

        /// <summary>Версия, о которой написан текст новостей, в виде 10000*мажорная + 100*минорная + патч (0.7.1 - 701).</summary>
        public const int NewsVersion = 701;

        /// <summary>Номер версии загруженной сборки в том же виде.</summary>
        public static int CurrentVersion
        {
            get
            {
                Version v = typeof(StartNotices).Assembly.GetName().Version;
                return v.Major * 10000 + v.Minor * 100 + Math.Max(v.Build, 0);
            }
        }

        /// <summary>Ждёт ли игрока окно новостей перед окном плагина.</summary>
        public static bool Pending
        {
            get { return CurrentVersion == NewsVersion && LocalSettings.GetInt(SeenKey) != CurrentVersion; }
        }

        /// <summary>Показать окно новостей и вызвать <paramref name="done"/> после его кнопки.</summary>
        public static void Run(Action done)
        {
            // Отмечается при показе, а не при закрытии: окно «один раз» и тогда, когда игра закрыта, не дойдя до кнопки.
            LocalSettings.SetInt(SeenKey, CurrentVersion);

            int v = CurrentVersion;
            string version = (v / 10000) + "." + (v / 100 % 100) + "." + (v % 100);

            var dialog = new MultiOptionDialog(
                "KerbNavigatorNews",
                SettingsStrings.T("newsText"),
                string.Format(SettingsStrings.T("newsTitle"), version),
                UISkinManager.defaultSkin,
                new DialogGUIButton(SettingsStrings.T("newsClose"), delegate { done(); }));

            PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }
    }
}
