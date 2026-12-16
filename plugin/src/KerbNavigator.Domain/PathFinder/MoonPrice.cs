using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Цена перелёта со спутника по плану отлёта (<see cref="MoonDeparture"/>) вместо карты Δv
    /// (2026-12-16). Строка Kerb Window Finder была «окно с низкой орбиты планеты минус постоянная
    /// доля спутника», а узел ставился по плану: у Гилли план бывал дороже строки на 480 м/с, и
    /// топлива, взятого по строке, не хватало; у Лейта строка была завышена на тысячу. Карта не знает,
    /// где спутник в момент старта и как вытянута и наклонена его орбита.
    /// </summary>
    public static class MoonPrice
    {
        /// <summary>
        /// Маршрут <see cref="TransferWindows.ByWindow"/> с отлётом по плану: всё до разгона и сам разгон
        /// - это разгоны плана, захват у планеты - по настоящей скорости подлёта. Шаги дальше, к спутнику
        /// цели, - по карте, как были. <c>null</c> - в маршруте нет разгона или захвата у планеты.
        /// </summary>
        public static Route Apply(Route chain, MoonDeparturePlan plan, LaunchWindow window, string planet)
        {
            if (chain == null || plan == null || window == null || planet == null)
            {
                return null;
            }

            string body = planet.ToLowerInvariant();
            var steps = new List<Step>();
            bool captured = false;
            foreach (Step step in chain.Steps)
            {
                if (steps.Count == 0)
                {
                    if (step.Kind == ManeuverKind.TransferBurn)
                    {
                        steps.Add(With(step, plan.Departure, plan.Departure));
                    }
                    continue;
                }
                // У родной планеты торможение после перелёта карта зовёт скруглением.
                if (!captured && step.BodyId == body
                    && (step.Kind == ManeuverKind.Capture || step.Kind == ManeuverKind.Circularize))
                {
                    // Разницей, а не числом плана: у дальше летящего к спутнику из захвата по окну уже
                    // вычтена доля вытянутой орбиты.
                    double shift = plan.CaptureDv - window.ArrivalDv;
                    steps.Add(With(step, Math.Max(0.0, step.Dv + shift), Math.Max(0.0, step.DvMax + shift)));
                    captured = true;
                    continue;
                }
                steps.Add(step);
            }

            return captured
                ? new Route(chain.From, chain.To, steps, chain.Approximate, chain.Options)
                : null;
        }

        /// <summary>
        /// Где в маршруте Kerb Path Finder отлёты со спутника к другой планете, посчитанному по окнам
        /// (<see cref="TransferWindows.Apply"/>): в начале пути и на обратном. k-й «Разгон на перелёт» - участок
        /// <c>legs[k]</c>; участок без окна плана не получит.
        /// </summary>
        public static List<MoonStart> Starts(Route route, IReadOnlyList<WindowLeg> legs, IBodySet bodies)
        {
            var found = new List<MoonStart>();
            int leg = -1;
            int moon = -1;
            for (int i = 0; i < route.Steps.Count; i++)
            {
                Step step = route.Steps[i];
                if (step.Kind == ManeuverKind.TransferBurn)
                {
                    leg++;
                    if (moon >= 0 && leg < legs.Count && legs[leg].Source == LegSource.Window
                        && bodies.ById(route.Steps[moon].BodyId).ParentId == legs[leg].FromId)
                    {
                        found.Add(new MoonStart(legs[leg], route.Steps[moon].BodyId, moon, i));
                    }
                    moon = -1;
                }
                else if (step.Kind == ManeuverKind.Ejection && moon < 0)
                {
                    IBodyData body = bodies.ById(step.BodyId);
                    if (body != null && body.ParentId != null && bodies.Root != null && body.ParentId != bodies.Root.Id)
                    {
                        moon = i;
                    }
                }
            }
            return found;
        }

        /// <summary>
        /// Числа плана в тех же строках: первый разгон - в строке спутника, второй - в «Разгоне на перелёт», строки
        /// между ними обнуляются, захват у цели - по настоящей скорости подлёта. «Всего» выходит то же, что у
        /// <see cref="Apply"/>, а состав строк не меняется - к нему привязан прогресс полёта.
        /// </summary>
        public static Route InRows(Route route, MoonStart start, MoonDeparturePlan plan)
        {
            var steps = new List<Step>(route.Steps);
            for (int i = start.Moon; i <= start.Burn; i++)
            {
                double dv = i == start.Moon ? plan.DeltaV.Length : i == start.Burn ? plan.SecondDv : 0.0;
                if (steps[i].Kind != ManeuverKind.Ascent)
                {
                    steps[i] = With(steps[i], dv, dv);
                }
            }

            double shift = plan.CaptureDv - start.Leg.Window.ArrivalDv;
            for (int i = start.Burn + 1; i < steps.Count && steps[i].Kind != ManeuverKind.TransferBurn; i++)
            {
                Step step = steps[i];
                if (step.BodyId != start.Leg.ToId
                    || step.Kind != ManeuverKind.Capture && step.Kind != ManeuverKind.Circularize)
                {
                    continue;
                }
                steps[i] = step.Aerobraked
                    ? new Step(step.Kind, step.EdgeId, step.BodyId, step.Dv, step.DvMax, true, step.IsReturn,
                        Math.Max(0.0, step.DvBeforeAerobraking + shift), step.From, step.To)
                    : With(step, Math.Max(0.0, step.Dv + shift), Math.Max(0.0, step.DvMax + shift));
                break;
            }

            return new Route(route.From, route.To, steps, route.Approximate, route.Options, route.LegStarts);
        }

        private static Step With(Step step, double dv, double dvMax)
        {
            return new Step(step.Kind, step.EdgeId, step.BodyId, dv, dvMax, step.Aerobraked, step.IsReturn,
                step.DvBeforeAerobraking, step.From, step.To);
        }
    }

    /// <summary>Отлёт со спутника в маршруте: номера строк спутника и «Разгона на перелёт».</summary>
    public sealed class MoonStart
    {
        public MoonStart(WindowLeg leg, string moonId, int moon, int burn)
        {
            Leg = leg;
            MoonId = moonId;
            Moon = moon;
            Burn = burn;
        }

        public WindowLeg Leg { get; private set; }
        public string MoonId { get; private set; }
        public int Moon { get; private set; }
        public int Burn { get; private set; }
    }

    /// <summary>
    /// Планы отлёта для строк и подробностей окна. План стоит 3-33 мс, а строк со спутника
    /// с десяток, поэтому считается по одному за <see cref="Pump"/>, то есть за кадр. Ключ
    /// (<c>slot</c>) - пара и окно, подпись - орбита старта: сменилась орбита или прошёл момент
    /// узла - старый план остаётся на виду, пока не посчитан новый, иначе при разгоне и на
    /// ускорении времени цена мигала бы.
    /// </summary>
    public sealed class MoonPriceCache
    {
        /// <summary>Посчитанное пересчитывается не чаще, с настоящего времени: на ускорении момент узла проходит каждый кадр.</summary>
        public const double Again = 5.0;

        /// <summary>Плана не вышло - пробовать снова через столько.</summary>
        public const double Retry = 30.0;

        private const int Limit = 200;

        private sealed class Item
        {
            public string Signature;
            public Func<MoonDeparturePlan> Compute;
            public MoonDeparturePlan Plan;
            public bool Done;
            public bool Queued;
            public string DoneSignature;
            public double At;
            public double RealAt;
        }

        private readonly Dictionary<string, Item> _items = new Dictionary<string, Item>();
        private readonly Queue<Item> _queue = new Queue<Item>();

        /// <summary>Растёт с каждым посчитанным планом.</summary>
        public int Version { get; private set; }

        /// <summary>
        /// Что известно о плане, и встать в очередь, если его пора считать. <c>false</c> - ещё ни разу
        /// не посчитан; <c>true</c> с <c>null</c> - плана нет.
        /// </summary>
        public bool Find(string slot, string signature, double now, double real, Func<MoonDeparturePlan> compute,
            out MoonDeparturePlan plan)
        {
            Item item;
            if (!_items.TryGetValue(slot, out item))
            {
                if (_items.Count >= Limit)
                {
                    Clear();
                }
                item = new Item();
                _items[slot] = item;
            }

            item.Signature = signature;
            item.Compute = compute;
            if (!item.Queued && Due(item, now, real))
            {
                item.Queued = true;
                _queue.Enqueue(item);
            }
            plan = item.Plan;
            return item.Done;
        }

        private static bool Due(Item item, double now, double real)
        {
            if (!item.Done)
            {
                return true;
            }
            bool stale = item.DoneSignature != item.Signature
                         || now < item.At
                         || item.Plan != null && item.Plan.BurnTime < now + 60.0;
            double since = real - item.RealAt;
            return stale && since >= Again || item.Plan == null && since >= Retry;
        }

        /// <summary>Посчитать один план из очереди.</summary>
        public void Pump(double now, double real)
        {
            if (_queue.Count == 0)
            {
                return;
            }

            Item item = _queue.Dequeue();
            item.Queued = false;
            item.DoneSignature = item.Signature;
            item.At = now;
            item.RealAt = real;
            item.Done = true;
            item.Plan = item.Compute();
            Version++;
        }

        public void Clear()
        {
            _items.Clear();
            _queue.Clear();
        }
    }
}
