using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Предупреждение о включённой отладке (2026-12-11). Настройка общая для всех сохранений и живёт в
    /// файле PluginData, поэтому её легко забыть включённой после поиска ошибки: автопилоты пишут в
    /// KSP.log раз в секунду, в полёте идёт замер дрожания, журнал растёт, игра чуть тормозит, а причины
    /// игрок не видит.
    /// <para>
    /// С 2026-12-15 отладку, оставшуюся включённой с прошлого запуска, лаунчер просто выключает при
    /// старте (<c>KerbNavigatorLauncher.Awake</c>), без окон. Окно остаётся для отладки, которую игрок
    /// включил сам в этой сессии: оно молчит, пока отладка не продержится <see cref="Delay"/> секунд
    /// подряд, и выходит один раз за этот «период включения» в любой сцене. Закрыл и снова открыл окно
    /// плагина - ничего не появляется, а забытая на четверть часа отладка напомнит о себе. Выключил и
    /// включил заново - период начался сначала. «Оставить» тоже закрывает период: второй раз окно за
    /// него не придёт.
    /// </para>
    /// </summary>
    internal static class DebugWarning
    {
        private const string DialogName = "KerbNavigatorDebugWarning";

        /// <summary>Сколько секунд отладка должна быть включена подряд, прежде чем игрок, включивший её сам, увидит окно.</summary>
        public const float Delay = 15f * 60f;

        // Идёт ли период включения и когда он начался (Time.realtimeSinceStartup).
        private static bool _active;
        private static float _since;
        private static bool _warned;

        /// <summary>Раз в несколько секунд из лаунчера.</summary>
        public static void Tick()
        {
            if (!DebugMode.On)
            {
                _active = false;
                _warned = false;
                return;
            }

            if (!_active)
            {
                _active = true;
                _since = Time.realtimeSinceStartup;
            }

            if (!_warned && (Time.realtimeSinceStartup - _since >= Delay))
            {
                _warned = true;
                Show();
            }
        }

        private static void Show()
        {
            Debug.LogWarning("[KerbNavigator] отладка включена (настройки, шестерёнка): автопилоты пишут в журнал раз в секунду");

            var dialog = new MultiOptionDialog(
                DialogName,
                SettingsStrings.T("debugWarnText"),
                SettingsStrings.T("debugWarnTitle"),
                UISkinManager.defaultSkin,
                new DialogGUIButton(SettingsStrings.T("debugWarnOff"), delegate { DebugMode.On = false; }),
                new DialogGUIButton(SettingsStrings.T("debugWarnKeep"), delegate { }));

            PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }
    }
}
