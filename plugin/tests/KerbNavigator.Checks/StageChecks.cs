using System;
using System.Collections.Generic;
using KerbNavigator.Domain.PathFinder;
using Newtonsoft.Json.Linq;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Столбец «факт» (<see cref="StageLedger"/>) на разыгранных полётах. Числа первого -
    /// из KSP.log полёта «Руда-с-Муны» 2026-12-10: отлёт 854,7, сход 74,6, торможение 732,8.
    /// Раньше там выходило: взлёт 0, захват 85, посадка 154, «взлёт с Муны» 712.
    /// </summary>
    internal static partial class PathFinderChecks
    {
        private const double KerbinR = 600000.0;
        private const double KerbinFloor = 670000.0;
        private const double MunR = 200000.0;

        /// <summary>Корабль, который шлёт учёту то же, что игра: шаг за шагом.</summary>
        private sealed class Flight
        {
            public StageLedger Ledger;
            public FlightSample S;

            public Flight(string signature)
            {
                Ledger = StageLedger.Start(signature, 0.0, 0);
                S = new FlightSample { Body = "kerbin", Grounded = true, ApR = KerbinR, PeR = 0.0, Floor = KerbinFloor };
                Tick();
            }

            public void Tick()
            {
                S.Time += 0.5;
                Ledger.Observe(S);
            }

            /// <summary>Двигатели молчат дольше перерыва внутри прожига.</summary>
            public void Coast()
            {
                S.Burning = false;
                Tick();
                S.Time += 20.0;
                Tick();
            }

            /// <summary>Прожиг в четыре шага; орбита меняется на третьем.</summary>
            public void Burn(double dv, Action change = null)
            {
                for (int i = 0; i < 4; i++)
                {
                    S.Burning = true;
                    S.Spent += dv / 4.0;
                    if (i == 2 && change != null)
                    {
                        change();
                    }
                    Tick();
                }
                S.Burning = false;
                Tick();
            }

            public void Orbit(double apR, double peR, bool inOrbit = true, bool leaving = false)
            {
                S.ApR = apR;
                S.PeR = peR;
                S.InOrbit = inOrbit;
                S.Leaving = leaving;
                S.Grounded = false;
            }

            public void Enter(string body, double floor, double peR, double apR = -1.0)
            {
                S.Body = body;
                S.Floor = floor;
                S.Burning = false;
                Orbit(apR, peR, true, true);
                Tick();
            }

            public void Land()
            {
                S.Grounded = true;
                S.InOrbit = false;
                S.Burning = false;
                Tick();
            }

            public double? At(int step)
            {
                return Ledger.SpentAt(step, S.Spent);
            }
        }

        private static string Plan(params string[] steps)
        {
            return StageLedger.SignatureOf(Steps(steps));
        }

        private static List<Step> Steps(params string[] steps)
        {
            var list = new List<Step>();
            foreach (string step in steps)
            {
                string[] parts = step.Split(':');
                var kind = (ManeuverKind)Enum.Parse(typeof(ManeuverKind), parts[0]);
                list.Add(new Step(kind, "e", parts[1], 0.0, 0.0, false, false));
            }
            return list;
        }

        private static readonly string[] MunAndBack =
        {
            "Ascent:kerbin", "Ejection:kerbin", "Capture:mun", "Descent:mun",
            "Ascent:mun", "Ejection:mun", "Capture:kerbin", "Descent:kerbin"
        };

        private static void Fact(string what, double? actual, double? expected)
        {
            bool same = actual.HasValue == expected.HasValue
                        && (!actual.HasValue || Math.Abs(actual.Value - expected.Value) < 0.05);
            if (same)
            {
                Pass(what);
            }
            else
            {
                Fail(string.Format("{0}: ждали {1}, вышло {2}", what,
                    expected.HasValue ? expected.Value.ToString("F1") : "ничего",
                    actual.HasValue ? actual.Value.ToString("F1") : "ничего"));
            }
        }

        /// <summary>Взлёт с Кербина: разгон до апоцентра за атмосферой и скругление.</summary>
        private static void Launch(Flight f)
        {
            f.S.Grounded = true;
            f.Burn(2300.0, () => f.Orbit(680000.0, 200000.0, false));
            f.Coast();
            f.Burn(1056.0, () => f.Orbit(680000.0, 678000.0));
            f.Coast();
        }

        private static void Depart(Flight f)
        {
            f.Burn(854.7, () => f.Orbit(12000000.0, 678000.0, true, true));
            f.Coast();
        }

        /// <summary>Захват в два прожига с паузой, сход с орбиты и торможение до касания.</summary>
        private static void CaptureAndLand(Flight f, bool check)
        {
            f.Enter("mun", MunR, 217000.0);
            f.Burn(200.0, () => f.Orbit(900000.0, 217000.0));
            f.Coast();
            f.S.Time += 600.0;
            f.Burn(75.0, () => f.Orbit(220000.0, 217000.0));
            f.Coast();
            if (check)
            {
                Fact("захват в два прожига с паузой - обе части", f.At(2), 275.0);
            }

            f.Burn(74.6, () => f.Orbit(220000.0, 180000.0, false));
            if (check)
            {
                Fact("сход с орбиты в захват не идёт", f.At(2), 275.0);
                if (f.Ledger.PassedSteps != 3)
                {
                    Fail("на сходе пройдены три шага, а не " + f.Ledger.PassedSteps);
                }
                else
                {
                    Pass("на сходе с орбиты посадка ещё не пройдена");
                }
            }
            f.Coast();
            f.Burn(732.8);
            f.Land();
            f.Coast();
        }

        /// <summary>Маршрут автора: Кербин - Муна - Минмус и обратно.</summary>
        private static void CheckNextManeuver()
        {
            Console.WriteLine("Построить манёвр по маршруту:");

            var tree = new JArray();
            foreach (string pair in new[] { "sun:", "kerbin:sun", "mun:kerbin", "minmus:kerbin", "duna:sun" })
            {
                string[] parts = pair.Split(':');
                var body = new JObject { { "id", parts[0] } };
                if (parts[1].Length > 0)
                {
                    body.Add("parent", parts[1]);
                }
                tree.Add(body);
            }
            var bodies = new FixtureBodySet(tree, "kerbin");
            List<Step> route = Steps("Ascent:kerbin", "Ejection:kerbin", "Capture:mun", "Descent:mun", "Ascent:mun",
                "TransferBurn:mun", "Capture:minmus", "Descent:minmus", "Ascent:minmus", "Ejection:minmus",
                "Capture:kerbin", "Descent:kerbin");
            Next("на столе - взлёт", route, 0, bodies, ManeuverAction.Ascent, null);
            Next("станция на орбите Кербина - переход к Муне", route, 1, bodies, ManeuverAction.ToMoon, "mun");
            Next("у Муны - скругление", route, 2, bodies, ManeuverAction.Circularize, null);
            Next("дальше посадка", route, 3, bodies, ManeuverAction.Landing, null);
            Next("с Муны на Минмус - через возврат", route, 5, bodies, ManeuverAction.Return, "minmus");
            Next("с Минмуса домой - возврат", route, 9, bodies, ManeuverAction.Return, "kerbin");
            NextManeuver back = NextManeuver.Of(route, 5, bodies, "kerbin");
            if (back != null && back.Action == ManeuverAction.ToMoon && back.From == "kerbin" && back.To == "minmus")
            {
                Pass("вернулись с Муны к Кербину - отсюда уже переход к Минмусу");
            }
            else
            {
                Fail("у Кербина перед Минмусом ждали переход к нему");
            }

            List<Step> duna = Steps("Ejection:kerbin", "PlaneChange:duna", "Capture:duna", "Ejection:duna",
                "Capture:kerbin");
            Next("к другой планете", duna, 0, bodies, ManeuverAction.Transfer, "duna");
            Next("поправка плоскости своей страницы не имеет", duna, 1, bodies, ManeuverAction.Circularize, null);
            Next("с Дюны домой - переход, а не возврат с луны", duna, 3, bodies, ManeuverAction.Transfer, "kerbin");
            Next("с Муны к другой планете", Steps("Ejection:mun", "Capture:duna"), 0, bodies,
                ManeuverAction.Transfer, "duna");

            if (NextManeuver.Of(route, route.Count, bodies) == null)
            {
                Pass("всё пройдено - кнопки нет");
            }
            else
            {
                Fail("всё пройдено, а кнопка есть");
            }
            // 2026-12-25, снимок автора: в форме перехода стояли kerbin и duna, «Такого тела в игре нет».
            string[] bodyNames = { "Sun", "Kerbin", "Duna" };
            if (NextManeuver.GameName("kerbin", bodyNames) == "Kerbin" && NextManeuver.GameName("duna", bodyNames) == "Duna"
                && NextManeuver.GameName("eeloo", bodyNames) == null)
            {
                Pass("манёврам отдаются имена тел игры, а не идентификаторы маршрута");
            }
            else
            {
                Fail("по kerbin и duna ждали Kerbin и Duna");
            }
        }

        private static void Next(string what, List<Step> steps, int passed, IBodySet bodies,
            ManeuverAction action, string to)
        {
            NextManeuver next = NextManeuver.Of(steps, passed, bodies);
            if (next != null && next.Action == action && next.To == to)
            {
                Pass(what);
            }
            else
            {
                Fail(string.Format("{0}: ждали {1} {2}, вышло {3}", what, action, to,
                    next == null ? "ничего" : next.Action + " " + next.To));
            }
        }

        private static void CheckAirBudget()
        {
            Console.WriteLine("Что стартовые ступени отработают в воздухе:");

            // 2026-12-25, снимок автора: станция на орбите Кербина, впереди перелёт к Игни, посадка и взлёт с неё и домой.
            Fact("перелёт впереди - по вакууму, хоть дальше и есть воздух",
                AirBudget.Leading(new[] { 8717.0, 5002.0, 750.0, 750.0 }, new[] { false, false, true, true }), 0);
            Fact("на столе - только взлёт, посадка после перелёта не в счёт",
                AirBudget.Leading(new[] { 3400.0, 1100.0, 1450.0 }, new[] { true, false, true }), 3400);
            Fact("нулевой участок (торможение воздухом) не обрывает, спуск и взлёт подряд - вместе",
                AirBudget.Leading(new[] { 0.0, 500.0, 600.0, 100.0 }, new[] { false, true, true, false }), 1100);

            Console.WriteLine();
        }

        /// <summary>Расход на выбранный перелёт, <see cref="TripSpend"/>. 18 922 - станция автора.</summary>
        private static void CheckTripSpend()
        {
            Console.WriteLine("Расход на перелёт:");

            string minmus = TripSpend.KeyOf("kerbin", "mun", "minmus");
            string duna = TripSpend.KeyOf("kerbin", "", "duna");
            var trip = new TripSpend();
            Fact("вся прошлая жизнь корабля в перелёт не входит", trip.Of(minmus, 18922.0), 0.0);

            trip.Burn(minmus, 18922.0);
            Fact("с первого прожига после выбора", trip.Of(minmus, 19772.0), 850.0);
            trip.Burn(minmus, 19772.0);
            Fact("следующий прожиг начало не сдвигает", trip.Of(minmus, 20082.0), 1160.0);
            Fact("на другом маршруте без прожигов - ноль", trip.Of(duna, 20082.0), 0.0);
            Fact("вернулись без прожигов - число на месте", trip.Of(minmus, 20082.0), 1160.0);

            TripSpend loaded = TripSpend.Decode(trip.Encode());
            Fact("сохранение и загрузка", loaded.Of(minmus, 20082.0), 1160.0);
            Fact("без записи - ноль", TripSpend.Decode(null).Of(minmus, 18922.0), 0.0);

            trip.Burn(duna, 20082.0);
            Fact("прожиг на другом перелёте начинает счёт заново", trip.Of(duna, 21132.0), 1050.0);
            Fact("и прежний обнуляет", trip.Of(minmus, 21132.0), 0.0);
        }

        private static void CheckStages()
        {
            Console.WriteLine("Факт по этапам:");

            var f = new Flight(Plan(MunAndBack));
            Launch(f);
            Fact("взлёт со стола - со скруглением, а не ноль", f.At(0), 3356.0);
            Depart(f);
            Fact("взлёт замер с началом отлёта", f.At(0), 3356.0);
            Fact("отлёт", f.At(1), 854.7);
            CaptureAndLand(f, true);
            Fact("посадка - сход и торможение", f.At(3), 807.4);

            // Подскок после касания: оторвался без двигателей и сел обратно.
            f.Orbit(201000.0, 0.0, false);
            f.Tick();
            f.Land();
            Fact("подскок - не взлёт", f.At(4), null);

            f.Burn(400.0, () => f.Orbit(215000.0, 100000.0, false));
            Fact("пока взлёт не на орбите, посадка не растёт", f.At(3), 807.4);
            f.Coast();
            f.Burn(200.0, () => f.Orbit(215000.0, 214000.0));
            f.Coast();
            Fact("взлёт с Муны", f.At(4), 600.0);

            f.Burn(280.0, () => f.Orbit(2000000.0, 214000.0, true, true));
            f.Coast();
            f.Enter("kerbin", KerbinFloor, 630000.0, 11000000.0);
            f.S.Leaving = false;
            f.Burn(10.0);
            f.Coast();
            Fact("отлёт от Муны", f.At(5), 280.0);
            f.Land();
            Fact("захват атмосферой - без расхода", f.At(6), 0.0);
            Fact("правка у Кербина - посадке", f.At(7), 10.0);
            Fact("взлёт с Кербина не менялся", f.At(0), 3356.0);

            // Отлёт тремя толчками: все три - отлёт, а не взлёт.
            f = new Flight(Plan(MunAndBack));
            Launch(f);
            f.Burn(300.0, () => f.Orbit(1500000.0, 678000.0));
            f.Coast();
            f.Burn(300.0, () => f.Orbit(4000000.0, 679000.0));
            f.Coast();
            f.Burn(254.7, () => f.Orbit(12000000.0, 680000.0, true, true));
            Fact("отлёт тремя узлами - с первого толчка", f.At(1), 854.7);
            Fact("взлёт при этом цел", f.At(0), 3356.0);

            // Подъём орбиты Гоманом - не толчок отлёта: второй прожиг поднял перицентр.
            f = new Flight(Plan(MunAndBack));
            Launch(f);
            f.Burn(100.0, () => f.Orbit(1000000.0, 678000.0));
            f.Coast();
            f.Burn(90.0, () => f.Orbit(1001000.0, 998000.0));
            f.Coast();
            Depart(f);
            Fact("поднятая орбита остаётся во взлёте", f.At(0), 3546.0);
            Fact("и в отлёт не идёт", f.At(1), 854.7);

            // Смена ступени посреди отлётного прожига - тот же прожиг.
            f = new Flight(Plan(MunAndBack));
            Launch(f);
            f.Burn(400.0, () => f.Orbit(2000000.0, 678000.0));
            f.S.Time += 2.0;
            f.Tick();
            f.Burn(454.7, () => f.Orbit(12000000.0, 678000.0, true, true));
            Fact("смена ступени отлёт не режет", f.At(1), 854.7);

            // Сохранение и загрузка посреди посадки и посреди взлёта.
            f = new Flight(Plan(MunAndBack));
            Launch(f);
            Depart(f);
            CaptureAndLand(f, false);
            f.Burn(400.0, () => f.Orbit(215000.0, 100000.0, false));
            f.Ledger = StageLedger.Decode(f.Ledger.Encode());
            f.Coast();
            f.Burn(200.0, () => f.Orbit(215000.0, 214000.0));
            Fact("после загрузки: посадка", f.At(3), 807.4);
            Fact("после загрузки: взлёт с Муны", f.At(4), 600.0);
            Fact("мусор вместо записи - не разбирается", StageLedger.Decode("1;2") == null ? 1.0 : 0.0, 1.0);

            // Станция автора 2026-12-22: отметка «садился на Кербин» осталась со старта.
            List<Step> trip = Steps("Ascent:kerbin", "Ejection:kerbin", "Capture:minmus", "Descent:minmus",
                "Ascent:minmus", "Ejection:minmus", "Capture:kerbin", "Descent:kerbin");
            Func<string, bool> pad = body => body == "kerbin";
            Fact("отметка со старта на орбите Минмуса не считается",
                StageLedger.LandingFloor(trip, pad, "kerbin", "kerbin", 2, false), 0.0);
            Fact("и на столе тоже", StageLedger.LandingFloor(trip, pad, "kerbin", "kerbin", 0, true), 0.0);
            Fact("вернулся и сел - пройдено всё", StageLedger.LandingFloor(trip, pad, "kerbin", "kerbin", 7, true), 8.0);
            Fact("на сходе с орбиты - ещё нет", StageLedger.LandingFloor(trip, pad, "kerbin", "kerbin", 7, false), 0.0);
            Fact("посадка на Минмус считается по отметке",
                StageLedger.LandingFloor(trip, body => true, "kerbin", "kerbin", 0, false), 4.0);
            Fact("запись без единого числа строится заново",
                StageLedger.Decode("2|0:kerbin|2:kerbin|3:mun|1:mun|;-1;18381.5;-1;-1;1;0;kerbin;1;-1,-1") == null ? 1.0 : 0.0, 1.0);

            // Маршрут составлен на Муне посреди полёта: начала посадки никто не видел.
            f = new Flight(Plan(MunAndBack));
            f.Ledger = StageLedger.Start(Plan(MunAndBack), 5000.0, 4);
            f.S = new FlightSample { Body = "mun", Grounded = true, Floor = MunR, Spent = 5000.0 };
            f.Tick();
            Fact("начало не видели - числа нет", f.At(3), null);
            f.Burn(600.0, () => f.Orbit(215000.0, 214000.0));
            f.Coast();
            Fact("следующий этап уже измерен", f.At(4), 600.0);
            Fact("а прежний так и без числа", f.At(3), null);

            // По дороге к Дюне корабль прошёл сферу Муны и вернулся в кербинскую.
            string duna = Plan("Ascent:kerbin", "TransferBurn:kerbin", "Capture:duna", "Descent:duna",
                "Ascent:duna", "TransferBurn:duna", "Capture:kerbin", "Descent:kerbin");
            f = new Flight(duna);
            Launch(f);
            Depart(f);
            f.Enter("mun", MunR, 300000.0);
            f.Burn(30.0);
            f.Coast();
            f.Enter("kerbin", KerbinFloor, 678000.0, 12000000.0);
            f.Coast();
            Fact("пролёт Муны: отлёт растёт вместе с правкой", f.At(1), 884.7);
            Fact("и это не обратный путь", f.At(6), null);

            // Коррекция и захват - одно начало: число в строке захвата.
            string corrected = Plan("Ascent:kerbin", "Ejection:kerbin", "PlaneChange:minmus", "Capture:minmus");
            f = new Flight(corrected);
            Launch(f);
            Depart(f);
            f.Enter("minmus", 60000.0, 80000.0);
            f.Burn(160.0, () => f.Orbit(90000.0, 80000.0));
            Fact("коррекция без своей строки", f.At(2), null);
            Fact("захват несёт её расход", f.At(3), 160.0);

            CheckTripSpend();
            CheckAirBudget();
            CheckNextManeuver();
        }
    }
}
