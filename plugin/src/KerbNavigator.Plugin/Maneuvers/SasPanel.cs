using System.Reflection;
using KerbNavigator.Domain.Maneuvers;
using KSP.UI.Screens.Flight;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Пересборка списка режимов у панели SAS игры (<see cref="SasModes"/>, 2026-12-08). Раз в секунду в полёте, при
    /// включённом SAS: список панели (<c>VesselAutopilotUI.activeModes</c>) разошёлся с тем, что аппарат умеет сейчас
    /// (<c>APSkillExtensions.AvailableAtLevel</c>), - панели ставится <c>requiresUpdate = 1</c>, и в следующем кадре она
    /// сама пересобирает список (<c>SetPilotSkill</c>), как при смене аппарата. Оба поля закрытые; нет их (другая сборка
    /// игры) - правки нет, раз написано в журнал. Упакованный аппарат и аппарат, что сейчас не умеет ничего (зонд в
    /// гибернации при ускорении), не трогает: пустой список панель сама превращает в выключенный SAS.
    /// Решает домен, здесь только чтение игры.
    /// </summary>
    internal static class SasPanel
    {
        private const string Tag = "[KerbNavigator]";
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static readonly FieldInfo ActiveModes = typeof(VesselAutopilotUI).GetField("activeModes", Flags);
        private static readonly FieldInfo RequiresUpdate = typeof(VesselAutopilotUI).GetField("requiresUpdate", Flags);

        private static VesselAutopilotUI _panel;
        private static float _checkAt;
        private static bool _missingLogged;

        /// <summary>Из Update хозяина окна, каждый кадр; сама проверка - раз в секунду.</summary>
        public static void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || Time.realtimeSinceStartup < _checkAt)
            {
                return;
            }
            _checkAt = Time.realtimeSinceStartup + 1f;

            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.packed || vessel.isEVA || !vessel.IsControllable
                || !vessel.ActionGroups[KSPActionGroup.SAS])
            {
                return;
            }
            if (ActiveModes == null || RequiresUpdate == null)
            {
                if (!_missingLogged)
                {
                    _missingLogged = true;
                    Debug.LogWarning(Tag + " у VesselAutopilotUI нет activeModes или requiresUpdate: список режимов SAS не проверяю");
                }
                return;
            }
            if (_panel == null)
            {
                _panel = UnityEngine.Object.FindObjectOfType<VesselAutopilotUI>();
                if (_panel == null)
                {
                    return;
                }
            }

            var listed = ActiveModes.GetValue(_panel) as VesselAutopilot.AutopilotMode[];
            int available = 0;
            // Как сама панель (SetPilotSkill): режим - номер кнопки, иначе при другом числе кнопок список не сошёлся бы никогда.
            int buttons = _panel.modeButtons == null ? 0 : _panel.modeButtons.Length;
            for (int i = 0; i < buttons; i++)
            {
                if (APSkillExtensions.AvailableAtLevel((VesselAutopilot.AutopilotMode)i, vessel))
                {
                    available++;
                }
            }
            int count = listed == null ? 0 : listed.Length;
            if (available == 0 || !SasModes.Stale(count, available) || (int)RequiresUpdate.GetValue(_panel) > 0)
            {
                return;
            }
            RequiresUpdate.SetValue(_panel, 1);
            Debug.Log(string.Format(
                "{0} панель SAS устарела: в ней режимов {1}, «{2}» умеет {3} - пересобираю, как при смене аппарата{4}",
                Tag, count, vessel.GetDisplayName(), available,
                count == 0 ? " (пустой список выключал SAS в каждом кадре)" : string.Empty));
        }
    }
}
