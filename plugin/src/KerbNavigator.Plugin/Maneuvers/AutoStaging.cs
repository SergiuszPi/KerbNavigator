using System.Collections.Generic;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Автоступени - общие у исполнителя узла (<see cref="ManeuverExecutor"/>) и
    /// автопилота взлёта (<see cref="AscentPilot"/>): вынесены из исполнителя
    /// 2026-10-30, запреты те же. Взлёту понадобилось ещё одно
    /// правило - сбросить выгоревшие ускорители, пока центральный двигатель
    /// работает (<see cref="DropsSpent"/>).
    /// </summary>
    internal static class AutoStaging
    {
        /// <summary>
        /// Метка блокировки ввода, которую ставит окно плагина, пока над ним
        /// курсор или пока вводят число (<c>KerbNavigatorLauncher.LockId</c>): она
        /// запрещает и ступени, но ждать её не нужно - это не решение игрока.
        /// </summary>
        public const string WindowLockId = "KerbNavigatorWindow";

        /// <summary>
        /// Работающих двигателей нет - можно ли включить их ступенью: ключ
        /// строки; <c>null</c> - можно. Запреты - те же, что у автоступени
        /// (<see cref="Blocker"/>), и ещё один: двигатель уже включённой ступени
        /// выключен вручную - ступень пролистала бы его, а то и сбросила. Чужая
        /// блокировка ступеней не мешает: можно подождать, пока её снимут.
        /// </summary>
        public static string IgniteBlocker(Vessel vessel)
        {
            foreach (ModuleEngines engine in vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                // Выключенный режим двухрежимного двигателя - не в счёт.
                if (engine.isEnabled && !engine.EngineIgnited && !engine.independentThrottle
                    && engine.part != null && engine.part.inverseStage >= vessel.currentStage)
                {
                    return "execEnginesOff";
                }
            }
            string blocker = Blocker(vessel);
            if (blocker == null || blocker == "execStageLocked")
            {
                return null;
            }
            return blocker == "execNoStage" ? "execNoEngine" : "execNoIgnite";
        }

        /// <summary>
        /// Почему не переключить ступень сейчас - ключ строки; <c>null</c> -
        /// можно. Запреты:
        /// <list type="bullet">
        /// <item>чужая блокировка ступеней (окно плагина под курсором не в счёт) - ждать;</item>
        /// <item>ступеней ниже нет или в них нет ни одного невключённого
        /// двигателя - включать нечего;</item>
        /// <item>расцепитель следующей ступени отцепит работающий двигатель или
        /// такой, что включится позже, - по поддереву детали-расцепителя
        /// (отцепляется то, что ниже неё в дереве);</item>
        /// <item>следующая ступень раскроет парашют, который останется на аппарате.</item>
        /// </list>
        /// Выгоревшие двигатели и пустые баки сбрасывать можно - ради этого и
        /// переключаем.
        /// </summary>
        public static string Blocker(Vessel vessel)
        {
            if (LockedByOthers())
            {
                return "execStageLocked";
            }

            int next = vessel.currentStage - 1;
            bool spare = false;
            foreach (ModuleEngines engine in vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                if (!engine.EngineIgnited && engine.part != null && engine.part.inverseStage <= next)
                {
                    spare = true;
                    break;
                }
            }
            if (next < 0 || !spare)
            {
                return "execNoStage";
            }

            HashSet<Part> dropped = Dropped(vessel, next);
            if (DropsNeeded(dropped, next))
            {
                return "execStageEngines";
            }
            return OpensChute(vessel, next, dropped) ? "execStageChute" : null;
        }

        /// <summary>
        /// Следующая ступень сбросит выгоревшие ускорители - и только их: среди
        /// отцепляемого есть заглохший двигатель, нет ни работающего, ни
        /// невключённого из более поздней ступени, парашют не раскроется, чужой
        /// блокировки нет. Так твердотопливные ускорители сбрасываются, пока
        /// центральный двигатель ещё работает.
        /// </summary>
        public static bool DropsSpent(Vessel vessel)
        {
            int next = vessel.currentStage - 1;
            if (next < 0 || LockedByOthers())
            {
                return false;
            }

            HashSet<Part> dropped = Dropped(vessel, next);
            bool spent = false;
            foreach (Part part in dropped)
            {
                foreach (ModuleEngines engine in part.FindModulesImplementing<ModuleEngines>())
                {
                    // 2026-12-15: раньше требовалось ещё и EngineIgnited, и твердотопливные ускорители
                    // не сбрасывались до следующей ступени: у них нет перезапуска (allowRestart ложно),
                    // и при выгорании Flameout вызывает Shutdown(), который гасит EngineIgnited.
                    // Выгоревший ускоритель - это flameout при выключенном двигателе.
                    if (engine.flameout)
                    {
                        spent = true;
                    }
                }
            }
            return spent && !DropsNeeded(dropped, next) && !OpensChute(vessel, next, dropped);
        }

        /// <summary>Пусковые опоры, которые отпустит следующая ступень.</summary>
        public static bool ReleasesClamps(Vessel vessel)
        {
            int next = vessel.currentStage - 1;
            foreach (LaunchClamp clamp in vessel.FindPartModulesImplementing<LaunchClamp>())
            {
                if (clamp.part != null && clamp.part.inverseStage == next)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Ступени заблокированы кем-то, кроме окна плагина: игроком (Mod+L) или другим модом.</summary>
        private static bool LockedByOthers()
        {
            foreach (KeyValuePair<string, ulong> entry in InputLockManager.lockStack)
            {
                if (entry.Key != WindowLockId && (entry.Value & (ulong)ControlTypes.STAGING) != 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Что отцепят расцепители ступени <paramref name="next"/>: их детали и всё ниже них в дереве.</summary>
        private static HashSet<Part> Dropped(Vessel vessel, int next)
        {
            var dropped = new HashSet<Part>();
            foreach (Part part in vessel.parts)
            {
                if (part.inverseStage != next)
                {
                    continue;
                }
                foreach (ModuleDecouplerBase decoupler in part.FindModulesImplementing<ModuleDecouplerBase>())
                {
                    if (!decoupler.isDecoupled)
                    {
                        Collect(part, dropped);
                        break;
                    }
                }
            }
            return dropped;
        }

        /// <summary>
        /// Среди отцепляемого есть работающий двигатель или такой, что включится
        /// позже. Невключённый двигатель самой этой ступени (разделительные
        /// моторчики) не жалко: он отработает сейчас.
        /// </summary>
        private static bool DropsNeeded(HashSet<Part> dropped, int next)
        {
            foreach (Part part in dropped)
            {
                foreach (ModuleEngines engine in part.FindModulesImplementing<ModuleEngines>())
                {
                    bool running = engine.EngineIgnited && !engine.flameout;
                    bool later = !engine.EngineIgnited && !engine.flameout && part.inverseStage < next;
                    if (running || later)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Ступень раскроет парашют, который останется на аппарате.</summary>
        private static bool OpensChute(Vessel vessel, int next, HashSet<Part> dropped)
        {
            foreach (Part part in vessel.parts)
            {
                if (part.inverseStage != next || dropped.Contains(part))
                {
                    continue;
                }
                foreach (ModuleParachute chute in part.FindModulesImplementing<ModuleParachute>())
                {
                    if (chute.deploymentState == ModuleParachute.deploymentStates.STOWED)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Деталь и всё, что ниже неё в дереве аппарата.</summary>
        private static void Collect(Part part, HashSet<Part> into)
        {
            if (part == null || !into.Add(part))
            {
                return;
            }
            foreach (Part child in part.children)
            {
                Collect(child, into);
            }
        }

        /// <summary>
        /// Работающие двигатели под общим рычагом: тяга с ограничителем, кН, и
        /// общий удельный импульс в пустоте ΣF / Σ(F/Isp), с.
        /// </summary>
        public static void Engines(Vessel vessel, List<ModuleEngines> into, out double thrust, out double isp)
        {
            thrust = 0.0;
            double flow = 0.0;
            if (into != null)
            {
                into.Clear();
            }
            foreach (ModuleEngines engine in vessel.FindPartModulesImplementing<ModuleEngines>())
            {
                if (!engine.isOperational || engine.independentThrottle)
                {
                    continue;
                }
                double force = engine.maxThrust * engine.thrustPercentage / 100.0;
                double engineIsp = engine.atmosphereCurve != null ? engine.atmosphereCurve.Evaluate(0f) : 0f;
                if (force <= 0.0 || engineIsp <= 0.0)
                {
                    continue;
                }
                thrust += force;
                flow += force / engineIsp;
                if (into != null)
                {
                    into.Add(engine);
                }
            }
            isp = flow > 0.0 ? thrust / flow : 0.0;
        }

        /// <summary>Полная тяга работающих из списка, кН, с ограничителем.</summary>
        public static double MaxThrust(List<ModuleEngines> engines)
        {
            double thrust = 0.0;
            foreach (ModuleEngines engine in engines)
            {
                if (engine != null && engine.isOperational)
                {
                    thrust += engine.maxThrust * engine.thrustPercentage / 100.0;
                }
            }
            return thrust;
        }

        /// <summary>Тяга, которую двигатели из списка дают сейчас, кН.</summary>
        public static double Thrust(List<ModuleEngines> engines)
        {
            double thrust = 0.0;
            foreach (ModuleEngines engine in engines)
            {
                if (engine != null)
                {
                    thrust += engine.finalThrust;
                }
            }
            return thrust;
        }
    }
}
