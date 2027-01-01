using KerbNavigator.Domain.PathFinder;
using KerbNavigator.PathFinder.Game;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Launch;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Узел разгона в окно - на орбите текущего аппарата (кнопка «Построить
    /// манёвр», 2026-10-26, у Kerb Window Finder; с 2026-10-29 - «Построить
    /// узел» перехода к другой планете у Kerb Maneuvers). Окно ищется по
    /// идеальной стартовой орбите 0°; узел считается от настоящей орбиты
    /// аппарата: импульс и поворот плоскости - какие нужны с неё
    /// (<see cref="Ejection"/>).
    /// <para>
    /// Все векторы - в осях орбит игры (<c>Orbit.getRelativePositionAtUT</c>,
    /// <c>getOrbitalVelocityAtUT</c>): они общие у планет и аппарата, а
    /// проекции на оси узла от поворота осей не зависят. Оси узла - как у
    /// самой игры: x наружу, y по нормали, z по ходу (сверено инспектором по
    /// <c>PatchedConicSolver.CheckNextManeuver</c> и ручкам редактора узла).
    /// </para>
    /// <para>
    /// Дата отлёта - лучший момент окна; прошёл - ближайший виток, и время в
    /// пути пересчитывается под него. Прибытие держится, а момент отлёта
    /// дважды уточняется по найденному витку: скорость на бесконечности
    /// зависит от даты.
    /// </para>
    /// <para>
    /// С 2026-10-27 узел нацелен по коническим сечениям, как их рисует карта, и
    /// обходит сферы спутников тела отлёта (<see cref="Ejection.Aim"/>): узел
    /// по одной v∞ промахивался мимо Плоцка на 84 млн км, а путь задевал Муну.
    /// Разгон узел считает мгновенным, как и игра: долгий разгон уводит с узла.
    /// </para>
    /// </summary>
    internal static class ManeuverBuilder
    {
        /// <summary>
        /// Узел - не раньше чем через 10 минут: развернуть аппарат, а долгий
        /// разгон начинают за половину его длительности до узла.
        /// </summary>
        private const double Lead = 600.0;

        /// <summary>
        /// Почему узел сейчас не построить - ключ строки; <paramref name="bodyId"/>
        /// - тело для подстановки. <c>null</c> - строить можно.
        /// </summary>
        public static string Blocker(TransferRoute route, out string bodyId)
        {
            bodyId = route != null && route.From != null ? route.From.Id : null;
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "buildFlight";
            }
            if (!FlightPlanningUnlocked || vessel.patchedConicSolver == null)
            {
                return "buildLocked";
            }
            bool atMoon = AtMoon(vessel, route);
            if (vessel.mainBody == null || route == null || route.From == null
                || (vessel.mainBody.bodyName != route.From.Id && !atMoon))
            {
                return "buildBody";
            }
            if (atMoon)
            {
                bodyId = vessel.mainBody.bodyName;
            }
            if (vessel.situation != Vessel.Situations.ORBITING || vessel.orbit == null
                || vessel.orbit.eccentricity >= 1.0)
            {
                // Аппарат уходит из сферы спутника. Что это значит - ждать второй узел или ничего, -
                // знает план (MoonForm): здесь его нет, а один выполненный узел с виду такой же.
                return atMoon && vessel.orbit != null && Leaving(vessel.orbit, vessel.mainBody) ? "buildLeaving" : "buildOrbit";
            }
            if (vessel.patchedConicSolver.maneuverNodes.Count > 0)
            {
                return "buildNodes";
            }
            return null;
        }

        /// <summary>
        /// Поставить узлы отлёта в окно: один или цепочку (<see cref="Build(TransferRoute, double, double, out KickChain, double, WindowCost)"/>).
        /// <c>null</c> - поставлены, иначе ключ строки ошибки. Предусловия -
        /// <see cref="Blocker"/>; вызывать из Update.
        /// </summary>
        public static string Build(TransferRoute route, LaunchWindow window, out KickChain chain)
        {
            double earliest = Planetarium.GetUniversalTime() + Lead;
            double departure = Math.Max(window.Departure, earliest);
            double arrival = departure + (departure > window.Departure
                ? WindowFinder.FlightTimeAt(LaunchScan.Leg(route), departure, window.Limit, window.LimitBy)
                : window.FlightTime);
            return Build(route, departure, arrival, out chain, window.Limit, window.LimitBy);
        }

        /// <summary>
        /// Поставить узлы отлёта к сроку <paramref name="departure"/> с прибытием
        /// <paramref name="arrival"/>. Разгон долгий и цепочка дешевле - цепочка
        /// (2026-10-30, <see cref="Kicks.Plan"/>): разгоны в перицентре, поворот
        /// плоскости в апоцентре, отлёт; иначе один узел, как прежде. Ступени -
        /// по расчёту игры, как у исполнителя; апоцентр - ниже сфер спутников
        /// (<see cref="ApoapsisLimit"/>). Вкладка зовёт это и после каждого
        /// разгона цепочки - перенацелить её по фактической орбите.
        /// <paramref name="limit"/> и <paramref name="by"/> - предел быстрого окна (<see cref="LaunchWindow.Limit"/>):
        /// отлёт сдвинется, и прилёт под него - снова самый ранний за эту цену, а не самый дешёвый (2026-12-23).
        /// </summary>
        public static string Build(TransferRoute route, double departure, double arrival, out KickChain chain,
            double limit, WindowCost by)
        {
            chain = null;

            Vessel vessel = FlightGlobals.ActiveVessel;
            CelestialBody from = FlightGlobals.GetBodyByName(route.From.Id);
            CelestialBody to = FlightGlobals.GetBodyByName(route.To.Id);
            if (vessel == null || from == null || to == null || from.referenceBody == null)
            {
                return "buildFailed";
            }

            double now = Planetarium.GetUniversalTime();
            double earliest = now + Lead;
            departure = Math.Max(departure, earliest);

            var leg = new EjectionLeg
            {
                Parking = StateOf(vessel.orbit),
                ParkingPeriod = vessel.orbit.period,
                FromMu = from.gravParameter,
                FromSphere = from.sphereOfInfluence,
                From = StateOf(from.orbit),
                To = StateOf(to.orbit),
                ToMu = to.gravParameter,
                ToPeriapsis = route.To.LowOrbitRadius,
                CenterMu = from.referenceBody.gravParameter,
                Satellites = Satellites(from),
            };

            // Цепочка улетает позже просимого на свои витки: под этот отлёт подбирается и прилёт (2026-12-09).
            TransferLeg flight = LaunchScan.Leg(route);
            Func<double, double> arrivalAt = null;
            if (flight != null)
            {
                arrivalAt = leaves => leaves + WindowFinder.FlightTimeAt(flight, leaves, limit, by);
            }

            EjectionTrouble trouble;
            chain = Kicks.Plan(leg, departure, arrival, earliest, ManeuverExecutor.Stages(vessel), ApoapsisLimit(from),
                arrivalAt, out trouble);
            if (chain == null)
            {
                return trouble == EjectionTrouble.Plane ? "buildPlane" : "buildFailed";
            }
            NodePlanner.Place(vessel, chain.Nodes);
            foreach (NodePlan node in chain.Nodes)
            {
                NodeNotes.Add(vessel, node.Time, "nodeDeparture", route.To.Id);
            }

            EjectionPlan plan = chain.Ejection;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] узел {0} → {1}: Δv {2:0.0} м/с, наведение {3} (промах {4:0.0} км, поправка к прикидке {5:0.0} м/с){6}{7}{8}",
                route.From.Id, route.To.Id, plan.DeltaV.Length, plan.Aimed ? "сошлось" : "не сошлось",
                plan.Miss / 1000.0, plan.Refinement,
                plan.Avoided != null ? string.Format(CultureInfo.InvariantCulture,
                    ", перенесён на {0:0} с из-за {1}", plan.Shift, plan.Avoided) : "",
                plan.Crossed != null ? ", путь через сферу " + plan.Crossed : "",
                chain.IsChain ? string.Format(CultureInfo.InvariantCulture,
                    "; цепочка: разгонов {0} по {1:0.0} м/с, поворот плоскости {2}, апоцентр {3:0} км, всего {4:0} м/с (с потерями {5:0}), одним узлом {6:0} (с потерями {7:0}), отлёт через {8:0.0} ч",
                    chain.Kicks, chain.Kicks > 0 ? chain.Nodes[0].DeltaV.Length : 0.0,
                    chain.Plane ? chain.Nodes[chain.Kicks].DeltaV.Length.ToString("0.0", CultureInfo.InvariantCulture) + " м/с" : "нет",
                    chain.Apoapsis / 1000.0, chain.Total, chain.TotalLong, chain.Single, chain.SingleLong,
                    (chain.Departure - now) / 3600.0) : ""));
            LogMiss(chain, arrival);
            return null;
        }

        /// <summary>
        /// Промах долгого разгона, сдвиг прилёта и отброшенная цепочка: по строке выше не было видно, почему узел
        /// один и куда уйдёт аппарат (2026-12-09, станция у Мохо).
        /// </summary>
        private static void LogMiss(KickChain chain, double arrival)
        {
            var text = new StringBuilder();
            if (!double.IsNaN(chain.Off))
            {
                text.AppendFormat(CultureInfo.InvariantCulture, "долгий разгон уведёт вылет на {0:0.0}° ({1:0} м/с)",
                    chain.Off, chain.OffSpeed);
            }
            if (chain.IsChain && !double.IsNaN(chain.SingleOff))
            {
                text.AppendFormat(CultureInfo.InvariantCulture, ", одним узлом - на {0:0.0}° ({1:0} м/с)",
                    chain.SingleOff, chain.SingleOffSpeed);
            }
            if (!double.IsNaN(chain.Rejected))
            {
                text.AppendFormat(CultureInfo.InvariantCulture, "; цепочка отброшена: с потерями {0:0} м/с",
                    chain.Rejected);
            }
            double moved = chain.Ejection.Arrival - arrival;
            if (Math.Abs(moved) > 3600.0)
            {
                text.AppendFormat(CultureInfo.InvariantCulture, "; прилёт под настоящий отлёт: на {0:0} ч {1}",
                    Math.Abs(moved) / 3600.0, moved > 0.0 ? "позже" : "раньше");
            }
            if (text.Length > 0)
            {
                Debug.Log("[KerbNavigator] отлёт: " + text.ToString().TrimStart(' ', ';', ','));
            }
        }

        /// <summary>Аппарат у спутника той планеты, от которой идёт окно: узел считается от спутника (<see cref="MoonDeparture"/>).</summary>
        public static bool AtMoon(Vessel vessel, TransferRoute route)
        {
            CelestialBody body = vessel != null ? vessel.mainBody : null;
            CelestialBody parent = body != null ? body.referenceBody : null;
            return MoonDeparture.Applies(route, body != null ? body.bodyName : null,
                parent != null && parent != body ? parent.bodyName : null);
        }

        /// <summary>
        /// План отлёта со спутника к окну (2026-11-04): один узел или два, что дешевле.
        /// <c>null</c> - плана нет, почему - в <paramref name="trouble"/>. Предусловия -
        /// <see cref="Blocker"/>. Положение и скорость тел берутся у игры один раз, дальше -
        /// конические сечения: перебор спрашивает орбиты десятки тысяч раз, а такой вызов игры
        /// дороже всего остального. План живёт недолго: узел всё равно ставится с настоящей орбиты.
        /// </summary>
        public static MoonDeparturePlan MoonPlan(TransferRoute route, LaunchWindow window, out EjectionTrouble trouble)
        {
            trouble = EjectionTrouble.None;
            Vessel vessel = FlightGlobals.ActiveVessel;
            return vessel != null ? MoonPlan(route, window, vessel.mainBody, vessel.orbit, out trouble) : null;
        }

        /// <summary>
        /// То же для строки Kerb Window Finder (2026-12-16): спутник задан явно, а без аппарата на его
        /// орбите (<paramref name="orbit"/> - <c>null</c>) старт - низкая круговая орбита 0° высотой
        /// <paramref name="lowRadius"/> от центра. Положения тел игра знает и без аппарата.
        /// </summary>
        public static MoonDeparturePlan MoonPlan(TransferRoute route, LaunchWindow window, CelestialBody moon,
            Orbit orbit, out EjectionTrouble trouble, double lowRadius = 0.0)
        {
            trouble = EjectionTrouble.None;
            CelestialBody planet = moon != null ? moon.referenceBody : null;
            CelestialBody center = planet != null ? planet.referenceBody : null;
            CelestialBody to = FlightGlobals.GetBodyByName(route.To.Id);
            if (moon == null || planet == null || center == null || to == null)
            {
                return null;
            }

            double now = Planetarium.GetUniversalTime();
            double earliest = now + Lead;
            double departure = Math.Max(window.Departure, earliest);
            double arrival = departure + (departure > window.Departure
                ? WindowFinder.FlightTimeAt(LaunchScan.Leg(route), departure, window.Limit, window.LimitBy)
                : window.FlightTime);

            var others = new List<Satellite>();
            if (planet.orbitingBodies != null)
            {
                foreach (CelestialBody other in planet.orbitingBodies)
                {
                    if (other != null && other != moon && other.orbit != null)
                    {
                        others.Add(new Satellite
                        {
                            Id = other.bodyName,
                            Orbit = Frozen(other.orbit, planet.gravParameter, now),
                            Sphere = other.sphereOfInfluence,
                        });
                    }
                }
            }

            var low = new KeplerOrbit { Mu = moon.gravParameter, SemiMajorAxis = lowRadius };
            var leg = new MoonDepartureLeg
            {
                Parking = orbit != null ? Frozen(orbit, moon.gravParameter, now) : low.StateAt,
                ParkingPeriod = orbit != null ? orbit.period : low.Period,
                MoonId = moon.bodyName,
                MoonMu = moon.gravParameter,
                MoonSphere = moon.sphereOfInfluence,
                MoonRadius = moon.Radius,
                Moon = Frozen(moon.orbit, planet.gravParameter, now),
                PlanetMu = planet.gravParameter,
                PlanetSphere = planet.sphereOfInfluence,
                PlanetLow = route.From.LowOrbitRadius,
                Planet = Frozen(planet.orbit, center.gravParameter, now),
                To = Frozen(to.orbit, center.gravParameter, now),
                ToMu = to.gravParameter,
                ToPeriapsis = route.To.LowOrbitRadius,
                CenterMu = center.gravParameter,
                Others = others.ToArray(),
            };
            return MoonDeparture.Plan(leg, departure, arrival, earliest, window.ClosesAt, out trouble);
        }

        /// <summary>Поставить первый узел плана - с настоящей орбиты аппарата в его момент; в журнале - оба варианта.</summary>
        public static void PlaceMoon(TransferRoute route, MoonDeparturePlan plan)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            Vec3 r, v;
            StateOf(vessel.orbit)(plan.BurnTime, out r, out v);
            NodePlanner.Place(vessel, new[] { new NodePlan(plan.BurnTime, r, v, plan.DeltaV) });
            NodeNotes.Add(vessel, plan.BurnTime, "nodeDeparture", route.To.Id);

            double now = Planetarium.GetUniversalTime();
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] узел со спутника {0} → {1}: {2}, через {3:0.0} ч; выход из сферы через {4:0.0} ч; торможение {5:0} м/с, всего {6:0} м/с, другой вариант {7:0} м/с; наведение {8} (промах {9:0.0} км){10}{11}",
                vessel.mainBody.bodyName, route.To.Id,
                plan.TwoNodes
                    ? string.Format(CultureInfo.InvariantCulture, "два узла, Δv {0:0.0} + {1:0.0} м/с, второй через {2:0.0} ч",
                        plan.DeltaV.Length, plan.SecondDv, (plan.SecondTime - now) / 3600.0)
                    : string.Format(CultureInfo.InvariantCulture, "один узел, Δv {0:0.0} м/с", plan.DeltaV.Length),
                (plan.BurnTime - now) / 3600.0, (plan.SphereExit - now) / 3600.0, plan.CaptureDv, plan.Total, plan.OtherTotal,
                plan.Aimed ? "сошлось" : "не сошлось", plan.Miss / 1000.0,
                plan.Avoided != null ? string.Format(CultureInfo.InvariantCulture, ", обход {0}: на {1:0} с позже", plan.Avoided, plan.Shift) : "",
                plan.Crossed != null ? ", путь через сферу " + plan.Crossed : ""));
        }

        /// <summary>Орбита как коническое сечение от сейчас: один вызов игры, дальше - вычисления.</summary>
        private static OrbitState Frozen(Orbit orbit, double mu, double now)
        {
            Vector3d r = orbit.getRelativePositionAtUT(now);
            Vector3d v = orbit.getOrbitalVelocityAtUT(now);
            return OrbitShape.Of(new Vec3(r.x, r.y, r.z), new Vec3(v.x, v.y, v.z), mu, now).StateAt;
        }

        /// <summary>Запас до сферы спутника - в четверть её радиуса, как у обхода спутников узлом отлёта.</summary>
        private const double MoonClearance = 1.25;

        /// <summary>
        /// Предел апоцентра промежуточных орбит цепочки отлёта, м от центра:
        /// ниже перицентра каждого спутника на 1,25 его сферы влияния - орбита
        /// не заденет ни спутник, ни его сферу; и не дальше 0,9 своей сферы.
        /// У Кербина - 12 000 − 1,25 · 2 430 ≈ 8 960 км (Муна).
        /// </summary>
        private static double ApoapsisLimit(CelestialBody body)
        {
            double limit = 0.9 * body.sphereOfInfluence;
            if (body.orbitingBodies != null)
            {
                foreach (CelestialBody moon in body.orbitingBodies)
                {
                    if (moon != null && moon.orbit != null)
                    {
                        limit = Math.Min(limit, moon.orbit.PeR - MoonClearance * moon.sphereOfInfluence);
                    }
                }
            }
            return limit;
        }

        /// <summary>Узел коррекции - через 3 минуты: развернуться к нему и успеть нажать «Выполнить».</summary>
        private const double CorrectionLead = 180.0;

        /// <summary>Меньше этого коррекция не нужна, м/с.</summary>
        public const double NoCorrection = 0.1;

        /// <summary>
        /// Почему узел коррекции сейчас не построить - ключ строки;
        /// <paramref name="bodyId"/> - цель для подстановки. <c>null</c> - можно:
        /// аппарат после разгона - уходит из сферы тела отлёта или уже летит
        /// вокруг центра, узлов у него нет.
        /// </summary>
        public static string CorrectBlocker(TransferRoute route, out string bodyId)
        {
            bodyId = route != null && route.To != null ? route.To.Id : null;
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "buildFlight";
            }
            if (!FlightPlanningUnlocked || vessel.patchedConicSolver == null)
            {
                return "buildLocked";
            }
            CelestialBody from = route != null ? FlightGlobals.GetBodyByName(route.From.Id) : null;
            CelestialBody to = route != null ? FlightGlobals.GetBodyByName(route.To.Id) : null;
            if (from == null || to == null || from.referenceBody == null || vessel.orbit == null)
            {
                return "corrFailed";
            }
            Orbit orbit = vessel.orbit;
            if (orbit.referenceBody == to)
            {
                return "corrArrived";
            }
            if (orbit.referenceBody != from.referenceBody && !Leaving(orbit, from))
            {
                return "corrPhase";
            }
            if (vessel.patchedConicSolver.maneuverNodes.Count > 0)
            {
                return "buildNodes";
            }
            return null;
        }

        /// <summary>Вариант поправки: тариф и план узла.</summary>
        public struct CorrectionChoice
        {
            public Tariff Tariff;
            public EjectionPlan Plan;
        }

        /// <summary>
        /// «Исправить траекторию» (кнопка - с 2026-10-27): варианты узла через 3 минуты по тарифам (2026-12-24), от
        /// дешёвого к дорогому. Эконом - самый дешёвый импульс; «Премиум» и «На все 100!» - самое раннее прибытие, при
        /// котором поправка с торможением укладывается в половину остатка и в весь остаток. Остаток меряется сейчас:
        /// запас переключателя в пути держит старое число. <c>null</c> - варианты есть; «corrNone» - курс и так верный;
        /// иначе ключ строки ошибки. Предусловия - <see cref="CorrectBlocker"/>.
        /// </summary>
        public static string Correct(TransferRoute route, out List<CorrectionChoice> choices)
        {
            choices = null;
            Vessel vessel = FlightGlobals.ActiveVessel;
            CelestialBody from = FlightGlobals.GetBodyByName(route.From.Id);
            CelestialBody to = FlightGlobals.GetBodyByName(route.To.Id);
            if (vessel == null || from == null || to == null || from.referenceBody == null)
            {
                return "corrFailed";
            }
            CelestialBody center = from.referenceBody;
            double burnTime = Planetarium.GetUniversalTime() + CorrectionLead;

            // Участок траектории, на который придётся импульс: за 3 минуты
            // аппарат может успеть выйти из сферы тела отлёта.
            Orbit orbit = vessel.orbit;
            while (orbit.patchEndTransition != Orbit.PatchTransitionType.FINAL && orbit.nextPatch != null
                && orbit.nextPatch.activePatch && burnTime > orbit.EndUT)
            {
                orbit = orbit.nextPatch;
            }

            var leg = new EjectionLeg
            {
                Parking = StateOf(orbit),
                ParkingPeriod = orbit.period,
                To = StateOf(to.orbit),
                ToMu = to.gravParameter,
                ToPeriapsis = route.To.LowOrbitRadius,
                CenterMu = center.gravParameter,
            };
            if (orbit.referenceBody == from)
            {
                leg.FromMu = from.gravParameter;
                leg.FromSphere = from.sphereOfInfluence;
                leg.From = StateOf(from.orbit);
            }
            else if (orbit.referenceBody != center)
            {
                return "corrPhase";
            }

            EjectionPlan cheapest = Correction.Plan(leg, burnTime);
            if (cheapest == null)
            {
                return "corrFailed";
            }
            if (cheapest.DeltaV.Length < NoCorrection)
            {
                // Наведение не сошлось - импульса нет, но курс от этого не верный (2026-11-04).
                return cheapest.Aimed ? "corrNone" : "corrFailed";
            }
            cheapest.Capture = Correction.Capture(leg, cheapest);
            choices = Choices(leg, cheapest, to);
            return null;
        }

        private static List<CorrectionChoice> Choices(EjectionLeg leg, EjectionPlan cheapest, CelestialBody to)
        {
            EjectionPlan premium = null, full = null;
            double stock = VesselDv.IsReady() ? VesselDv.Mixed(0.0) : double.NaN;
            if (cheapest.Aimed && stock > 0.0)
            {
                double rest = TravelBudget.Flight(stock, RouteTravel.Landing(PathGraph.Get(), to.bodyName));
                // Где атмосфера годится, торможение берёт на себя воздух, как у «Маршрутов» с галочкой.
                bool aero = BodyDataExtensions.Brakes(to.atmosphere, to.atmospherePressureSeaLevel);
                double price = cheapest.DeltaV.Length + (aero ? 0.0 : cheapest.Capture);
                premium = Correction.Earliest(leg, cheapest, TravelBudget.Limit(TravelMode.Fast, price, rest),
                    !aero);
                full = Correction.Earliest(leg, cheapest, rest, !aero);
            }

            var choices = new List<CorrectionChoice>(3);
            var plans = new Dictionary<LaunchWindow, EjectionPlan>();
            foreach (TariffLine line in Tariffs.Lines(new TariffLine(), Line(cheapest, plans), Line(premium, plans),
                Line(full, plans)))
            {
                choices.Add(new CorrectionChoice { Tariff = line.Tariff, Plan = plans[line.Window] });
            }
            return choices;
        }

        private static TariffLine Line(EjectionPlan plan, Dictionary<LaunchWindow, EjectionPlan> plans)
        {
            if (plan == null)
            {
                return new TariffLine();
            }
            var window = new LaunchWindow { FlightTime = plan.Arrival - plan.BurnTime };
            plans[window] = plan;
            return new TariffLine { Window = window, Dv = plan.DeltaV.Length };
        }

        /// <summary>Ставит узел выбранного варианта поправки.</summary>
        public static void PlaceCorrection(Vessel vessel, string targetId, EjectionPlan plan)
        {
            PatchedConicSolver solver = vessel.patchedConicSolver;
            ManeuverNode node = solver.AddManeuverNode(plan.BurnTime);
            node.DeltaV = new Vector3d(plan.NodeDeltaV.X, plan.NodeDeltaV.Y, plan.NodeDeltaV.Z);
            solver.UpdateFlightPlan();

            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] коррекция к {0}: Δv {1:0.00} м/с, наведение {2} (промах {3:0.0} км), сближение до неё {4:0.000} Гм, прибытие {5:0} с, торможение {6:0} м/с",
                targetId, plan.DeltaV.Length, plan.Aimed ? "сошлось" : "не сошлось", plan.Miss / 1000.0,
                plan.Closest / 1e9, plan.Arrival, plan.Capture));
        }

        /// <summary>Аппарат уходит из сферы тела: гипербола или апоцентр за границей сферы.</summary>
        private static bool Leaving(Orbit orbit, CelestialBody body)
        {
            return orbit.referenceBody == body
                && (orbit.patchEndTransition == Orbit.PatchTransitionType.ESCAPE || orbit.eccentricity >= 1.0
                    || orbit.ApR > body.sphereOfInfluence);
        }

        /// <summary>
        /// Спутники тела отлёта - их сферы путь разгона обходит. Кроме
        /// <paramref name="except"/>: у гомановского перехода это сама цель.
        /// </summary>
        public static Satellite[] Satellites(CelestialBody body, CelestialBody except = null)
        {
            if (body.orbitingBodies == null)
            {
                return null;
            }
            var satellites = new List<Satellite>();
            foreach (CelestialBody moon in body.orbitingBodies)
            {
                if (moon != null && moon != except && moon.orbit != null)
                {
                    satellites.Add(new Satellite
                    {
                        Id = moon.bodyName,
                        Orbit = StateOf(moon.orbit),
                        Sphere = moon.sphereOfInfluence,
                    });
                }
            }
            return satellites.ToArray();
        }

        /// <summary>Так же, как игра проверяет узлы манёвра у карты: по уровню центра управления полётами.</summary>
        public static bool FlightPlanningUnlocked
        {
            get
            {
                GameVariables variables = GameVariables.Instance;
                return variables == null || variables.UnlockedFlightPlanning(
                    ScenarioUpgradeableFacilities.GetFacilityLevel(SpaceCenterFacility.MissionControl));
            }
        }

        private static OrbitState StateOf(Orbit orbit)
        {
            return delegate(double ut, out Vec3 position, out Vec3 velocity)
            {
                Vector3d r = orbit.getRelativePositionAtUT(ut);
                Vector3d v = orbit.getOrbitalVelocityAtUT(ut);
                position = new Vec3(r.x, r.y, r.z);
                velocity = new Vec3(v.x, v.y, v.z);
            };
        }
    }
}
