using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что делает манёвр - для названия будильника «Напомнить» (<see cref="PauseReminder.Effect"/>).</summary>
    public enum ManeuverEffect
    {
        /// <summary>Орбита у того же тела: перицентр и апоцентр после узла.</summary>
        Orbit,

        /// <summary>Та же орбита, другая плоскость: наклонение после узла.</summary>
        Inclination,

        /// <summary>Траектория после узла встречает другое тело - перелёт к нему.</summary>
        Encounter,

        /// <summary>Уходит из сферы тела и никого не встречает.</summary>
        Escape,

        /// <summary>Перицентр под уровнем моря: сход с орбиты.</summary>
        Deorbit,
    }

    /// <summary>
    /// «Напомнить» (2026-11-10, просьба автора): пауза игры перед манёвром - только по кнопке. С 2026-11-06
    /// исполнитель ставил такую паузу сам у каждого узла «Выполнить манёвр» и этапа сближения, и автору это мешало:
    /// напоминание нужно не всегда. Прежняя «Напомнить» (2026-11-01) ставила напоминание без паузы за 5 минут и была только
    /// при манёвре дальше суток; теперь она одна, с паузой, без сигнала и у любого узла, к которому игрок ещё успеет.
    /// </summary>
    public static class PauseReminder
    {
        /// <summary>
        /// Пауза - за столько до начала манёвра, с. С 2026-11-11 пять минут, прежде минута (просьба автора): аппарату
        /// успеть развернуться к манёвру после паузы, даже если это большая неповоротливая станция.
        /// </summary>
        public const double Margin = 300.0;

        /// <summary>
        /// Манёвр начнётся раньше - кнопки нет, с: пауза пришла бы меньше чем через минуту после нажатия, когда игрок
        /// и так у экрана. Прежде, при паузе за минуту, это было 2·<see cref="Margin"/>; с паузой за 5 минут 10 минут
        /// отнимали бы кнопку у узлов, к которым пауза ещё успевает.
        /// </summary>
        public const double MinLead = Margin + 60.0;

        /// <summary>
        /// Наклонение после узла изменилось хотя бы на столько, °, а перицентр и апоцентр - не больше чем на
        /// <see cref="ShapeShare"/>, - это поворот плоскости, а не новая орбита.
        /// </summary>
        public const double TurnDegrees = 0.5;

        /// <summary>Перицентр и апоцентр «те же», если разница меньше этой доли или 1 км.</summary>
        public const double ShapeShare = 0.02;

        /// <summary>
        /// Есть ли кнопка у узла. Галочка «Выполнять все узлы подряд» или «Выполнить все этапы» у того, кто ведёт узел, -
        /// кнопки нет (просьба автора): тогда узлы идут один за другим без игрока.
        /// </summary>
        /// <param name="all">Включена галочка «все узлы» или «все этапы».</param>
        /// <param name="burning">Манёвр этого узла уже идёт.</param>
        /// <param name="lead">Через сколько начнётся манёвр, с; не число - не известно.</param>
        public static bool Offered(bool all, bool burning, double lead)
        {
            return Refusal(all, burning, lead) == null;
        }

        /// <summary>
        /// Почему кнопка бледная, ключ строки; <c>null</c> - напомнить можно (<see cref="Offered"/>). 2026-12-08, автор: кнопка
        /// с «Выполнять все узлы подряд» пропадала, и было непонятно, куда она делась; теперь она видна бледной, а причина -
        /// в строке под кнопками при наведении. Порядок - от того, что игрок может поменять сам: галочка, потом время.
        /// </summary>
        public static string Refusal(bool all, bool burning, double lead)
        {
            if (all)
            {
                return "remindAll";
            }
            if (burning)
            {
                return "remindBurning";
            }
            if (double.IsNaN(lead))
            {
                return "remindNoStart";
            }
            return lead > MinLead ? null : "remindSoon";
        }

        /// <summary>
        /// Сдвиг будильника игры от узла, с, когда начало манёвра знает исполнитель: будильник без учёта длительности
        /// манёвра встаёт на «время узла минус сдвиг», то есть на <see cref="Margin"/> раньше начала.
        /// </summary>
        /// <param name="nodeTime">Время узла, UT.</param>
        /// <param name="burnStart">Начало манёвра по исполнителю, UT.</param>
        public static double Offset(double nodeTime, double burnStart)
        {
            return nodeTime - burnStart + Margin;
        }

        /// <summary>
        /// Начало манёвра этапа сближения, узла которого ещё нет (2026-11-11): между этапами «Напомнить» ставит паузу по
        /// плану, а узел этапа автопилот ставит только по «Выполнить». Считается как у исполнителя без ступеней игры:
        /// половина Δv до узла по Циолковскому и отставание тяги (<see cref="Burn.SpoolLag"/>). Нет тяги - время узла:
        /// раньше не узнать, а после «Выполнить» пауза перейдёт на узел и пойдёт за исполнителем.
        /// </summary>
        /// <param name="nodeTime">Время узла этапа по плану, UT.</param>
        /// <param name="deltaV">Δv этапа, м/с.</param>
        /// <param name="mass">Масса аппарата, т.</param>
        /// <param name="thrust">Тяга работающих двигателей, кН.</param>
        /// <param name="isp">Удельный импульс, с.</param>
        public static double StageStart(double nodeTime, double deltaV, double mass, double thrust, double isp)
        {
            double full = Burn.Duration(deltaV, mass, thrust, isp);
            double half = Burn.Duration(0.5 * deltaV, mass, thrust, isp);
            if (double.IsNaN(full) || double.IsNaN(half))
            {
                return nodeTime;
            }
            return nodeTime - half - Burn.SpoolLag(full);
        }

        /// <summary>
        /// Что делает манёвр (2026-11-11, просьба автора: будильник называть «аппарат -> что делает манёвр», коротко, а не
        /// «Манёвр», как у игры). По траектории после узла: встретила другое тело - перелёт к нему; ушла из сферы - отлёт;
        /// перицентр под уровнем моря - сход; та же форма, другое наклонение - поворот плоскости; иначе - новая орбита.
        /// </summary>
        /// <param name="encounter">После узла траектория встречает другое тело.</param>
        /// <param name="escape">После узла уходит из сферы тела.</param>
        /// <param name="peBefore">Перицентр до узла над уровнем моря, м.</param>
        /// <param name="apBefore">Апоцентр до узла, м.</param>
        /// <param name="incBefore">Наклонение до узла, °.</param>
        /// <param name="peAfter">Перицентр после узла, м.</param>
        /// <param name="apAfter">Апоцентр после узла, м.</param>
        /// <param name="incAfter">Наклонение после узла, °.</param>
        public static ManeuverEffect Effect(bool encounter, bool escape, double peBefore, double apBefore, double incBefore,
            double peAfter, double apAfter, double incAfter)
        {
            if (encounter)
            {
                return ManeuverEffect.Encounter;
            }
            if (escape)
            {
                return ManeuverEffect.Escape;
            }
            if (peAfter < 0.0)
            {
                return ManeuverEffect.Deorbit;
            }
            bool sameShape = Same(peBefore, peAfter) && Same(apBefore, apAfter);
            return sameShape && Math.Abs(incAfter - incBefore) >= TurnDegrees ? ManeuverEffect.Inclination : ManeuverEffect.Orbit;
        }

        private static bool Same(double before, double after)
        {
            return Math.Abs(after - before) <= Math.Max(1000.0, ShapeShare * Math.Abs(before));
        }
    }
}
