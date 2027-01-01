using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Узел, который надо поставить: момент и импульс - в осях орбиты и в осях узла игры.</summary>
    public struct NodePlan
    {
        /// <summary>Секунды игрового времени.</summary>
        public double Time;

        /// <summary>Импульс в осях орбиты, м/с.</summary>
        public Vec3 DeltaV;

        /// <summary>Тот же импульс в осях узла: наружу, нормаль, по ходу (<see cref="Ejection.ToNode"/>).</summary>
        public Vec3 NodeDeltaV;

        public NodePlan(double time, Vec3 position, Vec3 velocity, Vec3 deltaV)
        {
            Time = time;
            DeltaV = deltaV;
            NodeDeltaV = Ejection.ToNode(position, velocity, deltaV);
        }
    }

    /// <summary>Почему манёвр не посчитать.</summary>
    public enum PlanTrouble
    {
        None,

        /// <summary>Аппарат падает отвесно: у орбиты нет плоскости.</summary>
        Radial,

        /// <summary>Апоцентр ниже точки разгона - так не бывает.</summary>
        BelowBurn,

        /// <summary>Перицентр выше точки разгона - так не бывает.</summary>
        AboveBurn,

        /// <summary>Вверх аппарат летит быстрее второй космической: замкнутой орбиты отсюда не сделать.</summary>
        Escape,

        /// <summary>Перицентр незамкнутой орбиты уже пройден.</summary>
        NoPeriapsis,

        /// <summary>Нужен апоцентр, а орбита не замкнута.</summary>
        NeedClosed,

        /// <summary>Орбита в плоскости экватора: узлов нет.</summary>
        Equatorial,

        /// <summary>Узел на незамкнутой орбите уже пройден.</summary>
        NoNode,

        /// <summary>Орбита цели не замкнута.</summary>
        TargetOpen,

        /// <summary>Путь уходит под поверхность или в атмосферу: аппарат разобьётся.</summary>
        BelowSurface,

        /// <summary>Цель почти на той же орбите: фаза не сойдётся в разумный срок.</summary>
        NoPhase,

        /// <summary>Заданы обе высоты, и перицентр выше апоцентра.</summary>
        Crossed,
    }

    /// <summary>Как встали новые высоты орбиты (2026-11-03) - <see cref="OrbitBurn.Heights"/>.</summary>
    public enum HeightsWay
    {
        /// <summary>Один узел в перицентре: сдвигается только апоцентр.</summary>
        AtPeriapsis,

        /// <summary>Один узел в апоцентре: сдвигается только перицентр.</summary>
        AtApoapsis,

        /// <summary>Два узла: в перицентре - апоцентр, затем в нём - перицентр.</summary>
        PeriapsisFirst,

        /// <summary>Два узла: в апоцентре - перицентр, затем в нём - апоцентр.</summary>
        ApoapsisFirst,

        /// <summary>Один узел сразу: апсиду, где дешевле всего, только что прошли, а сразу выходит почти так же.</summary>
        Soon,

        /// <summary>Один узел в выбранный момент.</summary>
        Direct,

        /// <summary>Два узла с выбранного момента: через эту точку такая орбита не проходит.</summary>
        Twice,
    }

    /// <summary>Узлы новых высот орбиты - <see cref="OrbitBurn.Heights"/>.</summary>
    public sealed class HeightsPlan
    {
        public PlanTrouble Trouble;
        public HeightsWay Way;
        public NodePlan First;
        public NodePlan Second;

        /// <summary>Узла два: <see cref="Second"/> тоже нужен.</summary>
        public bool Both;

        /// <summary>Что получится, от центра, м; апоцентр незамкнутой - бесконечность.</summary>
        public double Apoapsis;
        public double Periapsis;

        /// <summary>Задана одна высота, а вся орбита по ту сторону от неё: станет круговой на этой высоте.</summary>
        public bool Rounded;

        /// <summary>
        /// Узел лучшей точки дальше чем через полвитка: прежде аппарат пройдёт другую апсиду. Окно предупреждает об этом
        /// (2027-01-01, просьба автора): ждать почти виток или жечь сразу - выбирает пилот.
        /// </summary>
        public bool NextOrbit;

        /// <summary>При <see cref="NextOrbit"/> - сколько стоит прожиг сразу, м/с; <c>NaN</c> - сразу одним узлом нельзя.</summary>
        public double NowCost = double.NaN;

        /// <summary>
        /// Заданная высота лишь чуть за апсидой и считается той же (2026-11-04): круговая встанет на высоте
        /// этой апсиды, а не поля. Окно обязано это сказать: что в полях, то и выйдет, здесь не так.
        /// </summary>
        public bool Kept;

        /// <summary>Сколько всего, м/с.</summary>
        public double Cost
        {
            get { return First.DeltaV.Length + (Both ? Second.DeltaV.Length : 0.0); }
        }

        /// <summary>Узлы и причина отказа - из посчитанного варианта.</summary>
        internal void Take(HeightsPlan other)
        {
            Trouble = other.Trouble;
            First = other.First;
            Second = other.Second;
            Both = other.Both;
        }
    }

    /// <summary>
    /// Импульсы операций «Построить манёвр» вкладки Kerb Maneuvers
    /// (2026-10-29): какую скорость дать в точке, чтобы получить нужный
    /// апоцентр, перицентр, круговую орбиту или наклонение. Импульс -
    /// разность новой и нынешней скорости, в тех же осях.
    /// <para>
    /// Апоцентр и перицентр меняются горизонтальным импульсом: радиальная
    /// скорость остаётся, ищется горизонтальная - делением отрезка, апсида от
    /// неё растёт монотонно. В
    /// противоположной апсиде горизонтальный импульс и есть «по ходу», и
    /// вторая апсида не меняется.
    /// </para>
    /// </summary>
    public static class OrbitBurn
    {
        private const int Steps = 200;

        /// <summary>Высота, м, ближе которой апсида уже на месте и узел ей не нужен.</summary>
        private const double SameHeight = 1.0;

        /// <summary>
        /// Заданная высота ближе этого к апсиде - уже не другая, м (<see cref="Close"/>). Поля в километрах:
        /// целое число под перицентром отличается от него меньше чем на километр.
        /// </summary>
        private const double CloseHeight = 1000.0;

        /// <summary>
        /// То же долей расстояния от центра, для маленьких тел: столько километр составляет у Муны, у её низкой
        /// орбиты около 200 км от центра. У тел крупнее решает километр, а на Минмусе граница уже 350 м.
        /// </summary>
        private const double CloseShare = 0.005;

        /// <summary>Доля цены: один порядок узлов дешевле другого меньше чем на столько - берётся тот, что раньше.</summary>
        private const double CheaperBy = 0.01;

        /// <summary>
        /// Насколько прожиг сразу может быть дороже прожига в только что пройденной апсиде, чтобы не ждать её виток:
        /// большее из доли цены и м/с.
        /// </summary>
        private const double LateBy = 0.1;
        private const double LateSpare = 5.0;

        /// <summary>
        /// Горизонтальный импульс в точке (<paramref name="r"/>, <paramref name="v"/>),
        /// после которого апоцентр - <paramref name="apoapsis"/> от центра. Апоцентр
        /// не ниже самой точки. Равен ей - орбита становится круговой: это та же
        /// апсида, только с наибольшей скоростью, при которой точка ещё апоцентр.
        /// </summary>
        public static PlanTrouble ToApoapsis(Vec3 r, Vec3 v, double mu, double apoapsis, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn, vr, vt;
            Vec3 rHat, tHat;
            if (!Split(r, v, out rn, out rHat, out vr, out tHat, out vt))
            {
                return PlanTrouble.Radial;
            }
            if (apoapsis < rn * (1.0 - 1e-9))
            {
                return PlanTrouble.BelowBurn;
            }
            double escape = 2.0 * mu / rn - vr * vr;
            if (escape <= 0.0)
            {
                return PlanTrouble.Escape;
            }

            // Наибольшая горизонтальная скорость, при которой апоцентр ещё не
            // выше заданного: у круговой цели - граница, где точка перестаёт быть
            // апоцентром. Пока точка - апоцентр, он равен ей лишь с точностью
            // до округления; без допуска деление останавливалось где попало на
            // этой полке, и вместо круговой выходил эллипс.
            double goal = apoapsis + 1e-9 * rn;
            double lo = 0.0;
            double hi = Math.Sqrt(escape);
            for (int i = 0; i < Steps && hi - lo > 1e-9; i++)
            {
                double mid = 0.5 * (lo + hi);
                if (ApoapsisAt(rn, vr, mid, mu) <= goal)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            deltaV = tHat * (lo - vt);
            return PlanTrouble.None;
        }

        /// <summary>
        /// Горизонтальный импульс, после которого перицентр - <paramref name="periapsis"/>
        /// от центра. Перицентр не выше самой точки; равен ей - орбита круговая.
        /// </summary>
        public static PlanTrouble ToPeriapsis(Vec3 r, Vec3 v, double mu, double periapsis, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn, vr, vt;
            Vec3 rHat, tHat;
            if (!Split(r, v, out rn, out rHat, out vr, out tHat, out vt))
            {
                return PlanTrouble.Radial;
            }
            if (periapsis > rn * (1.0 + 1e-9))
            {
                return PlanTrouble.AboveBurn;
            }
            periapsis = Math.Max(0.0, Math.Min(periapsis, rn));

            // Наименьшая горизонтальная скорость, при которой перицентр уже не
            // ниже заданного. С радиальной скоростью точка не апсида, и выше
            // какого-то перицентра не подняться - тогда верхняя граница не найдётся.
            double hi = 2.0 * Math.Max(vt, Math.Sqrt(2.0 * mu / rn));
            double goal = periapsis * (1.0 - 1e-12);
            for (int i = 0; i < 40 && PeriapsisAt(rn, vr, hi, mu) < goal; i++)
            {
                hi *= 2.0;
            }
            if (PeriapsisAt(rn, vr, hi, mu) < goal)
            {
                return PlanTrouble.AboveBurn;
            }

            double lo = 0.0;
            for (int i = 0; i < Steps && hi - lo > 1e-9; i++)
            {
                double mid = 0.5 * (lo + hi);
                if (PeriapsisAt(rn, vr, mid, mu) >= goal)
                {
                    hi = mid;
                }
                else
                {
                    lo = mid;
                }
            }
            deltaV = tHat * (hi - vt);
            return PlanTrouble.None;
        }

        /// <summary>
        /// Импульс на орбиту с такими апоцентром и перицентром от центра (2026-11-03). Через точку такая
        /// орбита проходит, только если точка между ними, зато выходит ровно она: скорость - из энергии и
        /// момента импульса, а не горизонтальным импульсом, после которого вторая апсида сдвигается сама.
        /// Радиальная скорость - того же знака, что и была: так импульс меньше.
        /// </summary>
        public static PlanTrouble ToShape(Vec3 r, Vec3 v, double mu, double apoapsis, double periapsis, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn, vr, vt;
            Vec3 rHat, tHat;
            if (!Split(r, v, out rn, out rHat, out vr, out tHat, out vt))
            {
                return PlanTrouble.Radial;
            }
            if (apoapsis < rn * (1.0 - 1e-9))
            {
                return PlanTrouble.BelowBurn;
            }
            if (periapsis > rn * (1.0 + 1e-9))
            {
                return PlanTrouble.AboveBurn;
            }

            // h² = 2μ·Ra·Rp/(Ra + Rp), vr² = 2μ·(r − Rp)·(Ra − r)/((Ra + Rp)·r²).
            double sum = apoapsis + periapsis;
            double horizontal = Math.Sqrt(2.0 * mu * apoapsis * periapsis / sum) / rn;
            double radial = Math.Sqrt(Math.Max(0.0, 2.0 * mu * (rn - periapsis) * (apoapsis - rn) / sum)) / rn;
            deltaV = rHat * (vr >= 0.0 ? radial : -radial) + tHat * horizontal - v;
            return PlanTrouble.None;
        }

        /// <summary>
        /// Апоцентр и перицентр от центра - какими они должны стать (2026-11-03, по просьбе автора: одна
        /// строка меню вместо двух, что в полях, то и выйдет). <c>NaN</c> - высоту не трогали, она остаётся.
        /// <paramref name="time"/> - момент узла, <c>NaN</c> - лучшая точка: одна высота - противоположная
        /// апсида, там вторая не сдвигается; обе - два узла из той апсиды, откуда дешевле.
        /// <para>
        /// Одна высота, а вся орбита по ту сторону от неё (2026-11-01, случай автора: Айк, 81 × 84 км,
        /// апоцентр 50 км) - вторая становится такой же, и орбита круговая. Так и дешевле всего: с перицентром
        /// ниже нужного дороже оба узла (на том же Айке круговая - 25 м/с, с перицентром 30 км - 35). Заданы
        /// обе, и перицентр выше апоцентра - <see cref="PlanTrouble.Crossed"/>.
        /// </para>
        /// <para>
        /// Та же одна высота лишь чуть за апсидой - считается той же, что и апсида (<see cref="Close"/>): один
        /// узел в этой апсиде и круговая на её высоте, а не на высоте поля, <see cref="HeightsPlan.Kept"/>.
        /// С выбранным моментом так же: апсида и так нужная, и узел переносится в неё. Кому нужно ровно по полю,
        /// задаёт обе высоты.
        /// </para>
        /// </summary>
        /// <param name="air">Верх атмосферы, а без неё поверхность, от центра, м: см. <see cref="Close"/>.</param>
        public static HeightsPlan Heights(OrbitShape orbit, double time, double earliest, double apoapsis, double periapsis,
            double air = 0.0)
        {
            var plan = new HeightsPlan
            {
                Apoapsis = double.IsNaN(apoapsis) ? orbit.Apoapsis : apoapsis,
                Periapsis = double.IsNaN(periapsis) ? orbit.Periapsis : periapsis,
            };
            if (plan.Periapsis > plan.Apoapsis)
            {
                if (!double.IsNaN(apoapsis) && !double.IsNaN(periapsis))
                {
                    plan.Trouble = PlanTrouble.Crossed;
                    return plan;
                }
                bool ap = !double.IsNaN(apoapsis);
                double wanted = ap ? apoapsis : periapsis;
                double near = ap ? orbit.Periapsis : orbit.Apoapsis;
                plan.Kept = Close(wanted, near, ap ? orbit.Apoapsis : orbit.Periapsis, air);
                plan.Apoapsis = plan.Periapsis = plan.Kept ? near : wanted;
                plan.Rounded = true;
            }

            if (double.IsNaN(time))
            {
                FromApsides(orbit, earliest, plan);
                Late(orbit, earliest, plan);
            }
            else
            {
                FromMoment(orbit, time, earliest, plan);
            }
            return plan;
        }

        /// <summary>
        /// Новые высоты из апсид. Прежняя вторая высота - один узел там, где она не сдвинется. Новые обе -
        /// начинать можно с той апсиды, откуда орбита не перевернётся: из перицентра, если новый апоцентр не
        /// ниже него, из апоцентра, если новый перицентр не выше него; хотя бы одна годится всегда. Годятся
        /// обе - считаются обе, разница меньше <see cref="CheaperBy"/> - раньше: ждать виток ради долей м/с
        /// незачем. У незамкнутой есть только перицентр, и переворот - единственный способ уйти ниже него.
        /// </summary>
        private static void FromApsides(OrbitShape orbit, double earliest, HeightsPlan plan)
        {
            if (double.IsInfinity(plan.Apoapsis))
            {
                plan.Trouble = PlanTrouble.NeedClosed;
                return;
            }
            double atPe = orbit.NextPeriapsis(earliest);
            double atAp = orbit.NextApoapsis(earliest);
            if (double.IsNaN(atPe) && double.IsNaN(atAp))
            {
                plan.Trouble = PlanTrouble.NoPeriapsis;
                return;
            }

            bool samePe = Same(plan.Periapsis, orbit.Periapsis);
            bool sameAp = Same(plan.Apoapsis, orbit.Apoapsis);
            bool fromPe = !double.IsNaN(atPe) && (samePe || !sameAp)
                && (plan.Apoapsis >= orbit.Periapsis || double.IsNaN(atAp));
            bool fromAp = !double.IsNaN(atAp) && !samePe && plan.Periapsis <= orbit.Apoapsis;

            HeightsPlan pe = fromPe ? FromApsis(orbit, atPe, plan.Apoapsis, plan.Periapsis) : null;
            HeightsPlan ap = fromAp ? FromApsis(orbit, atAp, plan.Periapsis, plan.Apoapsis) : null;
            bool peFirst = pe != null;
            if (pe != null && ap != null && pe.Trouble == PlanTrouble.None && ap.Trouble == PlanTrouble.None)
            {
                double costPe = pe.Cost;
                double costAp = ap.Cost;
                peFirst = Math.Abs(costPe - costAp) <= CheaperBy * Math.Min(costPe, costAp)
                    ? atPe <= atAp
                    : costPe < costAp;
            }

            HeightsPlan pick = peFirst ? pe : ap;
            plan.Take(pick);
            plan.Way = peFirst
                ? pick.Both ? HeightsWay.PeriapsisFirst : HeightsWay.AtPeriapsis
                : pick.Both ? HeightsWay.ApoapsisFirst : HeightsWay.AtApoapsis;

            // 2027-01-01, случай автора: после возврата с Муны апоцентр 11 368 км прошли 5 минут назад и опустили перицентр -
            // узел встал на следующий апоцентр, через 14,7 часа и через тот самый перицентр. Прожечь сразу стоило те же 7,8 м/с.
            double best = samePe ? atPe : atAp;
            double moved = samePe ? atAp : atPe;
            if (samePe != sameAp && plan.Trouble == PlanTrouble.None && !plan.Both && moved < best)
            {
                Vec3 r, v, dv;
                orbit.StateAt(earliest, out r, out v);
                if (ToShape(r, v, orbit.Mu, plan.Apoapsis, plan.Periapsis, out dv) == PlanTrouble.None
                    && dv.Length <= pick.Cost + Math.Max(LateBy * pick.Cost, LateSpare))
                {
                    plan.First = new NodePlan(earliest, r, v, dv);
                    plan.Way = HeightsWay.Soon;
                }
            }
        }

        /// <summary>Узел дальше чем через полвитка: прежде аппарат пройдёт другую апсиду или узел.</summary>
        public static bool NextOrbit(OrbitShape orbit, double time, double earliest)
        {
            // У незамкнутой витка нет: период у неё не число, и сравнение ложно.
            return time - earliest > 0.5 * orbit.Period;
        }

        /// <summary><see cref="HeightsPlan.NextOrbit"/> и цена прожига сразу.</summary>
        private static void Late(OrbitShape orbit, double earliest, HeightsPlan plan)
        {
            plan.NextOrbit = plan.Trouble == PlanTrouble.None && NextOrbit(orbit, plan.First.Time, earliest);
            if (!plan.NextOrbit)
            {
                return;
            }
            Vec3 r, v, dv;
            orbit.StateAt(earliest, out r, out v);
            if (ToShape(r, v, orbit.Mu, plan.Apoapsis, plan.Periapsis, out dv) == PlanTrouble.None)
            {
                plan.NowCost = dv.Length;
            }
        }

        /// <summary>
        /// Новые высоты с выбранного момента. Точка разгона между ними - один узел, ровно на такую орбиту.
        /// Выше нового апоцентра одним импульсом нельзя - точка разгона остаётся на орбите, - и узлы ставятся,
        /// как поставил бы их пилот: перицентр и так нужный - узел переносится в ближайший перицентр, там
        /// сдвигается только апоцентр; иначе два: в выбранный момент - перицентр, в нём - апоцентр. Ниже нового
        /// перицентра - зеркально, через апоцентр. Незамкнутая без заданного апоцентра - как прежде,
        /// горизонтальный импульс на перицентр: какой выйдет остальная орбита, решает он.
        /// </summary>
        private static void FromMoment(OrbitShape orbit, double time, double earliest, HeightsPlan plan)
        {
            Vec3 r, v, dv;
            orbit.StateAt(time, out r, out v);
            plan.Way = HeightsWay.Direct;
            if (double.IsInfinity(plan.Apoapsis))
            {
                plan.Trouble = ToPeriapsis(r, v, orbit.Mu, plan.Periapsis, out dv);
                plan.First = new NodePlan(time, r, v, dv);
                return;
            }

            bool above = r.Length > plan.Apoapsis * (1.0 + 1e-9);
            bool below = r.Length < plan.Periapsis * (1.0 - 1e-9);
            if (!above && !below)
            {
                plan.Trouble = ToShape(r, v, orbit.Mu, plan.Apoapsis, plan.Periapsis, out dv);
                plan.First = new NodePlan(time, r, v, dv);
                return;
            }

            PlanTrouble refused = above ? PlanTrouble.BelowBurn : PlanTrouble.AboveBurn;
            if (above ? Same(plan.Periapsis, orbit.Periapsis) : Same(plan.Apoapsis, orbit.Apoapsis))
            {
                double at = above ? orbit.NextPeriapsis(earliest) : orbit.NextApoapsis(earliest);
                if (double.IsNaN(at))
                {
                    plan.Trouble = refused;
                    return;
                }
                plan.Take(above
                    ? FromApsis(orbit, at, plan.Apoapsis, plan.Periapsis)
                    : FromApsis(orbit, at, plan.Periapsis, plan.Apoapsis));
                plan.Way = above ? HeightsWay.AtPeriapsis : HeightsWay.AtApoapsis;
                return;
            }

            plan.Way = HeightsWay.Twice;
            plan.Trouble = above
                ? ToPeriapsis(r, v, orbit.Mu, plan.Periapsis, out dv)
                : ToApoapsis(r, v, orbit.Mu, plan.Apoapsis, out dv);
            if (plan.Trouble != PlanTrouble.None)
            {
                return;
            }
            plan.First = new NodePlan(time, r, v, dv);
            OrbitShape after = OrbitShape.Of(r, v + dv, orbit.Mu, time);
            double next = above ? after.NextPeriapsis(time + 1.0) : after.NextApoapsis(time + 1.0);
            if (double.IsNaN(next))
            {
                plan.Trouble = refused;
                return;
            }
            Vec3 r2, v2;
            after.StateAt(next, out r2, out v2);
            plan.Trouble = ToSecondApsis(r2, v2, orbit.Mu, above ? plan.Apoapsis : plan.Periapsis, out dv);
            plan.Second = new NodePlan(next, r2, v2, dv);
            plan.Both = true;
        }

        /// <summary>
        /// Узлы из апсиды в момент <paramref name="time"/>: первый ставит противоположную на высоту
        /// <paramref name="far"/>, второй оттуда ставит эту на <paramref name="near"/>. Эта уже на нужной
        /// высоте - второй не нужен. Вдали от неё второй - через полвитка: после первого апсид две,
        /// и аппарат снова в апсиде.
        /// </summary>
        private static HeightsPlan FromApsis(OrbitShape orbit, double time, double far, double near)
        {
            var plan = new HeightsPlan();
            Vec3 r, v, dv;
            orbit.StateAt(time, out r, out v);
            plan.Trouble = ToSecondApsis(r, v, orbit.Mu, far, out dv);
            plan.First = new NodePlan(time, r, v, dv);
            plan.Both = !Same(near, r.Length);
            if (plan.Trouble != PlanTrouble.None || !plan.Both)
            {
                return plan;
            }

            OrbitShape after = OrbitShape.Of(r, v + dv, orbit.Mu, time);
            double next = far >= r.Length ? after.NextApoapsis(time + 1.0) : after.NextPeriapsis(time + 1.0);
            Vec3 r2, v2;
            after.StateAt(next, out r2, out v2);
            plan.Trouble = ToSecondApsis(r2, v2, orbit.Mu, near, out dv);
            plan.Second = new NodePlan(next, r2, v2, dv);
            return plan;
        }

        /// <summary>Импульс в апсиде: эта остаётся на месте, вторая становится <paramref name="other"/> от центра.</summary>
        private static PlanTrouble ToSecondApsis(Vec3 r, Vec3 v, double mu, double other, out Vec3 deltaV)
        {
            double rn = r.Length;
            return ToShape(r, v, mu, Math.Max(rn, other), Math.Min(rn, other), out deltaV);
        }

        /// <summary>
        /// Та же высота - с запасом на округление: у орбит вокруг солнца, в миллиардах метров, конические
        /// сечения не дают точности до метра. <paramref name="a"/> - конечная, <paramref name="b"/> - любая.
        /// </summary>
        private static bool Same(double a, double b)
        {
            return Math.Abs(a - b) <= Math.Max(SameHeight, 1e-9 * a);
        }

        /// <summary>
        /// Заданная высота чуть за ближней апсидой <paramref name="near"/> - та же высота (2026-11-04, случай
        /// автора: Дюна, 2 839,4 × 62,4 км, апоцентр 62 км, перицентр не трогали). Точно по полю это два узла:
        /// через 4 ч 20 мин на 0,07 м/с и через 8 ч на 298,23. Один в перицентре - через 35 мин, на 298,01:
        /// ради 400 м незачем ждать виток и платить больше.
        /// <para>
        /// Разница меньше <see cref="CloseHeight"/> и <see cref="CloseShare"/>: поправить её потом стоило бы самое
        /// большее около 2 м/с, у Евы, а у Дюны 1,2. Цена и ожидание в порог не входят: 1 м/с у Гилли - это 1,7 км
        /// при 18 км от центра, а от ожидания подпись «Когда» менялась бы сама за виток.
        /// </para>
        /// <para>
        /// Вторая апсида <paramref name="far"/> дальше двух таких разниц. Поправка стоит v·d/(2r), а узел, сводящий почти
        /// круговую орбиту, - v·(Ra − Rp)/(4r), и ближе разница дороже самого узла: она и есть вся работа. У
        /// круговой 62,4 км с апоцентром 62 один узел вышел бы на ноль м/с и ничего бы не сделал.
        /// </para>
        /// <para>
        /// Верх атмосферы <paramref name="air"/> не между ними: круговая на 69,7 км над Кербином вместо заказанных
        /// 70,2 снижалась бы. Меньше метра - та же высота при любых условиях (<see cref="Same"/>): без этого
        /// при апоцентре на метр под перицентром не годилась ни одна апсида, и план падал с исключением.
        /// </para>
        /// </summary>
        private static bool Close(double wanted, double near, double far, double air)
        {
            if (Same(wanted, near))
            {
                return true;
            }
            double gap = Math.Abs(wanted - near);
            return gap <= Math.Min(CloseHeight, CloseShare * near)
                && Math.Abs(far - near) >= 2.0 * gap
                && (wanted < air) == (near < air);
        }

        /// <summary>Импульс на круговую орбиту через эту точку: скорость - круговая и горизонтальная.</summary>
        public static PlanTrouble Circularize(Vec3 r, Vec3 v, double mu, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn, vr, vt;
            Vec3 rHat, tHat;
            if (!Split(r, v, out rn, out rHat, out vr, out tHat, out vt))
            {
                return PlanTrouble.Radial;
            }
            deltaV = tHat * Math.Sqrt(mu / rn) - v;
            return PlanTrouble.None;
        }

        /// <summary>
        /// Импульс на круговую орбиту через эту точку в плоскости с нормалью
        /// <paramref name="normal"/> (r × v той орбиты): скорость круговая,
        /// горизонтальная и по ходу той орбиты - <c>normal × r̂</c>, это
        /// тождество векторного произведения, верное в любых осях. Точка вне
        /// плоскости - выходит ближайшая к ней из плоскостей через точку:
        /// нормаль - заданная без составляющей вдоль радиуса. Нужно скруглению
        /// после взлёта (2026-11-01), см. <c>AscentPilot</c>.
        /// </summary>
        public static PlanTrouble CircularizeInPlane(Vec3 r, Vec3 v, double mu, Vec3 normal, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn = r.Length;
            double size = normal.Length;
            if (rn <= 0.0 || size <= 0.0)
            {
                return PlanTrouble.Radial;
            }
            Vec3 ahead = Vec3.Cross(normal, r / rn);
            double length = ahead.Length;
            if (length < 1e-9 * size)
            {
                return PlanTrouble.Radial;
            }
            deltaV = ahead * (Math.Sqrt(mu / rn) / length) - v;
            return PlanTrouble.None;
        }

        /// <summary>
        /// То же, что <see cref="InclinedPlane"/>, а когда такой плоскости через точку нет, - ближайшая к ней: с
        /// наклонением, равным широте точки (2027-01-01). Взлёт на 0° с космодрома на широте 0,1° не выходит в
        /// экватор точно, плоскости «0°» через апоцентр не было, и скругление шло по ходу: орбита автора осталась
        /// с 1,056° вместо долей градуса.
        /// </summary>
        public static bool NearestPlane(Vec3 r, Vec3 v, Vec3 north, double inclination, out Vec3 normal)
        {
            if (InclinedPlane(r, v, north, inclination, out normal))
            {
                return true;
            }
            double rn = r.Length;
            double nn = north.Length;
            if (rn <= 0.0 || nn <= 0.0)
            {
                return false;
            }
            Vec3 up = r / rn;
            Vec3 axis = north / nn;
            Vec3 along = axis - up * Vec3.Dot(axis, up);
            if (along.Length < 1e-9)
            {
                return false;
            }
            normal = along / (inclination <= 90.0 ? along.Length : -along.Length);
            return true;
        }

        /// <summary>
        /// Нормаль плоскости с наклонением <paramref name="inclination"/>° через
        /// точку <paramref name="r"/>: из двух таких плоскостей - восходящей и
        /// нисходящей - та, чей ход ближе к скорости <paramref name="v"/>. Нормаль
        /// n поперёк радиуса, и n·N = cos i: n = a·ŝ + b·(r̂ × ŝ), где ŝ - ось на
        /// север без составляющей вдоль радиуса, |ŝ до нормировки| = cos широты,
        /// a = cos i / cos широты, b = ±√(1 − a²). Широта точки больше
        /// наклонения (или у обратной - больше 180° − наклонение) - такой
        /// плоскости нет, <c>false</c>.
        /// </summary>
        /// <param name="north">Ось вращения тела на север.</param>
        public static bool InclinedPlane(Vec3 r, Vec3 v, Vec3 north, double inclination, out Vec3 normal)
        {
            normal = new Vec3();
            double rn = r.Length;
            double nn = north.Length;
            if (rn <= 0.0 || nn <= 0.0)
            {
                return false;
            }
            Vec3 up = r / rn;
            Vec3 axis = north / nn;
            Vec3 along = axis - up * Vec3.Dot(axis, up);
            double width = along.Length;
            if (width < 1e-9)
            {
                return false;
            }
            along = along / width;
            double a = Math.Cos(inclination * Math.PI / 180.0) / width;
            if (Math.Abs(a) > 1.0)
            {
                return false;
            }
            double b = Math.Sqrt(1.0 - a * a);
            Vec3 side = Vec3.Cross(up, along);
            Vec3 first = along * a + side * b;
            Vec3 second = along * a - side * b;
            normal = Vec3.Dot(Vec3.Cross(first, up), v) >= Vec3.Dot(Vec3.Cross(second, up), v) ? first : second;
            return true;
        }

        /// <summary>
        /// Импульс в узле, после которого наклонение - <paramref name="inclination"/>°.
        /// Плоскость поворачивается вокруг радиуса - линии узлов, - скорость по
        /// величине та же. Поворот вокруг r̂ на θ меняет нормаль на
        /// cos θ·ĥ − sin θ·t̂, где t̂ = ĥ × r̂ - горизонталь по ходу; в
        /// восходящем узле ось на север N = cos i·ĥ + sin i·t̂, в нисходящем -
        /// с минусом при t̂. Отсюда наклонение после поворота: i + θ в
        /// восходящем узле и i − θ в нисходящем - для любых осей, если все
        /// произведения в одних. Вне узла поворот тоже считается, но наклонение
        /// выйдет другим: линия узлов сдвинется.
        /// </summary>
        /// <param name="north">Ось вращения тела на север.</param>
        public static PlanTrouble ToInclination(Vec3 r, Vec3 v, Vec3 north, double inclination, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn, vr, vt;
            Vec3 rHat, tHat;
            if (!Split(r, v, out rn, out rHat, out vr, out tHat, out vt))
            {
                return PlanTrouble.Radial;
            }
            Vec3 h = Vec3.Cross(r, v);
            Vec3 hHat = h / h.Length;
            double current = OrbitShape.Angle(h, north);
            bool ascending = Vec3.Dot(v, north) >= 0.0;
            double theta = (ascending ? inclination - current : current - inclination) * Math.PI / 180.0;
            Vec3 turned = rHat * vr + (tHat * Math.Cos(theta) + hHat * Math.Sin(theta)) * vt;
            deltaV = turned - v;
            return PlanTrouble.None;
        }

        /// <summary>
        /// Апоцентр при горизонтальной скорости <paramref name="s"/>: из энергии
        /// и момента импульса, a·(1 + e). Незамкнутая - бесконечность.
        /// </summary>
        public static double ApoapsisAt(double rn, double vr, double s, double mu)
        {
            double energy = 0.5 * (vr * vr + s * s) - mu / rn;
            if (energy >= 0.0)
            {
                return double.PositiveInfinity;
            }
            double h = rn * s;
            double e = Math.Sqrt(Math.Max(0.0, 1.0 + 2.0 * energy * h * h / (mu * mu)));
            return -mu / (2.0 * energy) * (1.0 + e);
        }

        /// <summary>Перицентр при горизонтальной скорости <paramref name="s"/>: h²/(μ·(1 + e)) - для любого сечения.</summary>
        public static double PeriapsisAt(double rn, double vr, double s, double mu)
        {
            double energy = 0.5 * (vr * vr + s * s) - mu / rn;
            double h = rn * s;
            double e = Math.Sqrt(Math.Max(0.0, 1.0 + 2.0 * energy * h * h / (mu * mu)));
            return h * h / (mu * (1.0 + e));
        }

        /// <summary>
        /// Скорость - на радиальную и горизонтальную по ходу. Горизонтальной нет
        /// (отвесное падение) - <c>false</c>: плоскость орбиты не определена.
        /// </summary>
        private static bool Split(Vec3 r, Vec3 v, out double rn, out Vec3 rHat, out double vr,
            out Vec3 tHat, out double vt)
        {
            rn = r.Length;
            rHat = r / rn;
            vr = Vec3.Dot(v, rHat);
            Vec3 horizontal = v - rHat * vr;
            vt = horizontal.Length;
            if (vt <= 1e-9)
            {
                tHat = new Vec3();
                return false;
            }
            tHat = horizontal / vt;
            return true;
        }
    }
}
