using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Стоит ли аппарат на земле на самом деле, а не по флагу <c>Vessel.Landed</c> (2026-11-04). Без ног (нет
    /// <c>ModuleWheelBase</c>) флаг держится только на событиях столкновений деталей, и у «Рудовоз-v2-Дюна» он врёт в обе
    /// стороны:
    /// <list type="bullet">
    /// <item>На земле на миг снят, а игра в этот момент упаковала аппарат на ускорение: режим орбиты (<c>Vessel.GoOnRails</c>),
    /// и он падает сквозь рельеф без столкновений, пока высота не станет ниже рельефа (<c>Vessel.CheckKill</c>). 18:17 и 18:36;
    /// корень на 15,05 м, тяготение 1,099 м/с², ×5 - 1,05 с, в журнале 1,04 с после «Packing». Две упаковки из 15 за день, и
    /// вручную тоже: строки автопилота в 18:17 нет. Отсюда <see cref="KeepOnGround"/>.</item>
    /// <item>В полёте остался: на орбите 24 км игра говорит «движение по поверхности» (<c>FlightGlobals.ClearToSave</c>), не
    /// ускоряет (<c>TimeWarp.getMaxOnRailsRateIdx</c>), камера трясётся <c>GroundRoll</c> вверх-вниз (<c>FlightCameraFX</c>), а
    /// автопилот взлёта считает, что он ещё на земле, и не рулит. Отсюда <see cref="Stuck"/>.</item>
    /// </list>
    /// </summary>
    public sealed class GroundWatch
    {
        /// <summary>Был на земле не дольше этого назад, с: снятый флаг - ещё не взлёт. С запасом на подскок при 1 м/с².</summary>
        public const double Memory = 3.0;

        /// <summary>Быстрее этого, м/с, - улетает или падает, держать на месте нельзя.</summary>
        public const double CalmSpeed = 2.0;

        /// <summary>Запас к двум размахам, м.</summary>
        public const double Margin = 10.0;

        /// <summary>Флаг держится на такой высоте столько секунд - не задержка события, а залипание.</summary>
        public const double StuckHold = 1.0;

        private double _sinceLanded = double.PositiveInfinity;
        private double _stuckFor;

        /// <summary>
        /// Просвет: высота опорной детали над землёй, м. Лучом до коллайдера, как считает сама игра (под ним и крыша, и
        /// площадка); луч ничего не нашёл (<c>heightFromTerrain</c> −1, высоко коллайдеров нет) - по высоте рельефа.
        /// </summary>
        public static double Clearance(double heightFromTerrain, double altitude, double surface)
        {
            return heightFromTerrain >= 0.0 ? heightFromTerrain : altitude - surface;
        }

        /// <summary>
        /// Выше этого просвета, м, ни одна деталь земли не касается: <paramref name="reach"/> - самая дальняя от опорной
        /// деталь, вниз она достаёт на один размах, ещё один - склон до 45° под ней.
        /// </summary>
        public static double Limit(double reach)
        {
            return 2.0 * reach + Margin;
        }

        /// <summary>Шаг физики: флаг <c>LandedOrSplashed</c> и длина шага, с.</summary>
        public void Step(bool landed, double dt)
        {
            _sinceLanded = landed ? 0.0 : _sinceLanded + dt;
        }

        /// <summary>
        /// Игра упаковывает аппарат, а флаг снят: держать на месте, если только что стоял, медленный и у земли. Иначе
        /// он уйдёт на орбиту, которая сразу под рельефом.
        /// <paramref name="moved"/> - игра сама переносит аппарат (<c>FlightGlobals.overrideOrbit</c>: читы «Задать орбиту» и
        /// «Задать положение», сближение): флаг она сняла нарочно. 2026-12-22: его вернули роверу на старте Кербина, которому
        /// задали орбиту Игни, и он распаковался «на земле» у самой лавы и разрушился. Прошлое после переноса забывается.
        /// </summary>
        public bool KeepOnGround(bool landed, double speed, double clearance, double reach, bool moved = false)
        {
            if (moved)
            {
                Forget();
                return false;
            }
            return !landed && _sinceLanded <= Memory && speed <= CalmSpeed && clearance <= Limit(reach);
        }

        /// <summary>
        /// Раз в <paramref name="elapsed"/> с: флаг <c>Landed</c> стоит <see cref="StuckHold"/> с там, где земли быть не может.
        /// <c>true</c> - снимать контакт, счёт сначала. Медленный - не снимать: высоко и не падает, значит, стоит на чём-то, чего
        /// луч к рельефу не видит, например на чужом аппарате (флаг игра берёт и от него, <c>Part.LandedCollisionChecks</c>).
        /// </summary>
        public bool Stuck(bool landed, double speed, double clearance, double reach, double elapsed)
        {
            if (!landed || speed <= CalmSpeed || clearance <= Limit(reach))
            {
                _stuckFor = 0.0;
                return false;
            }
            _stuckFor += elapsed;
            if (_stuckFor < StuckHold)
            {
                return false;
            }
            _stuckFor = 0.0;
            return true;
        }

        /// <summary>Другой аппарат: прошлое этого ему не передаётся.</summary>
        public void Forget()
        {
            _sinceLanded = double.PositiveInfinity;
            _stuckFor = 0.0;
        }
    }
}
