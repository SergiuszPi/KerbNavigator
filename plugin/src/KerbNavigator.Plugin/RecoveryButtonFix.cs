using System;
using System.Reflection;
using KerbNavigator.Domain;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator
{
    /// <summary>
    /// Оживляет кнопку «Вернуть аппарат», когда игра перестала её проверять (почему - <see cref="RecoveryButtonWatch"/>).
    /// Кнопку сами не трогаем: зовём закрытый <c>UpdateForVessel</c> панели, тот самый, что игра зовёт при смене
    /// положения аппарата, а открыть или нет решает она. Правка Harmony не нужна.
    /// </summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public sealed class RecoveryButtonFix : MonoBehaviour
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly RecoveryButtonWatch _watch = new RecoveryButtonWatch();
        private AltimeterSliderButtons _panel;
        private FieldInfo _state;
        private FieldInfo _allowed;
        private MethodInfo _update;
        private float _findAt;

        private void Start()
        {
            Type panel = typeof(AltimeterSliderButtons);
            _state = panel.GetField("state", Hidden);
            _allowed = panel.GetField("recoverButtonMissionAllowed", Hidden);
            _update = panel.GetMethod("UpdateForVessel", Hidden);
            if (_state == null || _allowed == null || _update == null)
            {
                Debug.LogWarning("[KerbNavigator] кнопка «Вернуть»: панель высотомера другая, не слежу");
                enabled = false;
            }
        }

        private void Update()
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null)
            {
                return;
            }
            if (_panel == null)
            {
                if (Time.realtimeSinceStartup < _findAt)
                {
                    return;
                }
                _findAt = Time.realtimeSinceStartup + 1f;
                _panel = FindObjectOfType<AltimeterSliderButtons>();
                if (_panel == null)
                {
                    return;
                }
            }
            int state = (int)_state.GetValue(_panel);
            bool stuck = RecoveryButtonWatch.Stuck(vessel.LandedOrSplashed && vessel.mainBody.isHomeWorld,
                FlightDriver.Pause, vessel.horizontalSrfSpeed, (bool)_allowed.GetValue(_panel), state);
            if (_watch.Step(Time.realtimeSinceStartup, stuck))
            {
                Debug.Log("[KerbNavigator] кнопка «Вернуть»: закрыта на земле (state " + state + ", положение "
                    + vessel.situation + "), запускаю проверку игры заново");
                _update.Invoke(_panel, new object[] { vessel });
            }
        }
    }
}
