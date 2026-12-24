using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Быстрое окно пары: самый короткий перелёт не дороже <paramref name="limit"/> по мерке <paramref name="by"/>.
    /// <paramref name="economy"/> - дешёвое окно той же пары с того же момента. <c>false</c> - ещё ищется; <c>true</c> и
    /// <c>null</c> - заметно быстрее не долететь.
    /// </summary>
    public delegate bool FastLookup(string fromId, string toId, double notBefore, LaunchWindow economy, double limit,
        WindowCost by, out LaunchWindow window);

    /// <summary>
    /// Маршрут с переключателем «Лететь» (2026-12-23). Взлёты и посадки вычитаются из запаса, а доля остатка тратится
    /// на всё прочее: отлёт, захват, у спутника - ещё переход к нему и захват там. Поэтому предел самого окна - доля без
    /// этих прочих шагов: они от скорости перелёта не зависят. Какие взлёты и посадки в маршруте есть и сколько стоят,
    /// решили галочки: снятая посадка не вычитается, посадка об атмосферу стоит ноль.
    /// </summary>
    public sealed class RouteTravel
    {
        /// <summary>
        /// Сколько раз урезать дорогу туда, если обратно вышло дороже. Быстрый прилёт раньше, а обратное окно от него
        /// своё, и цена его заранее не известна.
        /// </summary>
        private const int Retries = 3;

        /// <summary>Маршрут выбранного режима.</summary>
        public Route Route { get; private set; }

        /// <summary>Его участки по окнам.</summary>
        public List<WindowLeg> Legs { get; private set; }

        /// <summary>Быстрые окна ещё ищутся: <see cref="Route"/> пока экономный.</summary>
        public bool Pending { get; private set; }

        /// <summary>Взлёты и посадки, что ещё впереди, с запасом на ошибки, м/с.</summary>
        public double Surface { get; private set; }

        /// <summary>Остаток запаса после них, м/с.</summary>
        public double Rest { get; private set; }

        /// <summary>Дорога туда и обратно экономно, без взлётов и посадок, с запасом на ошибки, м/с. Только то, что впереди.</summary>
        public double Out { get; private set; }
        public double Back { get; private set; }

        public TravelVerdict Verdict { get; private set; }
        public double Shortage { get; private set; }

        /// <summary>Сколько прибавить к цене экономного окна участка, м/с; ноль и меньше - лететь экономно.</summary>
        private double[] _limits;
        private WindowCost[] _by;

        /// <param name="route">Маршрут карты, без окон.</param>
        /// <param name="passed">Сколько шагов уже позади. Шаги считаются у маршрута с окнами.</param>
        /// <param name="priced">
        /// Уточнить цены готового маршрута, не меняя строк: отлёт со спутника вкладка считает планом, а не картой. Сам
        /// <see cref="Route"/> возвращается без уточнения.
        /// </param>
        public static RouteTravel Apply(Route route, Graph graph, double now, WindowLookup economy, FastLookup fast,
            TravelBudget budget, TravelMode mode, int passed, Func<Route, List<WindowLeg>, Route> priced = null)
        {
            var legs = new List<WindowLeg>();
            Route cheap = TransferWindows.Apply(route, graph, now, economy, legs);
            var made = new RouteTravel { Route = cheap, Legs = legs, Verdict = TravelVerdict.Chosen };
            if (mode == TravelMode.Economy || !budget.Known || cheap == null || legs.Count == 0)
            {
                return made;
            }
            // Без окна у любого участка цена дороги - прикидка по карте: делить по ней запас нельзя.
            foreach (WindowLeg leg in legs)
            {
                if (leg.Source != LegSource.Window)
                {
                    made.Pending = leg.Source == LegSource.Pending;
                    made.Verdict = TravelVerdict.NoFaster;
                    return made;
                }
            }

            made.Share(priced != null ? priced(cheap, legs) : cheap, graph.Bodies, budget, mode, passed);
            if (made.Verdict == TravelVerdict.TooFar)
            {
                return made;
            }

            double cut = 0.0;
            for (int attempt = 0; attempt <= Retries; attempt++)
            {
                bool any = false, pending = false;
                int index = -1;
                var fastLegs = new List<WindowLeg>();
                double less = cut;
                Route quick = TransferWindows.Apply(route, graph, now,
                    (string from, string to, double notBefore, out LaunchWindow window) =>
                    {
                        index++;
                        if (!economy(from, to, notBefore, out window))
                        {
                            pending = true;
                            return false;
                        }
                        double limit = index < made._limits.Length ? made._limits[index] : 0.0;
                        if (limit > 0.0 && !legs[index].IsReturn)
                        {
                            limit -= less;
                        }
                        if (window == null || limit <= 0.0)
                        {
                            return true;
                        }
                        LaunchWindow shorter;
                        if (!fast(from, to, notBefore, window, limit, made._by[index], out shorter))
                        {
                            pending = true;
                            return false;
                        }
                        if (TravelChoice.Faster(shorter, window))
                        {
                            window = shorter;
                            any = true;
                        }
                        return true;
                    }, fastLegs);
                if (pending)
                {
                    made.Pending = true;
                    return made;
                }
                if (!any)
                {
                    break;
                }

                double surface, there, back;
                bool outward;
                Sum(priced != null ? priced(quick, fastLegs) : quick, graph.Bodies, passed, out surface, out there, out back, out outward);
                double over = there + back - made.Rest;
                if (over <= 0.5)
                {
                    made.Route = quick;
                    made.Legs = fastLegs;
                    return made;
                }
                cut += over / (1.0 + DvMargin.Planets) + 1.0;
            }
            if (made.Verdict == TravelVerdict.Chosen)
            {
                made.Verdict = TravelVerdict.NoFaster;
            }
            return made;
        }

        private static void Sum(Route route, IBodySet bodies, int passed, out double surface, out double there, out double back, out bool outward)
        {
            surface = there = back = 0.0;
            outward = false;
            // С запасом на ошибки: сравнивается с запасом корабля целиком.
            double[] rates = DvMargin.Rates(route, bodies);
            for (int i = passed; i < route.Steps.Count; i++)
            {
                Step step = route.Steps[i];
                double dv = step.DvMax * (1.0 + rates[i]);
                if (step.Kind == ManeuverKind.Ascent || step.Kind == ManeuverKind.Descent)
                {
                    surface += dv;
                }
                else if (step.IsReturn)
                {
                    back += dv;
                }
                else
                {
                    there += dv;
                    outward = true;
                }
            }
        }

        /// <summary>Делит остаток между дорогой туда и обратно и переводит доли в пределы окон.</summary>
        private void Share(Route economy, IBodySet bodies, TravelBudget budget, TravelMode mode, int passed)
        {
            double surface, there, back;
            bool outward;
            Sum(economy, bodies, passed, out surface, out there, out back, out outward);
            Surface = surface;
            Out = there;
            Back = back;
            Rest = budget.Stock - surface;
            _limits = new double[Legs.Count];
            _by = new WindowCost[Legs.Count];

            double shortage;
            Verdict = TravelChoice.Check(Out + Back, Rest, Rest, out shortage);
            Shortage = shortage;
            if (Verdict == TravelVerdict.TooFar)
            {
                return;
            }

            // Обратно «На весь запас» - самой дешёвой дорогой, всё прочее - на дорогу туда. Дорога туда уже позади -
            // остаток и есть то, что берегли на возврат. И та, и другая не трогают того, без чего не обойтись другой.
            double half = TravelBudget.FastShare * Rest;
            // Без возврата беречь половину не для чего: «Премиум» - середина, как в «Окнах» (2026-12-24).
            bool roundTrip = Legs.Exists(leg => leg.IsReturn);
            double outLimit = mode == TravelMode.Full ? Rest - Back
                : roundTrip ? Math.Min(half, Rest - Back) : TravelBudget.Limit(mode, Out, Rest);
            double backLimit = !outward ? Rest : mode == TravelMode.Full ? 0.0 : Math.Min(half, Rest - Out);
            if (mode == TravelMode.Fast && roundTrip && outward && Out > half)
            {
                Verdict = TravelVerdict.NoReturn;
            }

            int legsOut = 0, legsBack = 0;
            foreach (WindowLeg leg in Legs)
            {
                if (leg.IsReturn)
                {
                    legsBack++;
                }
                else
                {
                    legsOut++;
                }
            }
            for (int k = 0; k < Legs.Count; k++)
            {
                WindowLeg leg = Legs[k];
                double spare = (leg.IsReturn ? (backLimit - Back) / legsBack : (outLimit - Out) / legsOut)
                    / (1.0 + DvMargin.Planets);
                if (spare <= 0.0 || !leg.IsReturn && !outward)
                {
                    continue;
                }
                _by[k] = PaysArrival(Route, Legs, k) ? WindowCost.Total : WindowCost.Ejection;
                _limits[k] = (_by[k] == WindowCost.Total ? leg.Window.Cost : leg.Window.DepartureDv) + spare;
            }
        }

        /// <summary>
        /// Платит ли маршрут за торможение участка: у цели с атмосферой и галочкой его гасит воздух, и весь предел идёт
        /// на разгон. По строкам самого маршрута после разгона этого участка.
        /// </summary>
        private static bool PaysArrival(Route route, List<WindowLeg> legs, int index)
        {
            int leg = -1;
            bool air = false;
            foreach (Step step in route.Steps)
            {
                if (step.Kind == ManeuverKind.TransferBurn)
                {
                    leg++;
                    continue;
                }
                if (leg != index || step.Kind == ManeuverKind.PlaneChange)
                {
                    continue;
                }
                // Только торможение сразу после разгона: на обратном пути с Айка есть ещё захват у Дюны, это уход со
                // спутника, и платный он всегда.
                if (step.Kind != ManeuverKind.Capture && step.Kind != ManeuverKind.Circularize
                    || step.BodyId != legs[index].ToId)
                {
                    break;
                }
                if (!step.Aerobraked)
                {
                    return true;
                }
                air = true;
            }
            return !air;
        }

        /// <summary>Цена взлёта с тела на низкую орбиту по карте Δv, м/с. Имя - как у игры. Нет поверхности - ноль.</summary>
        public static double Ascent(Graph graph, string bodyId)
        {
            Edge edge = Ground(graph, bodyId);
            return edge != null ? edge.Dv : 0.0;
        }

        /// <summary>
        /// Цена посадки с низкой орбиты, м/с, - как у маршрута с галочками по умолчанию: об атмосферу - даром, у тела без
        /// поверхности - ноль.
        /// </summary>
        public static double Landing(Graph graph, string bodyId)
        {
            Edge edge = Ground(graph, bodyId);
            return edge != null && !edge.AerobrakeableDown ? edge.Dv : 0.0;
        }

        private static Edge Ground(Graph graph, string bodyId)
        {
            if (graph == null || bodyId == null)
            {
                return null;
            }
            foreach (Edge edge in graph.EdgesAt(new NodeId(bodyId.ToLowerInvariant(), NodeKind.Surface)))
            {
                return edge;
            }
            return null;
        }
    }
}
