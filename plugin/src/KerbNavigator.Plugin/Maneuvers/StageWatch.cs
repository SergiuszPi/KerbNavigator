using System.Collections.Generic;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Автоступени автопилота на ходу (2026-10-30, посадка и сближение) - те
    /// же правила, что у взлёта и «Выполнить манёвр» (<see cref="AutoStaging"/>):
    /// <list type="bullet">
    /// <item>выгорели ускорители, а центральный двигатель работает, - сброс
    /// (<see cref="AutoStaging.DropsSpent"/>);</item>
    /// <item>при открытом рычаге не осталось работающих двигателей 0,5 с -
    /// следующая ступень; двигатели ещё не включали - сразу;</item>
    /// <item>нельзя - ключ запрета (<see cref="AutoStaging.Blocker"/>), и
    /// автопилот останавливается; чужая блокировка ступеней - ждём.</item>
    /// </list>
    /// После переключения новые двигатели надо вести с нуля тяги - об этом
    /// говорит <c>staged</c> у <see cref="Check"/>.
    /// </summary>
    internal sealed class StageWatch
    {
        /// <summary>Работающих двигателей нет столько секунд - ступень выгорела, а не мигнула.</summary>
        private const double PreDelay = 0.5;

        /// <summary>После переключения столько секунд ждём, пока включатся двигатели ступени.</summary>
        private const double PostDelay = 1.0;

        /// <summary>Переключений подряд без тяги - не больше: ступень сброса, ступень двигателей и запас.</summary>
        private const int MaxStagings = 5;

        private float _stagedAt = -100f;
        private float _noThrustAt = -1f;
        private int _stagings;

        /// <summary>Двигатели ещё не давали тяги: их включит ступень.</summary>
        public bool Igniting { get; private set; }

        /// <summary>
        /// Что со ступенями сейчас - ключ строки (те же, что у взлёта:
        /// <c>ascStage</c>, <c>ascDrop</c>, <c>ascIgnite</c>, <c>ascStageLocked</c>);
        /// <c>null</c> - ничего.
        /// </summary>
        public string Staging { get; private set; }

        public void Reset(bool igniting)
        {
            _stagedAt = -100f;
            _noThrustAt = -1f;
            _stagings = 0;
            Igniting = igniting;
            Staging = null;
        }

        /// <summary>
        /// Раз в кадр, пока автопилот ведёт тягу. <c>null</c> - дальше;
        /// иначе ключ запрета исполнителя (<c>execNoStage</c>,
        /// <c>execStageEngines</c>, <c>execStageChute</c>) - стоп.
        /// </summary>
        /// <param name="engines">Работающие двигатели - для тяги, которую они дают сейчас.</param>
        /// <param name="throttle">Рычаг автопилота: при нуле выгорание не заметить.</param>
        /// <param name="staged">Переключил ступень с двигателями - тягу вести с нуля.</param>
        public string Check(Vessel vessel, List<ModuleEngines> engines, float throttle, out bool staged)
        {
            staged = false;
            float now = Time.realtimeSinceStartup;
            if (now - _stagedAt < PostDelay || !StageManager.CanSeparate)
            {
                return null;
            }

            double running, ignoredIsp;
            AutoStaging.Engines(vessel, null, out running, out ignoredIsp);
            if (running > 0.0 && AutoStaging.DropsSpent(vessel))
            {
                Stage(vessel, "ascDrop");
                return null;
            }
            if (running > 0.0 || throttle <= 0f)
            {
                _noThrustAt = -1f;
                if (running > 0.0 && AutoStaging.Thrust(engines) > 0.0)
                {
                    _stagings = 0;
                    Staging = null;
                    Igniting = false;
                }
                return null;
            }

            if (_noThrustAt < 0f)
            {
                _noThrustAt = now;
            }
            double preDelay = Igniting && _stagings == 0 ? 0.0 : PreDelay;
            if (now - _noThrustAt < preDelay)
            {
                return null;
            }
            string blocker = _stagings >= MaxStagings ? "execNoStage" : AutoStaging.Blocker(vessel);
            if (blocker == "execStageLocked")
            {
                Staging = "ascStageLocked";
                return null;
            }
            if (blocker != null)
            {
                return blocker;
            }
            Stage(vessel, Igniting ? "ascIgnite" : "ascStage");
            staged = true;
            return null;
        }

        private void Stage(Vessel vessel, string key)
        {
            Debug.Log(string.Format("[KerbNavigator] автоступень: {0} на высоте {1:0} м, переключаю на {2}",
                key, vessel.altitude, vessel.currentStage - 1));
            StageManager.ActivateNextStage();
            _stagings++;
            _stagedAt = Time.realtimeSinceStartup;
            _noThrustAt = -1f;
            Staging = key;
        }
    }
}
