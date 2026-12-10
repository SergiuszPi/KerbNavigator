using System;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Выравнивание на RCS после касания (2026-12-10). Прежде посадка кончалась в самом касании и RCS не включала.
    /// Раздел «манёвры и автопилоты», шаг физики 0,02 с.
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private static void CheckLandingLevel()
        {
            Near("крен на склоне, стоит всеми опорами: от грунта, °", LandingLevel.Lean(12.0, 0.5), 0.5, 1e-9);
            Near("садится на склон, ещё по вертикали, °", LandingLevel.Lean(0.5, 12.0), 0.5, 1e-9);
            Near("валится: меньший из двух, °", LandingLevel.Lean(25.0, 13.0), 13.0, 1e-9);
            Near("грунт не виден - от вертикали, °", LandingLevel.Lean(7.0, double.NaN), 7.0, 1e-9);

            const double dt = 0.02;
            LandingLevel level = new LandingLevel();
            double time = 0.0;
            bool leveled = false;
            while (level.Next(dt, 1.0, 0.5) == LandingLevel.Step.Watch)
            {
                time += dt;
            }
            leveled = level.Leveling;
            True("ровный аппарат RCS не получает", !leveled);
            Near("и отпущен через 5 с", time, LandingLevel.Watch, 0.05);

            level = new LandingLevel();
            True("ниже порога - ждать", level.Next(dt, 4.9, 0.0) == LandingLevel.Step.Watch);
            True("с 5° - выравнивать", level.Next(dt, 5.0, 3.0) == LandingLevel.Step.Level);

            // Выровнялся за секунду - RCS всё равно держит MinHold.
            time = 0.0;
            while (level.Next(dt, time < 1.0 ? 8.0 : 1.0, 0.5) == LandingLevel.Step.Level)
            {
                time += dt;
            }
            Near("выровнялся быстро - RCS 3 с", time, LandingLevel.MinHold, 0.05);

            // Ровный, но ещё качается - не отпускать, пока не успокоится.
            level = new LandingLevel();
            level.Next(dt, 8.0, 0.0);
            time = 0.0;
            while (level.Next(dt, 1.0, time < 4.0 ? 5.0 : 0.5) == LandingLevel.Step.Level)
            {
                time += dt;
            }
            Near("качается - до успокоения, с", time, 4.0, 0.05);

            level = new LandingLevel();
            level.Next(dt, 40.0, 0.0);
            time = 0.0;
            while (level.Next(dt, 40.0, 0.0) == LandingLevel.Step.Level)
            {
                time += dt;
            }
            Near("не выравнивается - не дольше 8 с", time, LandingLevel.MaxHold, 0.05);
            Near("наибольший крен - в журнал, °", level.Peak, 40.0, 1e-9);

            // Крен пришёл после окна наблюдения - это уже не касание.
            level = new LandingLevel();
            for (time = 0.0; time < LandingLevel.Watch + 0.1; time += dt)
            {
                level.Next(dt, 1.0, 0.0);
            }
            True("после 5 с крен не включает RCS", level.Next(dt, 20.0, 5.0) == LandingLevel.Step.End && !level.Leveling);
        }
    }
}
