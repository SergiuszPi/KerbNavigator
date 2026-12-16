using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>По чему посчитан межпланетный участок маршрута.</summary>
    public enum LegSource
    {
        /// <summary>Окно ещё ищется - пока числа карты Δv.</summary>
        Pending,

        /// <summary>Окна нет - числа карты Δv.</summary>
        NoWindow,

        /// <summary>По окну запуска.</summary>
        Window,
    }

    /// <summary>Участок маршрута по окну: между какими планетами или спутниками одной планеты и по какому окну.</summary>
    public sealed class WindowLeg
    {
        public string FromId { get; internal set; }
        public string ToId { get; internal set; }
        public bool IsReturn { get; internal set; }

        /// <summary>
        /// Отлёт не раньше: у первого участка - «сейчас», то есть ближайшее
        /// окно; у следующих - прилёт по предыдущему окну.
        /// </summary>
        public double NotBefore { get; internal set; }

        /// <summary>Первый межпланетный участок маршрута - по ближайшему окну.</summary>
        public bool First { get; internal set; }

        public LegSource Source { get; internal set; }

        /// <summary>Окно участка, если <see cref="Source"/> - <see cref="LegSource.Window"/>.</summary>
        public LaunchWindow Window { get; internal set; }
    }

    /// <summary>
    /// Окно перелёта между планетами или спутниками одной планеты <paramref name="fromId"/> → <paramref name="toId"/>
    /// с отлётом не раньше <paramref name="notBefore"/>. <c>false</c> - окно ещё
    /// ищется; <c>true</c> и <c>null</c> - окна нет.
    /// </summary>
    public delegate bool WindowLookup(string fromId, string toId, double notBefore, out LaunchWindow window);

    /// <summary>
    /// Перелёт между планетами - по окну запуска (решено 2026-10-26).
    /// <para>
    /// Так же считается прямой перелёт между спутниками одной планеты (Муна → Минмус, Лейт → Тило):
    /// окна для этих пар уже искал Kerb Window Finder, а маршрут брал число карты Δv (2026-12-16).
    /// </para>
    /// <para>
    /// Карта Δv делит отлёт к другой планете на два шага: «отлётный манёвр»
    /// до края сферы влияния и «межпланетный перелёт» от него. На деле это один
    /// импульс у низкой орбиты, и цена его зависит от даты. Здесь эти шаги
    /// сливаются в один - <see cref="ManeuverKind.TransferBurn"/>, - а цены
    /// разгона и торможения берутся у окна запуска: старт с низкой круговой
    /// орбиты 0° (у Кербина 80 км), поворот плоскости - в разгоне, торможение
    /// - на низкую орбиту цели. Первое окно - ближайшее; у следующих участков
    /// (обратный путь, остановка у другой планеты) - первое после прилёта.
    /// </para>
    /// <para>
    /// Граф и поиск пути не меняются: они закреплены эталонными векторами
    /// сайта. Окно ещё ищется или его нет - шаги всё равно сливаются, цена
    /// разгона - сумма карты, торможение с коррекцией наклонения - как было.
    /// Так число и состав строк от окна не зависят, и прогресс полёта,
    /// привязанный к ним, не сбивается, когда окно досчиталось.
    /// </para>
    /// <para>
    /// Прямое ребро карты между планетами идёт с низкой орбиты на низкую, а
    /// большинство спутников связаны с вытянутой орбитой планеты. Прежде аппарат
    /// со спутника скруглялся перед таким ребром и разгонялся заново на всю цену
    /// окна: Айк → Дрес стоил 2 243 вместо 1 523, спутник Сарнуса переплачивал
    /// 2 × 1 540. То же на прилёте к спутнику. Теперь скругление и разгон с низкой
    /// на вытянутую входят в участок, как на пути через межпланетное пространство,
    /// и по окну цена от ветки карты не зависит (2026-11-04). Остановку на низкой
    /// орбите заказал игрок, она остаётся.
    /// </para>
    /// <para>
    /// Муна, Минмус и Карен связаны на карте сразу с низкой орбитой планеты. Прежде
    /// аппарат тормозил на неё и разгонялся заново: Муна → Мохо стоил 6 368 вместо
    /// 4 648. После ухода со спутника он и так проходит низкую высоту быстрее
    /// круговой скорости на цену перехода, поэтому разгон - окна минус этот переход,
    /// и строки захвата нет. На прилёте к такому спутнику так же (2026-11-04).
    /// </para>
    /// <para>
    /// Прямое ребро кончается у планеты с атмосферой, а галочка аэроторможения на
    /// цену не влияла: Дрес → Дюна стоил 727 + 881, хотя путь через межпланетное
    /// пространство тормозит атмосферой даром. Теперь и это ребро (2026-11-04).
    /// </para>
    /// </summary>
    public static class TransferWindows
    {
        /// <summary>Межпланетный участок в шагах маршрута.</summary>
        private sealed class Segment
        {
            /// <summary>Первый шаг отлёта у планеты <see cref="From"/>.</summary>
            public int Start;

            /// <summary>Первый и последний шаги самого перелёта: через узел межпланетного пространства или прямое ребро.</summary>
            public int CoreFirst;
            public int CoreLast;

            /// <summary>Последний шаг прибытия у планеты <see cref="To"/>.</summary>
            public int End;

            public string From;
            public string To;
            public bool Composite;

            /// <summary>Прямое ребро: скругление перед ним в участке, разгон - с вытянутой орбиты.</summary>
            public bool LeavesStretched;

            /// <summary>Прямое ребро: разгон с низкой на вытянутую после него в участке, торможение - на вытянутую.</summary>
            public bool ArrivesStretched;

            /// <summary>Спутник связан с низкой орбитой планеты: захват у планеты в участке, разгон меньше на цену перехода.</summary>
            public bool LeavesMoonTransfer;

            /// <summary>Спутник связан с низкой орбитой планеты: переход к нему в участке, торможение меньше на его цену.</summary>
            public bool ArrivesMoonTransfer;
        }

        /// <summary>
        /// Маршрут с межпланетными участками по окнам. <paramref name="legs"/>
        /// заполняется участками по порядку - для подписи под таблицей.
        /// </summary>
        public static Route Apply(Route route, Graph graph, double now, WindowLookup lookup, List<WindowLeg> legs)
        {
            legs.Clear();
            if (route == null || graph == null)
            {
                return route;
            }

            var edges = new Dictionary<string, Edge>();
            foreach (Edge e in graph.Edges)
            {
                edges[e.Id] = e;
            }

            IReadOnlyList<Step> steps = route.Steps;
            List<Segment> segments = FindSegments(steps, graph, edges, route.LegStarts);
            if (segments.Count == 0)
            {
                return route;
            }

            var result = new List<Step>(steps.Count);
            var byWindow = new bool[steps.Count];
            double notBefore = now;
            bool pending = false;
            bool unknownArrival = false;
            int next = 0;

            foreach (Segment seg in segments)
            {
                for (; next < seg.Start; next++)
                {
                    result.Add(steps[next]);
                }

                bool isReturn = steps[seg.CoreFirst].IsReturn;
                var leg = new WindowLeg
                {
                    FromId = seg.From,
                    ToId = seg.To,
                    IsReturn = isReturn,
                    NotBefore = notBefore,
                    First = legs.Count == 0,
                };
                legs.Add(leg);

                // Окна следующих участков ищутся от прилёта по предыдущему:
                // пока он не известен, ждут и они.
                LaunchWindow window = null;
                if (pending)
                {
                    leg.Source = LegSource.Pending;
                }
                else if (unknownArrival)
                {
                    leg.Source = LegSource.NoWindow;
                }
                else if (!lookup(seg.From, seg.To, notBefore, out window))
                {
                    leg.Source = LegSource.Pending;
                    pending = true;
                }
                else if (window == null)
                {
                    leg.Source = LegSource.NoWindow;
                    unknownArrival = true;
                }
                else
                {
                    leg.Source = LegSource.Window;
                    leg.Window = window;
                    notBefore = Math.Max(window.Departure, notBefore) + window.FlightTime;
                }

                AppendSegment(result, steps, seg, graph, leg.Source == LegSource.Window ? window : null,
                    route.Options != null && route.Options.Aerobraking);
                if (leg.Source == LegSource.Window)
                {
                    for (int i = seg.Start; i <= seg.End; i++)
                    {
                        byWindow[i] = true;
                    }
                }
                next = seg.End + 1;
            }

            for (; next < steps.Count; next++)
            {
                result.Add(steps[next]);
            }

            // Пометка «оценка приближённая» - про карту Δv: про межпланетный
            // перелёт минуя домашнюю планету и про составные рёбра. Посчитанное
            // по окну к ней не относится.
            bool approximate = false;
            if (route.Approximate)
            {
                for (int i = 0; i < steps.Count && !approximate; i++)
                {
                    Edge edge;
                    approximate = !byWindow[i]
                        && (TouchesHub(steps[i])
                            || edges.TryGetValue(steps[i].EdgeId ?? string.Empty, out edge) && edge.Approximate);
                }
            }

            return new Route(route.From, route.To, result, approximate, route.Options);
        }

        /// <summary>
        /// Цена пары «откуда - куда» считается маршрутом карты, а не прямо окном:
        /// окно задают планеты, а «откуда» или «куда» - их спутник. Цена самого
        /// окна в этом случае - от низкой орбиты планеты до низкой орбиты планеты
        /// (2026-10-30 для формы, 2026-11-04 и для строк списка).
        /// </summary>
        public static bool NeedsChain(TransferRoute pair, string originId, string targetId)
        {
            return pair != null && pair.Kind == RouteKind.Transfer
                && (pair.From.Id != originId || pair.To.Id != targetId);
        }

        /// <summary>
        /// Маршрут пары по карте Δv с низкой орбиты на низкую, без аэроторможения и
        /// обратного пути - как у планировщика без галочек. От окна не зависит.
        /// Имена - как у игры: у Kerb Path Finder те же, в нижнем регистре.
        /// <c>null</c> - на карте нет такого пути.
        /// </summary>
        public static Route ChainRoute(Graph graph, string originId, string targetId)
        {
            if (graph == null || originId == null || targetId == null)
            {
                return null;
            }

            return RouteFinder.Find(graph,
                new[]
                {
                    new NodeId(originId.ToLowerInvariant(), NodeKind.Low),
                    new NodeId(targetId.ToLowerInvariant(), NodeKind.Low),
                },
                new RouteOptions { Aerobraking = false, ReturnTrip = false });
        }

        /// <summary>
        /// Маршрут <see cref="ChainRoute"/> с перелётом между планетами по окну
        /// <paramref name="window"/>: у строки списка и «Всего» формы - ближайшее, у
        /// «Следующего окна» - следующее. От «сейчас» цена не зависит, поэтому её
        /// можно хранить, пока окно то же. <c>null</c> - маршрута нет или в нём не
        /// один участок по этому окну: цены от спутника нет.
        /// </summary>
        public static Route ByWindow(Route chain, Graph graph, TransferRoute pair, LaunchWindow window)
        {
            if (chain == null || graph == null || window == null || pair == null || pair.Kind != RouteKind.Transfer)
            {
                return null;
            }

            string from = pair.From.Id.ToLowerInvariant();
            string to = pair.To.Id.ToLowerInvariant();
            var legs = new List<WindowLeg>();
            Route priced = Apply(chain, graph, window.Departure,
                (string legFrom, string legTo, double notBefore, out LaunchWindow found) =>
                {
                    found = legFrom == from && legTo == to ? window : null;
                    return true;
                },
                legs);
            return legs.Count == 1 && legs[0].Source == LegSource.Window ? priced : null;
        }

        // -------------------------------------------------------------------
        // Поиск участков
        // -------------------------------------------------------------------

        private static List<Segment> FindSegments(IReadOnlyList<Step> steps, Graph graph,
            Dictionary<string, Edge> edges, List<int> legStarts)
        {
            var found = new List<Segment>();
            IBodySet bodies = graph.Bodies;
            string home = bodies.Home != null ? bodies.Home.Id : null;

            for (int k = 0; k < steps.Count; k++)
            {
                Step s = steps[k];
                var seg = new Segment { Start = k, CoreFirst = k, CoreLast = k };

                if (s.To.HasValue && s.To.Value.IsTransferHub && s.From.HasValue)
                {
                    // Из сферы влияния планеты в межпланетное пространство.
                    seg.From = s.From.Value.BodyId;
                    Step after = k + 1 < steps.Count ? steps[k + 1] : null;
                    if (after != null && after.IsReturn == s.IsReturn
                        && after.From.HasValue && after.From.Value.IsTransferHub && after.To.HasValue)
                    {
                        seg.CoreLast = k + 1;
                        seg.To = after.To.Value.BodyId;
                    }
                    else
                    {
                        // Ребро «край сферы влияния дома - хаб» нулевое и в шаги не попадает.
                        seg.To = home;
                    }
                }
                else if (s.From.HasValue && s.From.Value.IsTransferHub && s.To.HasValue)
                {
                    seg.From = home;
                    seg.To = s.To.Value.BodyId;
                }
                else if (s.Kind == ManeuverKind.Ejection && !s.From.HasValue && !s.To.HasValue)
                {
                    // Прямое ребро между планетами, минуя дом: отлёт, коррекция, захват.
                    Edge edge;
                    if (s.EdgeId != null && edges.TryGetValue(s.EdgeId, out edge) && edge.Composite)
                    {
                        seg.Composite = true;
                        seg.From = s.BodyId;
                        seg.To = edge.A.BodyId == s.BodyId ? edge.B.BodyId : edge.A.BodyId;
                    }
                }

                // Спутники одной планеты - только прямым ребром: своё окно есть и у них (2026-12-16).
                if (seg.From == null || seg.To == null || seg.From == seg.To
                    || !(IsPlanet(bodies, seg.From) && IsPlanet(bodies, seg.To)
                         || seg.Composite && AreMoonSiblings(bodies, seg.From, seg.To) && !PassingBy(steps, k, legStarts)))
                {
                    continue;
                }

                int previousEnd = found.Count > 0 ? found[found.Count - 1].End : -1;
                if (!seg.Composite)
                {
                    while (seg.Start - 1 > previousEnd && IsDeparture(steps[seg.Start - 1], seg.From, s.IsReturn))
                    {
                        seg.Start--;
                    }
                }
                else if (seg.Start - 1 > previousEnd && !legStarts.Contains(seg.Start)
                         && IsOrbitChange(steps[seg.Start - 1], ManeuverKind.Circularize, seg.From,
                             NodeKind.Elliptical, NodeKind.Low, s.IsReturn))
                {
                    seg.Start--;
                    seg.LeavesStretched = true;
                }

                if (seg.Start - 1 > previousEnd && !legStarts.Contains(seg.Start)
                    && IsMoonDescent(steps[seg.Start - 1], seg.From, s.IsReturn))
                {
                    seg.Start--;
                    seg.LeavesMoonTransfer = true;
                }

                seg.End = seg.CoreLast;
                while (seg.End + 1 < steps.Count
                       && IsArrival(steps[seg.End + 1], seg, steps[seg.CoreLast]))
                {
                    seg.End++;
                    NodeId? reached = steps[seg.End].To;
                    if (reached.HasValue && reached.Value.Kind == NodeKind.Low)
                    {
                        break;
                    }
                }

                if (seg.Composite && seg.End + 1 < steps.Count && !legStarts.Contains(seg.End + 1)
                    && IsOrbitChange(steps[seg.End + 1], ManeuverKind.Ejection, seg.To,
                        NodeKind.Low, NodeKind.Elliptical, s.IsReturn))
                {
                    seg.End++;
                    seg.ArrivesStretched = true;
                }
                else if (seg.End + 1 < steps.Count && !legStarts.Contains(seg.End + 1)
                         && IsMoonAscent(steps[seg.End + 1], seg.To, s.IsReturn)
                         && OneBraking(steps, seg))
                {
                    seg.End++;
                    seg.ArrivesMoonTransfer = true;
                }

                found.Add(seg);
                k = seg.End;
            }
            return found;
        }

        /// <summary>Захват со спутника сразу на низкую орбиту планеты: Муна → низкая Кербина.</summary>
        private static bool IsMoonDescent(Step step, string planet, bool isReturn)
        {
            return step.IsReturn == isReturn && step.Kind == ManeuverKind.Capture
                && step.From.HasValue && step.To.HasValue
                && step.From.Value.BodyId != planet && step.From.Value.Kind == NodeKind.Intercept
                && step.To.Value.BodyId == planet && step.To.Value.Kind == NodeKind.Low;
        }

        /// <summary>Переход с низкой орбиты планеты сразу к спутнику: низкая Кербина → Муна.</summary>
        private static bool IsMoonAscent(Step step, string planet, bool isReturn)
        {
            return step.IsReturn == isReturn && step.Kind == ManeuverKind.Ejection
                && step.From.HasValue && step.To.HasValue
                && step.From.Value.BodyId == planet && step.From.Value.Kind == NodeKind.Low
                && step.To.Value.BodyId != planet && step.To.Value.Kind == NodeKind.Intercept;
        }

        /// <summary>
        /// Торможение у цели одной строкой - только её и можно уменьшить на цену перехода к
        /// спутнику. У Кербина это скругление, у безатмосферной планеты - захват.
        /// </summary>
        private static bool OneBraking(IReadOnlyList<Step> steps, Segment seg)
        {
            int braking = 0;
            for (int i = seg.CoreLast + 1; i <= seg.End; i++)
            {
                if (IsBraking(steps[i]))
                {
                    braking++;
                }
            }
            return braking == 1;
        }

        private static bool IsBraking(Step step)
        {
            return step.Kind == ManeuverKind.Capture || step.Kind == ManeuverKind.Circularize;
        }

        /// <summary>Переход между двумя орбитами одной планеты в ту же сторону маршрута.</summary>
        private static bool IsOrbitChange(Step step, ManeuverKind kind, string planet, NodeKind from, NodeKind to,
            bool isReturn)
        {
            return step.IsReturn == isReturn && step.Kind == kind
                && step.From.HasValue && step.To.HasValue
                && step.From.Value.BodyId == planet && step.To.Value.BodyId == planet
                && step.From.Value.Kind == from && step.To.Value.Kind == to;
        }

        /// <summary>Разгон у планеты отлёта: с низкой или эллиптической орбиты наружу.</summary>
        private static bool IsDeparture(Step step, string planet, bool isReturn)
        {
            return step.IsReturn == isReturn
                && step.Kind == ManeuverKind.Ejection
                && step.From.HasValue && step.To.HasValue
                && step.From.Value.BodyId == planet && step.To.Value.BodyId == planet
                && (step.From.Value.Kind == NodeKind.Low || step.From.Value.Kind == NodeKind.Elliptical)
                && (step.To.Value.Kind == NodeKind.Elliptical || step.To.Value.Kind == NodeKind.Intercept);
        }

        /// <summary>Прибытие к планете цели: коррекция наклонения, захват, скругление.</summary>
        private static bool IsArrival(Step step, Segment seg, Step core)
        {
            if (step.IsReturn != core.IsReturn)
            {
                return false;
            }

            if (seg.Composite)
            {
                return step.EdgeId == core.EdgeId
                    && (step.Kind == ManeuverKind.PlaneChange || step.Kind == ManeuverKind.Capture);
            }

            if (step.Kind == ManeuverKind.PlaneChange)
            {
                return step.BodyId == seg.To && step.EdgeId == core.EdgeId;
            }
            if (!step.From.HasValue || !step.To.HasValue
                || step.From.Value.BodyId != seg.To || step.To.Value.BodyId != seg.To)
            {
                return false;
            }
            return step.Kind == ManeuverKind.Capture && step.From.Value.Kind == NodeKind.Intercept
                || step.Kind == ManeuverKind.Circularize && step.From.Value.Kind == NodeKind.Elliptical;
        }

        private static bool IsPlanet(IBodySet bodies, string id)
        {
            IBodyData body = bodies.ById(id);
            return body != null && bodies.Root != null && body.ParentId == bodies.Root.Id;
        }

        private static bool AreMoonSiblings(IBodySet bodies, string from, string to)
        {
            IBodyData a = bodies.ById(from);
            IBodyData b = bodies.ById(to);
            return a != null && b != null && bodies.Root != null
                && a.ParentId == b.ParentId && a.ParentId != bodies.Root.Id;
        }

        /// <summary>
        /// Карта сама садит аппарат на низкую орбиту спутника по пути и тут же уводит дальше (Мохо → Боп идёт
        /// через Пол). Это не перелёт, заказанный игроком, и своего окна у него нет: числа остаются картой.
        /// </summary>
        private static bool PassingBy(IReadOnlyList<Step> steps, int k, List<int> legStarts)
        {
            return k > 0 && !legStarts.Contains(k)
                && steps[k - 1].Kind == ManeuverKind.Capture && steps[k - 1].BodyId == steps[k].BodyId
                && steps[k - 1].IsReturn == steps[k].IsReturn;
        }

        private static bool TouchesHub(Step step)
        {
            return step.From.HasValue && step.From.Value.IsTransferHub
                || step.To.HasValue && step.To.Value.IsTransferHub;
        }

        // -------------------------------------------------------------------
        // Сборка
        // -------------------------------------------------------------------

        /// <summary>
        /// Участок в итоговый маршрут: одна строка разгона вместо шагов отлёта
        /// и перелёта, затем прибытие. По окну - цены окна, без окна - карты.
        /// </summary>
        private static void AppendSegment(List<Step> result, IReadOnlyList<Step> steps, Segment seg,
            Graph graph, LaunchWindow window, bool aerobraking)
        {
            Step core = steps[seg.CoreLast];
            bool isReturn = core.IsReturn;

            // Откуда разгон: с низкой орбиты - как у окна; с вытянутой (корабль пришёл
            // со спутника) - без её доли, она уже оплачена. У Муны вытянутая своя, с
            // апоцентром у орбиты Муны, и её доля - цена перехода.
            bool merged = seg.LeavesStretched || seg.LeavesMoonTransfer;
            NodeId? start;
            if (seg.LeavesMoonTransfer)
            {
                start = new NodeId(seg.From, NodeKind.Elliptical);
            }
            else
            {
                start = seg.Composite && !seg.LeavesStretched ? (NodeId?)null : steps[seg.Start].From;
            }
            double aboard = seg.LeavesMoonTransfer ? Unbraked(steps[seg.Start]) : LowToElliptical(graph, seg.From);

            double burn;
            if (window != null)
            {
                bool fromLow = seg.Composite && !merged || start.HasValue && start.Value.Kind == NodeKind.Low;
                burn = Math.Max(0.0, window.DepartureDv - (fromLow ? 0.0 : aboard));
            }
            else
            {
                // Без окна - числа карты, и уже оплаченная доля вычитается так же, как из
                // окна. Слитый шаг сам в сумму не идёт: скругления и захвата больше нет.
                burn = 0.0;
                for (int i = merged ? seg.Start + 1 : seg.Start; i <= seg.CoreLast; i++)
                {
                    burn += steps[i].Dv;
                }
                if (merged)
                {
                    burn = Math.Max(0.0, burn - aboard);
                }
            }

            PayMoonCapture(result, start, seg.From);
            result.Add(new Step(ManeuverKind.TransferBurn, core.EdgeId, seg.From, burn, burn,
                false, isReturn, 0.0, start, seg.Composite ? null : core.To));

            // Торможение не до низкой орбиты: последний шаг участка - разгон с неё -
            // больше не нужен, а его доля вычитается. Куда приходит аппарат: на вытянутую
            // орбиту планеты или сразу на переход к спутнику, как и шагом раньше.
            bool early = seg.ArrivesStretched || seg.ArrivesMoonTransfer;
            double spared = seg.ArrivesMoonTransfer ? Unbraked(steps[seg.End]) : LowToElliptical(graph, seg.To);
            NodeId? earlyTo = seg.ArrivesMoonTransfer ? steps[seg.End].To : new NodeId(seg.To, NodeKind.Elliptical);
            bool byAir = seg.Composite && aerobraking && HasAtmosphere(graph, seg.To);

            if (window == null)
            {
                for (int i = seg.CoreLast + 1; i <= seg.End; i++)
                {
                    Step s = steps[i];
                    if (early && i == seg.End)
                    {
                        continue;
                    }
                    if (!IsBraking(s) || !early && !byAir)
                    {
                        result.Add(s);
                        continue;
                    }
                    double dv = Math.Max(0.0, Unbraked(s) - (early ? spared : 0.0));
                    result.Add(Braking(s, seg, dv, s.Aerobraked || byAir, early ? earlyTo : s.To, isReturn));
                }
                return;
            }

            // Торможение окна - на низкую орбиту. Кончается участок на
            // эллиптической (дальше к спутнику) - без её доли. Скругление,
            // если оно отдельной строкой, остаётся по карте, захват - остаток.
            NodeId? reached = core.To;
            double circularize = 0.0;
            int capture = -1;
            for (int i = seg.CoreLast + 1; i <= seg.End; i++)
            {
                Step s = steps[i];
                if (s.To.HasValue)
                {
                    reached = s.To;
                }
                if (s.Kind == ManeuverKind.Circularize)
                {
                    circularize += Unbraked(s);
                }
                else if (s.Kind == ManeuverKind.Capture)
                {
                    capture = i;
                }
            }
            if (seg.Composite)
            {
                reached = new NodeId(seg.To, seg.ArrivesStretched ? NodeKind.Elliptical : NodeKind.Low);
            }

            double need = window.ArrivalDv;
            if (seg.ArrivesMoonTransfer)
            {
                need -= spared;
            }
            else if (reached.HasValue && reached.Value.Kind == NodeKind.Elliptical)
            {
                need -= LowToElliptical(graph, seg.To);
            }
            else if (!reached.HasValue || reached.Value.Kind != NodeKind.Low)
            {
                need = 0.0;
            }

            for (int i = seg.CoreLast + 1; i <= seg.End; i++)
            {
                Step s = steps[i];
                double dv;
                if (early && i == seg.End)
                {
                    // На низкую орбиту аппарат не выходил - и разгоняться с неё незачем.
                    continue;
                }
                if (s.Kind == ManeuverKind.PlaneChange)
                {
                    // Поворот плоскости уже в разгоне окна.
                    result.Add(new Step(ManeuverKind.PlaneChange, s.EdgeId, s.BodyId, 0.0, 0.0,
                        false, isReturn, 0.0, s.From, s.To));
                    continue;
                }
                if (i == capture)
                {
                    dv = Math.Max(0.0, need - circularize);
                }
                else if (capture < 0)
                {
                    // Захвата своей строкой нет - у дома край сферы влияния и
                    // есть межпланетное пространство: всё торможение здесь.
                    dv = Math.Max(0.0, need);
                }
                else
                {
                    dv = Unbraked(s);
                }

                result.Add(Braking(s, seg, dv, s.Aerobraked || byAir && IsBraking(s), early && IsBraking(s) ? earlyTo : s.To, isReturn));
            }
        }

        /// <summary>
        /// Шаг торможения с новой ценой. Перед переходом к спутнику это захват, даже если у Кербина
        /// он был скруглением: аппарат гасит гиперболу до вытянутой орбиты, а круговой не достигает.
        /// </summary>
        private static Step Braking(Step step, Segment seg, double dv, bool byAir, NodeId? to, bool isReturn)
        {
            ManeuverKind kind = seg.ArrivesMoonTransfer && IsBraking(step) ? ManeuverKind.Capture : step.Kind;
            return byAir
                ? new Step(kind, step.EdgeId, step.BodyId, 0.0, 0.0, true, isReturn, dv, step.From, to)
                : new Step(kind, step.EdgeId, step.BodyId, dv, dv, false, isReturn, 0.0, step.From, to);
        }

        private static bool HasAtmosphere(Graph graph, string bodyId)
        {
            IBodyData body = graph.Bodies.ById(bodyId);
            return body != null && body.HasAtmosphere();
        }

        /// <summary>
        /// Уход со спутника и разгон с вытянутой орбиты - один импульс по ходу в
        /// перицентре, и атмосфера его не заменит: она только гасит скорость. Поэтому
        /// захват со спутника на вытянутую орбиту планеты платный и с галочкой
        /// аэроторможения. Прежде он был бесплатным: Лейт → Кербин показывал 1 391 при
        /// настоящих 2 321, а Айк → Дрес с атмосферой вышел бы дешевле, чем это
        /// возможно (2026-11-04). Подход к планете по гиперболе - другое дело: там
        /// атмосфера и правда тормозит, и захват остаётся бесплатным.
        /// </summary>
        private static void PayMoonCapture(List<Step> result, NodeId? start, string planet)
        {
            if (!start.HasValue || start.Value.Kind != NodeKind.Elliptical || result.Count == 0)
            {
                return;
            }

            Step last = result[result.Count - 1];
            if (last.Kind == ManeuverKind.Capture && last.Aerobraked
                && last.From.HasValue && last.From.Value.BodyId != planet
                && last.To.HasValue && last.To.Value.BodyId == planet && last.To.Value.Kind == NodeKind.Elliptical)
            {
                double paid = last.DvBeforeAerobraking;
                result[result.Count - 1] = new Step(last.Kind, last.EdgeId, last.BodyId, paid, paid,
                    false, last.IsReturn, 0.0, last.From, last.To);
            }
        }

        /// <summary>Цена шага без аэроторможения.</summary>
        private static double Unbraked(Step step)
        {
            return step.Aerobraked ? step.DvBeforeAerobraking : step.Dv;
        }

        /// <summary>Низкая ↔ эллиптическая орбита планеты по карте; нет такого ребра - ноль.</summary>
        private static double LowToElliptical(Graph graph, string bodyId)
        {
            var low = new NodeId(bodyId, NodeKind.Low);
            foreach (Edge edge in graph.EdgesAt(low))
            {
                NodeId other = edge.OtherEnd(low);
                if (other.BodyId == bodyId && other.Kind == NodeKind.Elliptical)
                {
                    return edge.Dv;
                }
            }
            return 0.0;
        }
    }
}
