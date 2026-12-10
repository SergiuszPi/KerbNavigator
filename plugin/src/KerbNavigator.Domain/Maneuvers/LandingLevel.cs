using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Выравнивание на RCS после касания (2026-12-10, просьба автора: «в момент касания на несколько секунд включались RCS,
    /// если нужно выровнять»). Прежде посадка кончалась в самом касании: SAS запирал нынешнее положение, а наклон набирается
    /// как раз после него - аппарат встал одной опорой и доворачивается. Поэтому после касания <see cref="Watch"/> секунд
    /// смотрим на крен: дошёл до <see cref="Start"/> - выравниваем, нет - RCS не трогаем.
    /// </summary>
    public sealed class LandingLevel
    {
        /// <summary>Что делать на этом шаге.</summary>
        public enum Step
        {
            /// <summary>Смотреть: аппарат стоит ровно.</summary>
            Watch,

            /// <summary>Выравнивать: RCS включён, нос - к вертикали.</summary>
            Level,

            /// <summary>Всё: вернуть как было.</summary>
            End,
        }

        /// <summary>
        /// Столько секунд после касания крен ещё может начать выравнивание: аппарат садится на опоры и доворачивается за
        /// 1-3 с. Позже наклонять его некому, кроме игрока.
        /// </summary>
        public const double Watch = 5.0;

        /// <summary>
        /// Крен, с которого нужен RCS, °. Плавный спуск касается с наклоном около 1° (модель в проверках), а 5° - порог, с
        /// которого сам автопилот считает нос не легшим; до опрокидывания ещё далеко: высокий узкий аппарат падает с 10-15°.
        /// </summary>
        public const double Start = 5.0;

        /// <summary>Выровнен: крен меньше, °, и вращение медленнее <see cref="CalmRate"/>.</summary>
        public const double Done = 2.0;

        /// <summary>Вращение поперёк носа, при котором аппарат уже не качается, °/с.</summary>
        public const double CalmRate = 2.0;

        /// <summary>Включив RCS, держать не меньше, с: ровный на миг аппарат может качнуться обратно.</summary>
        public const double MinHold = 3.0;

        /// <summary>
        /// Не дольше, с. «Рудовоз» (1 600 т·м², маховики 120 кН·м - 4,3°/с²) поворачивает 10° за 3 с; не вышло за 8 с -
        /// моменту не хватает или аппарат лежит, и монотопливо дальше жечь незачем.
        /// </summary>
        public const double MaxHold = 8.0;

        private double _watched;

        /// <summary>Идёт выравнивание.</summary>
        public bool Leveling { get; private set; }

        /// <summary>Сколько секунд идёт выравнивание.</summary>
        public double Held { get; private set; }

        /// <summary>Наибольший крен с касания, ° - для журнала.</summary>
        public double Peak { get; private set; }

        /// <summary>
        /// Крен, °: меньший из угла носа от вертикали и от нормали грунта. Стоящий на склоне всеми опорами наклонён к
        /// вертикали, но не криво; садящийся на склон ещё стоит по вертикали, и это тоже не криво. Растут оба - валится.
        /// Грунт не виден - <paramref name="fromGround"/> <c>NaN</c>, только вертикаль.
        /// </summary>
        public static double Lean(double fromVertical, double fromGround)
        {
            return double.IsNaN(fromGround) ? fromVertical : Math.Min(fromVertical, fromGround);
        }

        /// <summary>Шаг физики: крен <paramref name="lean"/>, °, и вращение поперёк носа <paramref name="rate"/>, °/с.</summary>
        public Step Next(double dt, double lean, double rate)
        {
            Peak = Math.Max(Peak, lean);
            if (!Leveling)
            {
                _watched += dt;
                if (_watched > Watch)
                {
                    return Step.End;
                }
                if (lean < Start)
                {
                    return Step.Watch;
                }
                Leveling = true;
                return Step.Level;
            }
            Held += dt;
            if (Held >= MaxHold || (Held >= MinHold && lean < Done && rate < CalmRate))
            {
                return Step.End;
            }
            return Step.Level;
        }
    }
}
