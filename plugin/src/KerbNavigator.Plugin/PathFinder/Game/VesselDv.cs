using System.Collections.Generic;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Запас Δv текущего корабля - из стокового калькулятора игры.
    /// <para>
    /// Одного числа для сравнения с маршрутом не хватает. Вакуумный итог
    /// завышает: нижние ступени работают в плотном воздухе и выдают меньше
    /// номинала, а именно они закрывают взлёт. Итог у поверхности занижает:
    /// верхние ступени действительно работают в вакууме. Правильный ответ
    /// лежит между ними, и собирается он по ступеням - см. <see cref="Mixed"/>.
    /// </para>
    /// </summary>
    public static class VesselDv
    {
        /// <summary>Вакуумный запас - весь корабль так, будто воздуха нет.</summary>
        public static double Vacuum()
        {
            VesselDeltaV dv = Source();
            return Ready(dv) ? Clean(dv.TotalDeltaVVac) : 0.0;
        }

        /// <summary>
        /// Запас у поверхности - при давлении в одну атмосферу.
        /// </summary>
        public static double Asl()
        {
            VesselDeltaV dv = Source();
            return Ready(dv) ? Clean(dv.TotalDeltaVASL) : 0.0;
        }

        /// <summary>
        /// Ровно то число, которое игра показывает прямо сейчас: в полёте -
        /// при забортном давлении, в ангаре - для выбранной там ситуации.
        /// <para>
        /// Идёт в строку «У ракеты», пока аппарат в космосе. Своё, поправленное на
        /// среду значение - оценка, пусть и обоснованная, а это факт из игры.
        /// Ставить оценку заголовком, а факт примечанием - значит заставлять
        /// игрока сверять два числа и гадать, которому верить.
        /// </para>
        /// </summary>
        public static double Actual()
        {
            VesselDeltaV dv = Source();
            return Ready(dv) ? Clean(dv.TotalDeltaVActual) : 0.0;
        }

        /// <summary>
        /// Запас, посчитанный по среде: ступени в порядке работы, снизу вверх,
        /// считаются по ASL, пока не закрыт атмосферный участок маршрута;
        /// дальше - по вакууму.
        /// <para>
        /// Это то самое, что окно уже велит делать вручную подписью «считать по
        /// ASL, тяговооружённость больше 1.2». Разбивка маршрута по среде была,
        /// разбивки ракеты не было, и «Итого» сравнивалось с вакуумом - то есть
        /// в оптимистичную сторону, ровно там, где ошибка стоит миссии.
        /// </para>
        /// <para>
        /// Ступень, на которой атмосферный участок кончается, делится линейно
        /// по доле израсходованного Δv. Точнее не выйдет: удельный импульс
        /// меняется с высотой непрерывно, а игра даёт только два конца.
        /// </para>
        /// </summary>
        /// <param name="atmosphericBudget">
        /// Сколько Δv маршрута тратится в атмосфере. Ноль - корабль уже на
        /// орбите или взлёт пройден, и тогда ответ совпадает с вакуумным.
        /// </param>
        public static double Mixed(double atmosphericBudget)
        {
            VesselDeltaV dv = Source();
            if (!Ready(dv))
            {
                return 0.0;
            }

            if (atmosphericBudget <= 0.0)
            {
                return Clean(dv.TotalDeltaVVac);
            }

            List<DeltaVStageInfo> stages = FiringOrder(dv);
            if (stages.Count == 0)
            {
                // Разбивки нет - честнее вернуть вакуум, чем выдумывать.
                return Clean(dv.TotalDeltaVVac);
            }

            double left = atmosphericBudget;
            double total = 0.0;
            int burning = BurningStage();

            foreach (DeltaVStageInfo stage in stages)
            {
                double vac = stage.deltaVinVac;

                // Для ступени, которая работает прямо сейчас, игра знает Δv
                // при ФАКТИЧЕСКОМ забортном давлении. Это не оценка, а факт, и
                // на середине подъёма он куда ближе к вакуумному, чем к уровню
                // моря. На столе совпадает с ASL, так что там ничего не
                // меняется. Не совпало по номеру - откат на ASL, и это просто
                // прежнее поведение.
                double asl = stage.stage == burning && stage.deltaVActual > 0.0
                    ? stage.deltaVActual
                    : stage.deltaVatASL;

                // Атмосферный участок уже закрыт - дальше всё в вакууме.
                if (left <= 0.0)
                {
                    total += vac;
                    continue;
                }

                // Ступень не тянет у поверхности вовсе: двигатель вакуумный,
                // на взлёт её не запишешь. Такая ракета со стола и не уйдёт,
                // но считать её надо без деления на ноль.
                if (asl <= 0.0)
                {
                    total += vac;
                    continue;
                }

                if (asl <= left)
                {
                    total += asl;
                    left -= asl;
                    continue;
                }

                // На этой ступени взлёт заканчивается: израсходованная доля
                // идёт по ASL, остаток ступени - по вакууму.
                double spent = left / asl;
                total += left + vac * (1.0 - spent);
                left = 0.0;
            }

            return Clean(total);
        }

        /// <summary>Игра досчитала запас; до того ноль значит «ещё не знаю», а не «пусто».</summary>
        public static bool IsReady()
        {
            return Ready(Source());
        }

        /// <summary>Аппарат вне поверхности и воздуха: тут <see cref="Actual"/> и есть настоящий запас.</summary>
        public static bool InSpace()
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            return vessel != null
                && (vessel.situation == Vessel.Situations.ORBITING
                    || vessel.situation == Vessel.Situations.ESCAPING
                    || vessel.situation == Vessel.Situations.SUB_ORBITAL);
        }

        /// <summary>Есть ли смысл показывать сравнение в текущей сцене.</summary>
        public static bool Available()
        {
            return HighLogic.LoadedSceneIsFlight || HighLogic.LoadedSceneIsEditor;
        }

        /// <summary>
        /// Ступень, которая поднимает ракету со стола, - первая работающая, у
        /// которой вообще есть тяга. Нужна, чтобы проверить тяговооружённость,
        /// а не только советовать её в подписи.
        /// <para>
        /// <c>null</c> - двигателей нет вовсе либо расчёт ещё не готов.
        /// </para>
        /// </summary>
        public static DeltaVStageInfo LaunchStage()
        {
            VesselDeltaV dv = Source();
            if (!Ready(dv))
            {
                return null;
            }

            foreach (DeltaVStageInfo stage in FiringOrder(dv))
            {
                if (stage.thrustVac > 0.0f)
                {
                    return stage;
                }
            }
            return null;
        }

        /// <summary>
        /// Номер работающей сейчас ступени, или <c>int.MinValue</c> вне полёта.
        /// Совпадений с этим значением не бывает - нумерация неотрицательная.
        /// </summary>
        /// <summary>Ступени в порядке работы - для текста ИИ (2026-12-10). Пусто - игра ещё не посчитала.</summary>
        public static List<DeltaVStageInfo> Stages()
        {
            VesselDeltaV dv = Source();
            return Ready(dv) ? FiringOrder(dv) : new List<DeltaVStageInfo>();
        }

        private static int BurningStage()
        {
            return HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null
                ? FlightGlobals.ActiveVessel.currentStage
                : int.MinValue;
        }

        /// <summary>
        /// Ступени в порядке срабатывания. Игра нумерует их сверху вниз:
        /// стартовая ступень имеет наибольший номер, последняя - ноль.
        /// </summary>
        private static List<DeltaVStageInfo> FiringOrder(VesselDeltaV dv)
        {
            var order = new List<DeltaVStageInfo>();
            List<DeltaVStageInfo> stages = dv.OperatingStageInfo;
            if (stages == null)
            {
                return order;
            }

            foreach (DeltaVStageInfo stage in stages)
            {
                if (stage != null)
                {
                    order.Add(stage);
                }
            }

            order.Sort((a, b) => b.stage.CompareTo(a.stage));
            return order;
        }

        private static VesselDeltaV Source()
        {
            // В полёте - активный корабль.
            if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null)
            {
                return FlightGlobals.ActiveVessel.VesselDeltaV;
            }

            // В ангаре - то, что собрано на столе.
            if (HighLogic.LoadedSceneIsEditor
                && EditorLogic.fetch != null
                && EditorLogic.fetch.ship != null)
            {
                return EditorLogic.fetch.ship.vesselDeltaV;
            }

            return null;
        }

        /// <summary>Стоковая симуляция считает асинхронно - до готовности нельзя.</summary>
        private static bool Ready(VesselDeltaV dv)
        {
            return dv != null && dv.IsReady;
        }

        private static double Clean(double value)
        {
            return double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : value;
        }
    }
}
