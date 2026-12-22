using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Следующий шаг сближения.</summary>
    public enum RendezvousStep
    {
        /// <summary>Ближе полутора расстояний подхода, скорости уравнены.</summary>
        Done,

        /// <summary>Совместить плоскость орбиты с плоскостью цели.</summary>
        Plane,

        /// <summary>Цель почти на той же орбите: уйти на орбиту ожидания.</summary>
        Phasing,

        /// <summary>Переход к цели по Гоману.</summary>
        Transfer,

        /// <summary>Поправка курса по Ламберту: промах велик или курс - прямо в цель.</summary>
        Correct,

        /// <summary>Уравнять скорости в момент наибольшего сближения.</summary>
        Match,

        /// <summary>Подход по Ламберту к точке в стороне от цели.</summary>
        Close,

        /// <summary>
        /// Последний шаг: медленно по прямой к цели, пока до ближайшей её детали не останется
        /// расстояние подхода (2026-11-15). Только когда цель в сцене и её детали видны.
        /// </summary>
        Final,

        /// <summary>Узел не построить - причина в <see cref="RendezvousPlan.Trouble"/>.</summary>
        Failed,
    }

    /// <summary>Что делать дальше и каким узлом.</summary>
    public sealed class RendezvousPlan
    {
        public RendezvousStep Step;

        /// <summary>Узел шага; у <see cref="RendezvousStep.Done"/> и <see cref="RendezvousStep.Failed"/> - нет.</summary>
        public NodePlan Node;

        /// <summary>Наибольшее сближение: когда и на сколько, м; не считали - <c>NaN</c>.</summary>
        public double Meet = double.NaN;
        public double Miss = double.NaN;

        /// <summary>Угол между плоскостями орбит, °.</summary>
        public double Inclination;

        public PlanTrouble Trouble;
    }

    /// <summary>
    /// Сближение вкладки Kerb Maneuvers (2026-10-30): совместить плоскости,
    /// перейти к цели по Гоману, поправить курс, уравнять скорости в
    /// момент наибольшего сближения и подойти на сотню метров. Здесь - то, чего
    /// нет у «Построить манёвр»: наибольшее сближение двух орбит, поворот
    /// плоскости в узле с орбитой цели, перехват по Ламберту и орбита ожидания.
    /// </summary>
    public static class Rendezvous
    {
        /// <summary>Плоскости считаются совпавшими, если угол между ними меньше этого, °.</summary>
        public const double PlaneTolerance = 0.05;

        /// <summary>
        /// Расстояние подхода по умолчанию, м: на столько от цели наводятся и
        /// переход, и поправки, и подход - не в саму цель. Решено 2026-10-30 по
        /// просьбе автора: перехват, нацеленный в саму цель, приходилось
        /// обрывать вручную, чтобы до цели осталось 50–70 м.
        /// </summary>
        public const double DefaultStandoff = 50.0;

        /// <summary>Расстояние подхода - в этих пределах, м.</summary>
        public const double MinStandoff = 20.0;
        public const double MaxStandoff = 1000.0;

        /// <summary>Сближение кончено ближе стольких расстояний подхода: при 50 м - ближе 75.</summary>
        public const double FinishShare = 1.5;

        /// <summary>Сближение ближе этой доли расстояния подхода - курс в саму цель: в точке сближения не уравнивать.</summary>
        public const double TooCloseShare = 0.5;

        /// <summary>Ближе этого к цели - подход по Ламберту, а не переход по Гоману, м.</summary>
        public const double CloseRange = 25000.0;

        /// <summary>Промах больше этого - поправка курса, иначе - уравнять скорости, м.</summary>
        public const double MissTolerance = 1000.0;

        /// <summary>
        /// Поправка курса - не больше этой доли орбитальной скорости. Дороже - это
        /// уже не поправка, а другой путь: аппарат не на перехвате, а орбиты просто
        /// проходят рядом (<see cref="Next"/>).
        /// </summary>
        public const double CorrectShare = 0.1;

        /// <summary>
        /// Путь может опуститься ниже перицентра цели на такую долю: перехват приходит
        /// к ней не в самой апсиде. Цель выше границы <c>lowest</c> - граница и держит.
        /// </summary>
        public const double FloorSlack = 0.01;

        /// <summary>
        /// Подход уводит орбиту ниже границы: полёт в столько раз дольше за попытку, пока не упрётся
        /// в <see cref="MaxApproachShare"/>. Дольше - медленнее, и орбита после узла ближе к орбите цели.
        /// </summary>
        private const double LongerApproach = 1.25;

        /// <summary>
        /// Дольше не помогло: столько раз вдвое короче обычного. У малого тела быстрый путь
        /// незамкнут, и его перицентр уже позади (<see cref="Clears"/>).
        /// </summary>
        private const int ShorterApproaches = 2;

        /// <summary>Скорость подхода - расстояние за столько секунд, но в пределах 1–20 м/с.</summary>
        public const double ApproachTime = 120.0;
        public const double MinApproach = 1.0;
        public const double MaxApproach = 20.0;

        /// <summary>Подход - не дольше этой доли периода: перехват по Ламберту - за один неполный виток.</summary>
        public const double MaxApproachShare = 0.4;

        /// <summary>Орбита ожидания - на столько радиуса цели ниже, а если ниже нельзя - выше.</summary>
        public const double PhasingShare = 0.1;

        /// <summary>Узел дальнего шага - не раньше чем через столько секунд: развернуться.</summary>
        public const double Lead = 60.0;

        /// <summary>Узел подхода и уравнивания вблизи - через столько секунд.</summary>
        public const double CloseLead = 30.0;

        /// <summary>Относительная скорость меньше этой - уравнена, м/с.</summary>
        public const double Matched = 0.5;

        /// <summary>
        /// Поправка курса после подхода (2026-11-15): до встречи дольше этого, с, а промах
        /// расходится с прицелом больше <see cref="CorrectTolerance"/> подхода - за
        /// <see cref="CorrectLead"/> до встречи навестись заново. Исполнитель тогда кончал узел с
        /// остатком до 0,1 м/с, и за 480 с подхода с 9,6 км это до 48 м - столько же, сколько
        /// сам подход; за 120 с - до 12 м.
        /// </summary>
        public const double CorrectAhead = 240.0;

        public const double CorrectLead = 120.0;

        public const double CorrectTolerance = 0.25;

        /// <summary>
        /// Последний шаг (<see cref="RendezvousStep.Final"/>): скорость - остаток пути за 60 с, в
        /// пределах 0,2–1 м/с. Ошибка исполнителя 0,1 м/с за минуту - около 6 м
        /// (с 2026-12-22 он дожимает до 0,02 м/с).
        /// </summary>
        public const double FinalTime = 60.0;

        public const double MinFinal = 0.2;
        public const double MaxFinal = 1.0;

        /// <summary>Последний шаг - при относительной скорости не больше этой, м/с: быстрее - сначала уравнять.</summary>
        public const double FinalLimit = 2.0;

        /// <summary>Точек на отрезок поиска наибольшего сближения: дальше - золотое сечение.</summary>
        private const int ApproachSamples = 400;

        private const int GoldenSteps = 60;

        /// <summary>
        /// Следующий шаг - по тому, где аппарат и цель сейчас; после каждого
        /// узла решается заново - так ошибки исполнения не
        /// копятся. «Подход» - <paramref name="standoff"/>, по умолчанию 50 м:
        /// <list type="number">
        /// <item>Ближе 1,5 подхода: скорости уравнены - конец, нет - уравнять
        /// сейчас.</item>
        /// <item>Ближе <see cref="CloseRange"/>: наибольшее сближение подведёт
        /// на половину - полтора подхода - уравнять в нём; ближе половины (курс
        /// в саму цель) или дальше - подход по Ламберту к точке на расстоянии
        /// подхода от цели.</item>
        /// <item>Наибольшее сближение за полтора витка ближе
        /// <see cref="CloseRange"/> - аппарат уже на перехвате: промах от
        /// половины подхода до <see cref="MissTolerance"/> - уравнять в нём; иначе
        /// поправка по Ламберту, а нет на неё времени и курс в саму цель -
        /// уравнять скорости сейчас, пока не поздно. Поправка дороже
        /// <see cref="CorrectShare"/> или уводит под поверхность - значит, это не
        /// перехват: дальше обычным путём.</item>
        /// <item>Плоскости расходятся больше <see cref="PlaneTolerance"/> - поворот
        /// в узле с плоскостью цели.</item>
        /// <item>Переход по Гоману - только узел разгона, нацеленный на точку
        /// на расстоянии подхода от цели по радиусу, со стороны аппарата:
        /// скорость прибытия в апсиде перехода горизонтальна, и мимо цели
        /// аппарат проходит на этом расстоянии, а не врезается в неё.
        /// Уравнивание считается потом, по настоящему пути. Фаза не сходится -
        /// орбита ожидания.</item>
        /// </list>
        /// <para>
        /// Ни один узел не уводит путь под поверхность (2026-11-03, разбор аварии автора
        /// у Минмуса). С круговой орбиты на 20 км к цели на 6,6 км под 11° плоскости шли
        /// рядом: наибольшее сближение за полтора витка 14,8 км, и выходила «поправка» по
        /// Ламберту почти на весь виток - 164 м/с при орбитальной 147, перицентр на 51 км
        /// под поверхностью. Аппарат разбивался, не дождавшись второго этапа, хотя плоскость,
        /// переход и уравнивание стоят около 45 м/с.
        /// </para>
        /// <para>
        /// Подход ниже границы сначала пробует полёт дольше (<see cref="Approach"/>, 2026-11-03,
        /// ложный отказ у автора). Аппарат 80,8×106 км, цель 78×82 км, граница 71,2 км, до цели
        /// 3,8 км: за 192 с нужен узел 78,7 м/с и перицентр после него 70,6 км, на 600 м ниже. Было
        /// только короче, а это хуже: 96 с - 58,6 км, 48 с - 37,1 км. А за 240 с - 73,1 км и
        /// 72,1 м/с: и выше, и дешевле. Сам путь за эти 192 с не опускался ниже 79 км.
        /// </para>
        /// <para>
        /// Размеры (2026-11-15, авария автора у Минмуса). Расстояния здесь - между центрами масс, а
        /// станция Space-Hotel-20 из 629 деталей торчит от своего на 43 м, посадочный аппарат - на 12 м.
        /// Подход с 9,6 км на 20 м/с с остатком исполнителя 0,1 м/с вышел на 28 м вместо 50, это
        /// не меньше половины подхода, и уравнивание 21 м/с в этой точке кончилось ударом. Теперь
        /// издалека - шар: всё отсчитывается от <paramref name="clearance"/>, ближе неё аппараты
        /// могут задеть друг друга при любом повороте. Подход за 4 минуты до встречи поправляется. А
        /// когда скорости уравнены и известен настоящий зазор <paramref name="gap"/>, последний шаг
        /// подводит по прямой, пока до ближайшей детали цели не останется расстояние подхода.
        /// </para>
        /// </summary>
        /// <param name="lowest">Ниже этого радиуса орбиту не опускать: атмосфера или рельеф с запасом.</param>
        /// <param name="standoff">Расстояние подхода к цели, м.</param>
        /// <param name="clearance">
        /// Граница между центрами масс, м: самые далёкие детали цели и аппарата от их центров плюс
        /// запас. 0 - аппараты точки, как до 2026-11-15.
        /// </param>
        /// <param name="gap">
        /// Настоящий зазор сейчас, м: от шара аппарата до ближайшей детали цели при нынешнем её
        /// повороте. <c>NaN</c> - не известен: цели нет в сцене.
        /// </param>
        /// <param name="sooner">
        /// Можно ли вместо ожидания дешёвого окна перехода уйти на орбиту ожидания и встретиться
        /// раньше (<see cref="Sooner"/>). Ложь - у плана, который сам считает сравнение, и после
        /// орбиты ожидания: иначе ожидание наращивалось бы по 50 м/с за каждый шаг.
        /// </param>
        public static RendezvousPlan Next(OrbitState vessel, OrbitState target, double mu, double now, double lowest,
            double standoff, double clearance = 0.0, double gap = double.NaN, bool sooner = true)
        {
            var plan = new RendezvousPlan();
            Vec3 rv, vv, rt, vt;
            vessel(now, out rv, out vv);
            target(now, out rt, out vt);
            OrbitShape own = OrbitShape.Of(rv, vv, mu, now);
            Vec3 targetNormal = Vec3.Cross(rt, vt);
            plan.Inclination = RelativeInclination(own.Normal, targetNormal);
            double distance = (rt - rv).Length;
            double speed = (vt - vv).Length;
            if (!own.Closed)
            {
                plan.Step = RendezvousStep.Failed;
                plan.Trouble = PlanTrouble.NeedClosed;
                return plan;
            }
            Vec3 away = distance > 1e-3 ? (rv - rt) / distance : new Vec3();
            double aim = clearance + standoff;
            double finish = clearance + FinishShare * standoff;
            double tooClose = clearance + TooCloseShare * standoff;
            double floor = Math.Min(lowest, OrbitShape.Of(rt, vt, mu, now).Periapsis * (1.0 - FloorSlack));

            if (distance <= finish)
            {
                if (!double.IsNaN(gap) && gap > FinishShare * standoff && speed <= FinalLimit
                    && Final(plan, vessel, target, mu, now, distance, gap, standoff, away, own.Period, floor))
                {
                    return plan;
                }
                plan.Step = speed <= Matched ? RendezvousStep.Done : RendezvousStep.Match;
                if (plan.Step == RendezvousStep.Match)
                {
                    plan.Node = MatchAt(vessel, target, now + CloseLead);
                }
                return plan;
            }

            double window = Math.Min(1.5 * own.Period, 86400.0);
            double miss;
            double meet = ClosestApproach(vessel, target, now, now + window, out miss);
            plan.Meet = meet;
            plan.Miss = miss;

            if (distance <= CloseRange)
            {
                // Подход издалека долог, и остаток исполнителя уводит промах на десятки метров
                // (2026-11-15: 28 м вместо 50). Только у пути, что идёт к прицелу, а не мимо цели
                // вообще: такой - снова подход.
                if (meet - now > CorrectAhead && miss <= finish + standoff
                    && Math.Abs(miss - aim) > CorrectTolerance * standoff
                    && Recourse(plan, vessel, target, mu, meet, away, aim, floor))
                {
                    return plan;
                }
                if (miss >= tooClose && miss <= finish && meet > now + CloseLead)
                {
                    plan.Step = RendezvousStep.Match;
                    plan.Node = MatchAt(vessel, target, meet);
                    return plan;
                }
                return Approach(plan, vessel, target, mu, now + CloseLead, ApproachFlight(distance, own.Period),
                    MaxApproachShare * own.Period, away, aim, floor);
            }

            if (miss <= CloseRange)
            {
                if (miss >= tooClose && miss <= MissTolerance)
                {
                    plan.Step = RendezvousStep.Match;
                    plan.Node = MatchAt(vessel, target, meet);
                    return plan;
                }
                if (meet - now <= 3.0 * Lead)
                {
                    plan.Step = RendezvousStep.Match;
                    plan.Node = MatchAt(vessel, target, miss < tooClose ? now + CloseLead : meet);
                    return plan;
                }
                plan.Step = RendezvousStep.Correct;
                Aim(plan, vessel, target, mu, now + Lead, meet, away, aim);
                if (plan.Step == RendezvousStep.Correct && Clears(plan.Node, vessel, mu, floor)
                    && Affordable(plan.Node, vessel))
                {
                    return plan;
                }
            }

            // Дальше - надолго, и своя орбита должна дожить: перицентр ниже границы, и
            // поворот плоскости или переход не успеют раньше удара.
            if (own.Periapsis < floor)
            {
                return Below(plan);
            }

            if (plan.Inclination > PlaneTolerance)
            {
                double t = NextRelativeNode(own, targetNormal, now + Lead);
                if (!double.IsNaN(t))
                {
                    Vec3 r, v, dv;
                    own.StateAt(t, out r, out v);
                    if (ToPlane(r, v, targetNormal, out dv) == PlanTrouble.None)
                    {
                        plan.Step = RendezvousStep.Plane;
                        plan.Node = new NodePlan(t, r, v, dv);
                        return plan;
                    }
                }
            }

            // Прицел - на расстоянии подхода от цели по радиусу, со стороны
            // аппарата: ниже, если он догоняет снизу, выше - если сверху. Поперёк
            // плоскости нельзя: переход на 180°, и такую точку наклон плоскости
            // перехода не сдвигает - наведение сходилось в саму цель.
            double lift = own.SemiMajorAxis < OrbitShape.Of(rt, vt, mu, now).SemiMajorAxis ? -aim : aim;
            OrbitState aside = (double t, out Vec3 position, out Vec3 velocity) =>
            {
                target(t, out position, out velocity);
                position = position + position / position.Length * lift;
            };
            TargetTransfer transfer;
            PlanTrouble trouble = Hohmann.ToTarget(own, aside, 0.0, 0.0, 0.0, false, now + Lead, out transfer);
            if (trouble == PlanTrouble.None)
            {
                plan.Step = RendezvousStep.Transfer;
                plan.Node = transfer.Departure;
                plan.Meet = transfer.ArrivalTime;
                if (!Clears(plan.Node, vessel, mu, floor))
                {
                    return Below(plan);
                }
                if (sooner && !transfer.Underway && transfer.Turn == null)
                {
                    Sooner(plan, vessel, target, mu, now, lowest, standoff, clearance, own,
                        OrbitShape.Of(rt, vt, mu, now).SemiMajorAxis, transfer, floor);
                }
                return plan;
            }
            if (trouble == PlanTrouble.NoPhase)
            {
                NodePlan first, second;
                bool both;
                double radius = PhasingRadius(OrbitShape.Of(rt, vt, mu, now).SemiMajorAxis, lowest);
                trouble = Hohmann.ToAltitude(own, radius, now + Lead, out first, out second, out both);
                if (trouble == PlanTrouble.None)
                {
                    plan.Step = RendezvousStep.Phasing;
                    plan.Node = first;
                    return plan;
                }
            }
            plan.Step = RendezvousStep.Failed;
            plan.Trouble = trouble;
            return plan;
        }

        /// <summary>
        /// Этапы сближения наперёд (2026-11-01, просьба автора: «Сблизиться»
        /// сначала раскладывает сближение на этапы, а выполняет их «Выполнить»).
        /// Решения те же, что у <see cref="Next"/>, узел за узлом - будто каждый
        /// исполнен мгновенно и точно: после узла аппарат на орбите, какую узел
        /// даёт сразу, и следующий шаг решается через секунду после узла. Так
        /// идёт и проверка сближения целиком, импульсами. Исполнение неточно,
        /// поэтому план - оценка: автопилот всё равно решает каждый шаг заново
        /// по настоящему положению. Последний элемент - <see cref="RendezvousStep.Done"/>
        /// или <see cref="RendezvousStep.Failed"/>; не сошлось за
        /// <paramref name="max"/> этапов - последним идёт обычный этап.
        /// <para>
        /// Настоящий зазор <paramref name="gap"/> известен только сейчас. Дальше он - оценка: на
        /// сколько центры масс ближе зазора сейчас, на столько и потом, будто цель повёрнута к
        /// аппарату тем же боком (2026-11-15).
        /// </para>
        /// </summary>
        public static List<RendezvousPlan> Stages(OrbitState vessel, OrbitState target, double mu, double now,
            double lowest, double standoff, int max, double clearance = 0.0, double gap = double.NaN,
            bool sooner = true)
        {
            var stages = new List<RendezvousPlan>();
            OrbitState current = vessel;
            double at = now;
            double shift = double.IsNaN(gap) ? double.NaN : Distance(vessel, target, now) - gap;
            for (int i = 0; i < max; i++)
            {
                double estimate = double.IsNaN(shift) ? double.NaN : Distance(current, target, at) - shift;
                RendezvousPlan plan = Next(current, target, mu, at, lowest, standoff, clearance, estimate, sooner);
                stages.Add(plan);
                if (plan.Step == RendezvousStep.Done || plan.Step == RendezvousStep.Failed)
                {
                    break;
                }
                if (plan.Step == RendezvousStep.Phasing)
                {
                    sooner = false;
                }
                Vec3 r, v;
                current(plan.Node.Time, out r, out v);
                Vec3 after = v + plan.Node.DeltaV;
                double epoch = plan.Node.Time;
                current = (double t, out Vec3 position, out Vec3 velocity) =>
                    Conic.Propagate(r, after, mu, t - epoch, out position, out velocity);
                at = epoch + 1.0;
            }
            return stages;
        }

        /// <summary>
        /// Подход по Ламберту с первым полётом, после которого путь не опускается ниже
        /// <paramref name="floor"/>: обычный <paramref name="usual"/>, потом всё дольше до
        /// <paramref name="longest"/>, потом короче обычного. Не подошёл ни один - отказ; у Ламберта
        /// не нашлось решения ни на один - та же причина, что и у него.
        /// </summary>
        private static RendezvousPlan Approach(RendezvousPlan plan, OrbitState vessel, OrbitState target, double mu,
            double start, double usual, double longest, Vec3 away, double standoff, double floor)
        {
            bool solved = false;
            for (double flight = usual; ; flight = Math.Min(flight * LongerApproach, longest))
            {
                if (ApproachClears(plan, vessel, target, mu, start, flight, away, standoff, floor, ref solved))
                {
                    return plan;
                }
                if (flight >= longest)
                {
                    break;
                }
            }
            double shorter = usual;
            for (int attempt = 0; attempt < ShorterApproaches; attempt++)
            {
                shorter *= 0.5;
                if (ApproachClears(plan, vessel, target, mu, start, shorter, away, standoff, floor, ref solved))
                {
                    return plan;
                }
            }
            return solved ? Below(plan) : plan;
        }

        /// <summary>
        /// Последний шаг по настоящему зазору (2026-11-15): аппарат почти стоит в шаре у цели, а до
        /// ближайшей её детали дальше полутора подходов. Узел - по Ламберту по прямой к цели, к
        /// точке, где зазор станет расстоянием подхода; по прямой - чтобы цель оставалась повёрнута
        /// к аппарату тем же боком, каким её мерили. Узел уже исполнен и аппарат идёт к цели -
        /// уравнять, когда расстояние дойдёт до этой точки: при сближении в саму цель момента
        /// наибольшего сближения нет. Узла нет - <c>false</c>, тогда сближение кончено по шару.
        /// </summary>
        private static bool Final(RendezvousPlan plan, OrbitState vessel, OrbitState target, double mu, double now,
            double distance, double gap, double standoff, Vec3 away, double period, double floor)
        {
            double radius = distance - gap + standoff;
            double move = gap - standoff;
            double flight = FinalFlight(move);
            Vec3 rv, vv, rt, vt;
            vessel(now, out rv, out vv);
            target(now, out rt, out vt);
            double closing = -Vec3.Dot(vv - vt, away);
            if (closing >= 0.5 * move / flight)
            {
                double until = now + Math.Min(3.0 * move / closing, MaxApproachShare * period);
                double reach = FirstWithin(vessel, target, now, until, radius);
                if (!double.IsNaN(reach))
                {
                    plan.Step = RendezvousStep.Match;
                    plan.Node = MatchAt(vessel, target, reach);
                    plan.Meet = reach;
                    plan.Miss = radius;
                    return true;
                }
            }
            double start = now + CloseLead;
            Vec3 r, v, v1, v2;
            vessel(start, out r, out v);
            target(start + flight, out rt, out vt);
            if (!Lambert.Solve(r, rt + away * radius, flight, mu, Vec3.Cross(r, v), out v1, out v2))
            {
                return false;
            }
            var node = new NodePlan(start, r, v, v1 - v);
            if (!Clears(node, vessel, mu, floor))
            {
                return false;
            }
            plan.Step = RendezvousStep.Final;
            plan.Node = node;
            plan.Meet = start + flight;
            plan.Miss = radius;
            return true;
        }

        /// <summary>Время последнего шага на путь <paramref name="move"/>, м: со скоростью путь за 60 с, в пределах 0,2–1 м/с.</summary>
        public static double FinalFlight(double move)
        {
            double speed = Math.Max(MinFinal, Math.Min(MaxFinal, move / FinalTime));
            return move / speed;
        }

        /// <summary>
        /// Поправка курса за <see cref="CorrectLead"/> до встречи <paramref name="meet"/> к той же
        /// точке на <paramref name="aim"/> от цели, что у подхода. Не построить или путь ниже
        /// границы - <c>false</c>, план не тронут.
        /// </summary>
        private static bool Recourse(RendezvousPlan plan, OrbitState vessel, OrbitState target, double mu,
            double meet, Vec3 away, double aim, double floor)
        {
            var attempt = new RendezvousPlan { Step = RendezvousStep.Correct };
            Aim(attempt, vessel, target, mu, meet - CorrectLead, meet, away, aim);
            if (attempt.Step != RendezvousStep.Correct || !Clears(attempt.Node, vessel, mu, floor))
            {
                return false;
            }
            plan.Step = RendezvousStep.Correct;
            plan.Node = attempt.Node;
            return true;
        }

        /// <summary>
        /// Первый момент на [<paramref name="from"/>, <paramref name="until"/>], когда аппараты не
        /// дальше <paramref name="radius"/>: 400 точек, потом деление пополам. Нет - <c>NaN</c>.
        /// </summary>
        public static double FirstWithin(OrbitState a, OrbitState b, double from, double until, double radius)
        {
            if (Distance(a, b, from) <= radius)
            {
                return from;
            }
            if (double.IsNaN(until) || until <= from)
            {
                return double.NaN;
            }
            double step = (until - from) / ApproachSamples;
            for (int i = 1; i <= ApproachSamples; i++)
            {
                double hi = from + i * step;
                if (Distance(a, b, hi) > radius)
                {
                    continue;
                }
                double lo = hi - step;
                for (int k = 0; k < GoldenSteps && hi - lo > 1e-3; k++)
                {
                    double mid = 0.5 * (lo + hi);
                    if (Distance(a, b, mid) <= radius)
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                return hi;
            }
            return double.NaN;
        }

        /// <summary>Подход с полётом <paramref name="flight"/> - в план; <c>true</c> - путь после него выше границы.</summary>
        private static bool ApproachClears(RendezvousPlan plan, OrbitState vessel, OrbitState target, double mu,
            double start, double flight, Vec3 away, double standoff, double floor, ref bool solved)
        {
            plan.Step = RendezvousStep.Close;
            plan.Meet = start + flight;
            Aim(plan, vessel, target, mu, start, start + flight, away, standoff);
            if (plan.Step == RendezvousStep.Failed)
            {
                return false;
            }
            solved = true;
            return Clears(plan.Node, vessel, mu, floor);
        }

        /// <summary>
        /// Путь после узла не опускается ниже <paramref name="floor"/>: перицентр выше,
        /// или орбита незамкнута и перицентр уже позади. Смотрим весь путь, а не только
        /// до прибытия: следующий узел может и не выполниться.
        /// </summary>
        private static bool Clears(NodePlan node, OrbitState vessel, double mu, double floor)
        {
            Vec3 r, v;
            vessel(node.Time, out r, out v);
            Vec3 after = v + node.DeltaV;
            OrbitShape path = OrbitShape.Of(r, after, mu, node.Time);
            return path.Periapsis >= floor || (!path.Closed && Vec3.Dot(r, after) >= 0.0);
        }

        /// <summary>Узел по карману поправке: не дороже <see cref="CorrectShare"/> скорости в его момент.</summary>
        private static bool Affordable(NodePlan node, OrbitState vessel)
        {
            Vec3 r, v;
            vessel(node.Time, out r, out v);
            return node.DeltaV.Length <= CorrectShare * v.Length;
        }

        /// <summary>Отказ: узла, после которого аппарат цел, нет.</summary>
        private static RendezvousPlan Below(RendezvousPlan plan)
        {
            plan.Step = RendezvousStep.Failed;
            plan.Trouble = PlanTrouble.BelowSurface;
            return plan;
        }

        /// <summary>Узел уравнивания скоростей в момент <paramref name="time"/>: скорость - как у цели.</summary>
        private static NodePlan MatchAt(OrbitState vessel, OrbitState target, double time)
        {
            Vec3 rv, vv, rt, vt;
            vessel(time, out rv, out vv);
            target(time, out rt, out vt);
            return new NodePlan(time, rv, vv, vt - vv);
        }

        /// <summary>
        /// Перехват по Ламберту из момента <paramref name="start"/> в точку на
        /// <paramref name="standoff"/> от цели к моменту <paramref name="arrival"/>.
        /// Отступ - поперёк относительной скорости прибытия, со стороны, где
        /// аппарат сейчас: тогда он проходит мимо цели на отступе, а не через
        /// точку отступа прямо в неё. Скорость прибытия известна только из
        /// решения - отступ уточняется по нему трижды. Решения нет -
        /// <see cref="RendezvousStep.Failed"/>.
        /// </summary>
        private static RendezvousPlan Aim(RendezvousPlan plan, OrbitState vessel, OrbitState target, double mu,
            double start, double arrival, Vec3 away, double standoff)
        {
            Vec3 r, v, rt, vt;
            vessel(start, out r, out v);
            target(arrival, out rt, out vt);
            Vec3 offset = away * standoff;
            Vec3 v1 = new Vec3();
            for (int pass = 0; pass < 3; pass++)
            {
                Vec3 v2;
                if (!Lambert.Solve(r, rt + offset, arrival - start, mu, Vec3.Cross(r, v), out v1, out v2))
                {
                    plan.Step = RendezvousStep.Failed;
                    plan.Trouble = PlanTrouble.Radial;
                    return plan;
                }
                offset = Across(away, v2 - vt) * standoff;
            }
            plan.Node = new NodePlan(start, r, v, v1 - v);
            return plan;
        }

        /// <summary>
        /// Часть <paramref name="side"/> поперёк <paramref name="motion"/>, единичная;
        /// они почти вдоль - любой перпендикуляр к движению.
        /// </summary>
        private static Vec3 Across(Vec3 side, Vec3 motion)
        {
            double length = motion.Length;
            if (length <= 1e-9)
            {
                return side;
            }
            Vec3 m = motion / length;
            Vec3 across = side - m * Vec3.Dot(side, m);
            if (across.Length <= 1e-6)
            {
                across = Math.Abs(m.X) < 0.9 ? new Vec3(1.0, 0.0, 0.0) : new Vec3(0.0, 1.0, 0.0);
                across = across - m * Vec3.Dot(across, m);
            }
            return across / across.Length;
        }

        /// <summary>
        /// Момент наибольшего сближения двух аппаратов на отрезке
        /// [<paramref name="from"/>, <paramref name="until"/>] - по коническим
        /// сечениям: 400 точек, потом золотое сечение между соседями наименьшей.
        /// </summary>
        public static double ClosestApproach(OrbitState a, OrbitState b, double from, double until, out double distance)
        {
            distance = double.NaN;
            if (double.IsNaN(until) || until <= from)
            {
                return double.NaN;
            }
            double step = (until - from) / ApproachSamples;
            int best = 0;
            double bestDistance = double.PositiveInfinity;
            for (int i = 0; i <= ApproachSamples; i++)
            {
                double d = Distance(a, b, from + i * step);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }

            double lo = from + Math.Max(0, best - 1) * step;
            double hi = from + Math.Min(ApproachSamples, best + 1) * step;
            for (int i = 0; i < GoldenSteps && hi - lo > 1e-3; i++)
            {
                double t1 = lo + 0.382 * (hi - lo);
                double t2 = lo + 0.618 * (hi - lo);
                if (Distance(a, b, t1) < Distance(a, b, t2))
                {
                    hi = t2;
                }
                else
                {
                    lo = t1;
                }
            }
            double time = 0.5 * (lo + hi);
            distance = Distance(a, b, time);
            if (bestDistance < distance)
            {
                time = from + best * step;
                distance = bestDistance;
            }
            return time;
        }

        /// <summary>Угол между плоскостями орбит по их нормалям, °.</summary>
        public static double RelativeInclination(Vec3 normal, Vec3 targetNormal)
        {
            return OrbitShape.Angle(normal, targetNormal);
        }

        /// <summary>
        /// Следующий узел с плоскостью цели - там, где орбита аппарата её
        /// пересекает (линия N₁ × N₂), - из двух тот, где аппарат дальше от
        /// центра: он там медленнее, и поворот плоскости дешевле. Равны
        /// (круговая орбита) - ближайший. Плоскости совпадают - <c>NaN</c>.
        /// <paramref name="cheapest"/> ложь - всегда ближайший ("где" у "Взять по цели", 2026-12-10).
        /// </summary>
        public static double NextRelativeNode(OrbitShape shape, Vec3 targetNormal, double after, bool cheapest = true)
        {
            Vec3 line = Vec3.Cross(shape.Normal, targetNormal);
            if (line.Length <= 1e-12 * shape.Normal.Length * targetNormal.Length)
            {
                return double.NaN;
            }
            double t1 = shape.NextAnomaly(shape.AnomalyOf(line), after);
            double t2 = shape.NextAnomaly(shape.AnomalyOf(line * -1.0), after);
            if (double.IsNaN(t1) || double.IsNaN(t2))
            {
                return double.IsNaN(t1) ? t2 : t1;
            }
            Vec3 r1, v1, r2, v2;
            shape.StateAt(t1, out r1, out v1);
            shape.StateAt(t2, out r2, out v2);
            if (!cheapest || Math.Abs(r1.Length - r2.Length) <= 1e-6 * r1.Length)
            {
                return Math.Min(t1, t2);
            }
            return r1.Length > r2.Length ? t1 : t2;
        }

        /// <summary>
        /// Импульс в узле с плоскостью цели, после которого скорость лежит в
        /// ней: радиальная часть та же, горизонтальная - той же величины, но по
        /// ходу орбиты цели (N̂ × r̂). В самом узле r лежит в обеих плоскостях,
        /// и импульс - 2·v·sin(Δi/2), как у «Изменить наклонение».
        /// </summary>
        public static PlanTrouble ToPlane(Vec3 r, Vec3 v, Vec3 targetNormal, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            double rn = r.Length;
            Vec3 rHat = r / rn;
            double vr = Vec3.Dot(v, rHat);
            Vec3 horizontal = v - rHat * vr;
            double vt = horizontal.Length;
            Vec3 along = Vec3.Cross(targetNormal / targetNormal.Length, rHat);
            double length = along.Length;
            if (vt <= 1e-9 || length <= 1e-9)
            {
                return PlanTrouble.Radial;
            }
            deltaV = rHat * vr + along / length * vt - v;
            return PlanTrouble.None;
        }

        /// <summary>
        /// Перехват по Ламберту: какой импульс в точке (<paramref name="r"/>,
        /// <paramref name="v"/>) приведёт аппарат в <paramref name="aim"/> через
        /// <paramref name="flight"/> секунд - в ту же сторону, что он летит.
        /// Решения нет - <c>false</c>.
        /// </summary>
        public static bool Intercept(Vec3 r, Vec3 v, Vec3 aim, double flight, double mu, out Vec3 deltaV)
        {
            deltaV = new Vec3();
            Vec3 v1, v2;
            if (!Lambert.Solve(r, aim, flight, mu, Vec3.Cross(r, v), out v1, out v2))
            {
                return false;
            }
            deltaV = v1 - v;
            return true;
        }

        /// <summary>
        /// Время подхода с расстояния <paramref name="distance"/>: со скоростью
        /// расстояние за <see cref="ApproachTime"/> в пределах 1–20 м/с, но не
        /// дольше <see cref="MaxApproachShare"/> периода.
        /// </summary>
        public static double ApproachFlight(double distance, double period)
        {
            double speed = Math.Max(MinApproach, Math.Min(MaxApproach, distance / ApproachTime));
            double flight = distance / speed;
            return double.IsNaN(period) ? flight : Math.Min(flight, MaxApproachShare * period);
        }

        /// <summary>
        /// Переплата, которую автор согласен отдать, чтобы не ждать дешёвое окно перехода, м/с
        /// (2026-12-09). План, который встретится заметно раньше и стоит не больше чем на столько
        /// дороже, берётся вместо ожидания.
        /// </summary>
        public const double SoonerBudget = 50.0;

        /// <summary>
        /// Ради чего стоит платить: встреча раньше не меньше чем на столько секунд (6 часов). Меньше
        /// выигрыш - переплата не оправдана, и остаётся ближайшее окно.
        /// </summary>
        public const double SoonerGain = 21600.0;

        /// <summary>Доли радиуса цели для орбиты ожидания при выборе быстрого плана; каждая - и ниже, и выше.</summary>
        private static readonly double[] SoonerShares = { 0.02, 0.04, 0.07, 0.1 };

        /// <summary>Этапов в пробном прогоне плана при сравнении.</summary>
        private const int SoonerStages = 12;

        /// <summary>
        /// Быстрее, чем ждать окно перехода (2026-12-09, Duna: сближение показывало четыре дня ради
        /// пары десятков м/с). Окно по Гоману дёшево, но у почти одной орбиты фаза сходится через
        /// несколько суток, а раньше вариантов не рассматривалось: орбита ожидания включалась
        /// только когда окна не было совсем. Теперь для каждой орбиты ожидания из
        /// <see cref="SoonerShares"/> прогоняется весь план целиком и считается итог: сумма
        /// импульсов и время последнего узла. Берётся та, что встречается раньше всех, если она
        /// раньше обычного плана не меньше чем на <see cref="SoonerGain"/> и дороже не больше чем на
        /// <see cref="SoonerBudget"/>. Тогда план - первый узел орбиты ожидания, дальше решается
        /// как обычно. Не нашлось - план не тронут.
        /// </summary>
        private static void Sooner(RendezvousPlan plan, OrbitState vessel, OrbitState target, double mu, double now,
            double lowest, double standoff, double clearance, OrbitShape own, double targetAxis, TargetTransfer slow,
            double floor)
        {
            if (slow.ArrivalTime - now < SoonerGain)
            {
                return;
            }
            double slowCost, slowMeet;
            if (!Trial(vessel, target, mu, now, lowest, standoff, clearance, out slowCost, out slowMeet)
                || slowMeet - now < SoonerGain)
            {
                return;
            }

            double bestMeet = slowMeet - SoonerGain;
            NodePlan best = new NodePlan();
            bool found = false;
            foreach (double share in SoonerShares)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    double radius = targetAxis * (1.0 + side * share);
                    NodePlan first, second;
                    bool both;
                    if (radius < lowest
                        || Hohmann.ToAltitude(own, radius, now + Lead, out first, out second, out both) != PlanTrouble.None
                        || !Clears(first, vessel, mu, floor))
                    {
                        continue;
                    }
                    Vec3 r, v;
                    vessel(first.Time, out r, out v);
                    Vec3 after = v + first.DeltaV;
                    double epoch = first.Time;
                    OrbitState current = (double t, out Vec3 position, out Vec3 velocity) =>
                        Conic.Propagate(r, after, mu, t - epoch, out position, out velocity);
                    double cost, meet;
                    if (!Trial(current, target, mu, epoch + 1.0, lowest, standoff, clearance, out cost, out meet))
                    {
                        continue;
                    }
                    cost += first.DeltaV.Length;
                    if (cost <= slowCost + SoonerBudget && meet < bestMeet)
                    {
                        bestMeet = meet;
                        best = first;
                        found = true;
                    }
                }
            }
            if (found)
            {
                plan.Step = RendezvousStep.Phasing;
                plan.Node = best;
                plan.Meet = bestMeet;
            }
        }

        /// <summary>
        /// Пробный прогон плана без быстрых вариантов: сумма импульсов, м/с, и время последнего узла.
        /// Не дошёл до конца - <c>false</c>.
        /// </summary>
        private static bool Trial(OrbitState vessel, OrbitState target, double mu, double now, double lowest,
            double standoff, double clearance, out double cost, out double meet)
        {
            cost = 0.0;
            meet = now;
            List<RendezvousPlan> stages = Stages(vessel, target, mu, now, lowest, standoff, SoonerStages, clearance,
                double.NaN, false);
            if (stages[stages.Count - 1].Step != RendezvousStep.Done)
            {
                return false;
            }
            for (int i = 0; i < stages.Count - 1; i++)
            {
                cost += stages[i].Node.DeltaV.Length;
                meet = stages[i].Node.Time;
            }
            return true;
        }

        /// <summary>
        /// Радиус орбиты ожидания, когда цель почти на той же орбите и фаза до
        /// перехода не сходится: на 10 % ниже цели - аппарат обгоняет её, - а
        /// если ниже <paramref name="lowest"/> нельзя, на 10 % выше - цель
        /// обгоняет аппарат. Встреча - через несколько витков.
        /// </summary>
        public static double PhasingRadius(double targetRadius, double lowest)
        {
            double low = targetRadius * (1.0 - PhasingShare);
            return low >= lowest ? low : targetRadius * (1.0 + PhasingShare);
        }

        private static double Distance(OrbitState a, OrbitState b, double time)
        {
            Vec3 ra, va, rb, vb;
            a(time, out ra, out va);
            b(time, out rb, out vb);
            return (ra - rb).Length;
        }
    }
}
