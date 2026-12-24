using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// «Исправить траекторию» на долгих путях (2026-11-04). Сразу после выхода из сферы Лейта кнопка
    /// ставила 6 733 м/с к Мохо и 2 011 к Еве, хотя путь и так попадал: окно поиска сближения было
    /// два оборота цели от выхода к центру, 205 суток при перелёте 701. Числа «было» - настоящий
    /// код домена на коммите c122e75, орбиты те же, что в проверках отлёта со спутника. Внешние
    /// планеты - из GameData\OPM\KopernicusConfigs у автора. Попадание сверяется своим
    /// прослеживанием конических сечений, без поиска домена (<see cref="EntryAfter"/>).
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private static void CheckLongCorrection()
        {
            Console.WriteLine("Коррекция на долгих путях:");
            CheckCorrectionAfterMoon();
            CheckCorrectionOnCourse();
            CheckCorrectionOffCourse();
            CheckCorrectionArrivalScan();
            CheckCorrectionEarliest();
            CheckCorrectionCheapestPass();
            CheckCorrectionFirstEntry();
            CheckCorrectionShortPaths();
            CheckUnderwayPasses();
        }

        /// <summary>
        /// Настоящий план со спутника, один узел, поправка через минуту после выхода из его сферы.
        /// План и так попадает, поэтому она почти ноль; к другим планетам было 0,00–0,12 и осталось.
        /// </summary>
        private static void CheckCorrectionAfterMoon()
        {
            string[,] cases =
            {
                { "laythe", "moho", "6 733" }, { "laythe", "eve", "2 011" }, { "vall", "moho", "7 032" }, { "vall", "eve", "2 041" },
                { "tylo", "moho", "7 557" }, { "tylo", "eve", "2 234" }, { "bop", "eve", "2 427" }, { "pol", "eve", "2 508" },
                { "laythe", "kerbin", "0,01" }, { "mun", "eve", "0,12" },
            };
            for (int i = 0; i < cases.GetLength(0); i++)
            {
                StockBody moon = Stock[cases[i, 0]];
                StockBody target = Stock[cases[i, 1]];
                string title = moon.Id + " → " + target.Id;
                MoonDepartureLeg leg = MoonLegFor(moon, target, 0.0, 0.0);
                MoonDeparturePlan plan = PlanFor(moon, target, leg);
                True(title + ": план из одного узла", plan != null && plan.Aimed && !plan.TwoNodes);
                if (plan == null || plan.TwoNodes)
                {
                    continue;
                }

                Vec3 r, v;
                leg.Parking(plan.BurnTime, out r, out v);
                Vec3 after = v + plan.DeltaV;
                double fromMoon = Conic.TimeToRadius(r, after, moon.Mu, moon.Sphere);
                Vec3 rx, vx, mr, mv;
                Conic.Propagate(r, after, moon.Mu, fromMoon, out rx, out vx);
                moon.Orbit.StateAt(plan.BurnTime + fromMoon, out mr, out mv);
                Vec3 r2 = mr + rx, v2 = mv + vx;
                double t2 = plan.BurnTime + fromMoon;
                var around = new EjectionLeg
                {
                    Parking = delegate(double ut, out Vec3 p, out Vec3 q) { Conic.Propagate(r2, v2, moon.Parent.Mu, ut - t2, out p, out q); },
                    FromMu = moon.Parent.Mu, FromSphere = moon.Parent.Sphere, From = moon.Parent.Orbit.StateAt,
                    To = target.Orbit.StateAt, ToMu = target.Mu, ToPeriapsis = target.Low, CenterMu = StockSunMu,
                };
                EjectionPlan fix = Correction.Plan(around, t2 + 60.0);
                True(title + ": наведение сошлось", fix != null && fix.Aimed);
                if (fix != null)
                {
                    Near(title + ": поправка на верном пути, м/с (было " + cases[i, 2] + ")", fix.DeltaV.Length, 0.0, 0.2);
                    Near(title + ": прибытие то же, сутки от плана", (fix.Arrival - plan.Arrival) / 21600.0, 0.0, 1.0);
                }
            }
        }

        /// <summary>
        /// Разгон с низкой орбиты исполнен точно, поправка в сфере, сразу за ней, на 10 и 50 % пути.
        /// Не только Джул: цель быстрее пути у всех, кто летит издалека к внутренним планетам. Плоцк
        /// к Мохо - 18 000 суток пути и 180 оборотов Мохо, Нейдон к Мохо было 5,5 млн м/с.
        /// </summary>
        private static void CheckCorrectionOnCourse()
        {
            StockBody moho = Stock["moho"], eve = Stock["eve"], kerbin = Stock["kerbin"];
            StockBody jool = Stock["jool"], dres = Stock["dres"], eeloo = Stock["eeloo"];
            StockBody neidon = OuterPlanet("neidon", 2145000.0, 0.314, 2415000.0, 409355191706.0, 0.0127567, 1.27, 259.0, 0.0, 2.27167344093323, 99.68);
            StockBody plock = OuterPlanet("plock", 189000.0, 0.148, 203200.0, 535833706086.0, 0.26, 6.15, 260.0, 50.0, 0.0, 213.0);

            OnCourse(dres, moho, "5 966");
            OnCourse(jool, moho, "13 691");
            OnCourse(jool, eve, "4 561");
            OnCourse(jool, kerbin, "0,02");
            OnCourse(eeloo, moho, "28 103");
            OnCourse(eeloo, eve, "9 021");
            OnCourse(eeloo, kerbin, "4 865");
            OnCourse(neidon, moho, "5 530 252");
            OnCourse(plock, moho, "252 693");
        }

        private static void OnCourse(StockBody from, StockBody target, string was)
        {
            FlownPath path = Flown(from, target, 1.0);
            string title = from.Id + " → " + target.Id;
            True(title + ": узел разгона сошёлся", path.Node.Aimed);
            double worst = 0.0;
            bool aimed = true;
            foreach (double stage in new[] { InSphere, AtExit, 0.1, 0.5 })
            {
                EjectionPlan fix = path.Fix(stage);
                aimed = aimed && fix != null && fix.Aimed;
                worst = Math.Max(worst, fix != null ? fix.DeltaV.Length : double.MaxValue);
            }
            True(title + ": наведение сошлось везде", aimed);
            Near(title + ": наибольшая поправка на верном пути, м/с (было " + was + ")", worst, 0.0, 1.0);
        }

        /// <summary>
        /// Тарифы поправки (2026-12-24): после разгона с ошибкой самый дешёвый импульс прилетает намного позже; при
        /// пределе «поправка и торможение» находится более раннее прибытие, и чем больше предел, тем раньше.
        /// </summary>
        private static void CheckCorrectionEarliest()
        {
            StockBody kerbin = Stock["kerbin"], duna = Stock["duna"];
            FlownPath path = Flown(kerbin, duna, 1.0);
            EjectionPlan cheapest = path.Fix(0.1);
            double burn = path.TimeAt(0.1);
            EjectionLeg leg = path.LegAt(0.1);
            double capture = Correction.Capture(leg, cheapest);
            True("Дюна: торможение у дешёвой поправки посчитано", capture > 0.0);
            double limit = cheapest.DeltaV.Length + capture + 3000.0;
            EjectionPlan sooner = Correction.Earliest(leg, cheapest, limit, true);
            EjectionPlan soonest = Correction.Earliest(leg, cheapest, limit + 4000.0, true);
            True("Дюна: быстрее нашлось", sooner != null && soonest != null);
            if (sooner != null && soonest != null)
            {
                True("прибытие раньше дешёвого хотя бы на десятую",
                    sooner.Arrival - burn <= WindowFinder.Gain * (cheapest.Arrival - burn) + 1.0);
                True("поправка с торможением в пределе", sooner.DeltaV.Length + sooner.Capture <= limit * 1.02);
                True("больше предел - раньше прибытие", soonest.Arrival < sooner.Arrival);
            }
            True("без запаса сверх дешёвого - быстрее нет",
                Correction.Earliest(leg, cheapest, cheapest.DeltaV.Length, true) == null);
        }

        /// <summary>
        /// Дешёвая дата прибытия далеко от всех сближений (2026-12-16): проход по датам задачей Ламберта.
        /// В сфере тела отлёта Ньютон без него срывался - тысячи м/с вместо десятков. За сферой эталон
        /// тот же, что в <see cref="CheckCorrectionOffCourse"/>; в сфере числа - из прогона с проходом,
        /// они совпадают с эталоном за сферой с точностью до притяжения тела отлёта.
        /// </summary>
        private static void CheckCorrectionArrivalScan()
        {
            StockBody kerbin = Stock["kerbin"], eve = Stock["eve"], moho = Stock["moho"], jool = Stock["jool"];
            StockBody plock = OuterPlanet("plock", 189000.0, 0.148, 203200.0, 535833706086.0, 0.26, 6.15, 260.0, 50.0, 0.0, 213.0);
            StockBody urlum = OuterPlanet("urlum", 2177000.0, 0.257, 2500000.0, 254317012787.0, 0.045214674, 0.64, 61.0, 0.0,
                5.59607362747192, 422.539999999906);

            ScannedInSphere(kerbin, plock, 0.99, 37.0, "2 261");
            ScannedInSphere(eve, plock, 0.99, 48.0, "2 779");
            ScannedInSphere(eve, urlum, 0.99, 43.0, "2 621");
            ScannedInSphere(moho, plock, 1.01, 63.0, "2 969");
            ScannedInSphere(moho, plock, 1.001, 6.0, "822");
            ScannedInSphere(jool, plock, 1.001, 109.0, "2 483");

            OffCourse(moho, plock, 1.01, AtExit, "2 878");
            OffCourse(eve, plock, 0.99, AtExit, "765");
            OffCourse(jool, plock, 0.99, AtExit, "2 523");
        }

        private static void ScannedInSphere(StockBody from, StockBody target, double factor, double expected, string was)
        {
            FlownPath path = Flown(from, target, factor);
            string title = from.Id + " → " + target.Id + " с разгоном ×" + factor.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ", в сфере";
            EjectionPlan fix = path.Fix(InSphere);
            True(title + ": наведение сошлось", fix != null && fix.Aimed);
            if (fix == null)
            {
                return;
            }
            Near(title + ": поправка, м/с (было " + was + ")", fix.DeltaV.Length, expected, 1.0 + 0.02 * expected);

            double burn = path.TimeAt(InSphere);
            double entry, periapsis;
            True(title + ": после поправки встреча",
                EntryAfter(path.LegAt(InSphere), burn, fix.DeltaV, target, 2.0 * (fix.Arrival - burn), out entry, out periapsis));
            Near(title + ": перицентр у цели после поправки, доля низкой орбиты", periapsis / target.Low, 1.0, 0.2);
        }

        /// <summary>
        /// Разгон с ошибкой: встречи нет. Эталон - самый дешёвый перелёт по Ламберту вокруг плановой
        /// даты, ±15 % пути, точкой цели - её центр. Около перелёта в 180° плоскость пути
        /// переворачивается, цена от момента прибытия идёт зубцами, и золотое сечение, даже с длинным
        /// окном, теряло долину: у Джула к Мохо 1 735 м/с при эталоне 136. Попадание - своё прослеживание.
        /// </summary>
        private static void CheckCorrectionOffCourse()
        {
            OffCourse(Stock["jool"], Stock["moho"], 0.99, AtExit, "10 241");
            OffCourse(Stock["jool"], Stock["moho"], 0.999, AtExit, "9 345");
            OffCourse(Stock["jool"], Stock["kerbin"], 0.99, AtExit, "293");
            OffCourse(Stock["jool"], Stock["duna"], 0.99, AtExit, "379");
            OffCourse(Stock["dres"], Stock["moho"], 0.99, AtExit, "5 974");
            OffCourse(Stock["eeloo"], Stock["moho"], 0.99, AtExit, "28 110");
            OffCourse(Stock["kerbin"], Stock["eve"], 1.01, 0.1, "622");
            OffCourse(Stock["eve"], Stock["duna"], 0.99, 0.1, "327");
            OffCourse(Stock["eve"], Stock["moho"], 1.01, 0.1, "863");

            // Узкая долина: 0,1 суток из 34, рядом ±500 м/с и Ньютон от нуля не сходится.
            OffCourse(Stock["eve"], Stock["moho"], 1.001, 0.1, "550");

            // Дешёвое прибытие на 21 % пути позже сближения, и Ньютон от соседней точки туда не доходит.
            OffCourse(Stock["kerbin"], OuterPlanet("plock", 189000.0, 0.148, 203200.0, 535833706086.0, 0.26, 6.15, 260.0, 50.0, 0.0, 213.0),
                0.99, AtExit, "1 996");
        }

        private static void OffCourse(StockBody from, StockBody target, double factor, double stage, string was)
        {
            FlownPath path = Flown(from, target, factor);
            string title = from.Id + " → " + target.Id + " с разгоном ×" + factor.ToString(System.Globalization.CultureInfo.InvariantCulture);
            EjectionLeg leg = path.LegAt(stage);
            double burn = path.TimeAt(stage);
            double entry, periapsis;
            True(title + ": без поправки встречи нет", !EntryAfter(leg, burn, new Vec3(), target, path.Arrival - burn + 21600.0, out entry, out periapsis));

            EjectionPlan fix = path.Fix(stage);
            True(title + ": наведение сошлось", fix != null && fix.Aimed);
            if (fix == null)
            {
                return;
            }

            Vec3 r, v;
            leg.Parking(burn, out r, out v);
            double ahead = path.Arrival - burn;
            double best = double.MaxValue;
            for (int k = 0; k <= 3000; k++)
            {
                double t = path.Arrival + ahead * (0.3 * k / 3000.0 - 0.15);
                Vec3 tp, tv, v1, v2;
                target.Orbit.StateAt(t, out tp, out tv);
                if (Lambert.Solve(r, tp, t - burn, StockSunMu, Vec3.Cross(r, v), out v1, out v2))
                {
                    best = Math.Min(best, (v1 - v).Length);
                }
            }
            True(string.Format("{0}: поправка не дороже эталона: {1:0} м/с при {2:0} (было {3})", title, fix.DeltaV.Length, best, was),
                fix.DeltaV.Length <= 1.05 * best + 5.0);
            True(title + ": после поправки встреча", EntryAfter(leg, burn, fix.DeltaV, target, 2.0 * (fix.Arrival - burn), out entry, out periapsis));
            // Точка прицеливания считается без притяжения цели на подлёте: у Евы перицентр выходит 910 км при 800.
            Near(title + ": перицентр у цели после поправки, доля низкой орбиты", periapsis / target.Low, 1.0, 0.2);
        }

        /// <summary>
        /// Самое близкое сближение не самое дешёвое. Джул стартует, когда Илу у своего перицентра
        /// рядом с его орбитой: путь с ошибкой 1 % проходит в 11 Гм от неё через 61 сутки, а потом
        /// в 31 Гм через 6 006 суток. По расстоянию бралось первое, 6 500–7 400 м/с, хотя Илу
        /// настигается за 70–80.
        /// <para>
        /// Путь - от узла в 8 394 м/с, каким его строил Ejection.Aim до 2026-11-12. Теперь узел
        /// 2 802 (LaunchChecks.CheckLongExit), но выбор прохода проверяется на том же пути: числа
        /// узла - из черновой модели, R-форматом.
        /// </para>
        /// </summary>
        private static void CheckCorrectionCheapestPass()
        {
            var pinned = new EjectionPlan
            {
                BurnTime = 76732390.33035177,
                DeltaV = new Vec3(-7007.586888040445, -4618.9933521768817, -108.78224724377456),
            };
            foreach (double factor in new[] { 0.99, 1.01 })
            {
                FlownPath path = Flown(Stock["jool"], Stock["eeloo"], factor, pinned);
                foreach (double stage in new[] { InSphere, AtExit })
                {
                    string title = "Джул → Илу, разгон ×" + factor.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        + (stage == InSphere ? ", в сфере" : ", за сферой");
                    EjectionPlan fix = path.Fix(stage);
                    True(title + ": наведение сошлось", fix != null && fix.Aimed);
                    if (fix != null)
                    {
                        Near(title + ": поправка, м/с (было 6 490–7 385)", fix.DeltaV.Length, 75.0, 15.0);
                        True(title + ": прибытие у плановой даты, а не через 60–90 суток",
                            Math.Abs(fix.Arrival - path.Arrival) < 200.0 * 21600.0);
                    }
                }
            }
        }

        /// <summary>
        /// Первый вход в сферу и есть встреча: второй проход игра уже не покажет. Путь вокруг Кербина
        /// с апоцентром 27,6 Мм входит в сферу Муны через 3,3 часа, в 918 км от центра, а на том
        /// же витке проходит мимо неё через 45,7 часа, в 894 км: самый близкий отсчёт - второй.
        /// </summary>
        private static void CheckCorrectionFirstEntry()
        {
            StockBody mun = Stock["mun"];
            const double low = 680000.0;
            double high = 2.3 * mun.Orbit.SemiMajorAxis;
            var orbit = new KeplerOrbit { Mu = KerbinMu, SemiMajorAxis = 0.5 * (low + high), Eccentricity = (high - low) / (high + low) };
            Vec3 r, v;
            orbit.StateAt(0.0, out r, out v);
            const double start = 12519.9;
            var leg = new EjectionLeg
            {
                Parking = delegate(double ut, out Vec3 p, out Vec3 q) { Conic.Propagate(r, v, KerbinMu, ut - start, out p, out q); },
                To = mun.Orbit.StateAt, ToMu = mun.Mu, ToPeriapsis = mun.Low, CenterMu = KerbinMu,
            };
            double burn = start + 600.0;
            EjectionPlan fix = Correction.Plan(leg, burn);
            True("первый вход в сферу: план есть", fix != null && fix.Aimed);
            if (fix != null)
            {
                Near("первый вход в сферу: прибытие через, ч (было 45,7)", (fix.Arrival - burn) / 3600.0, 3.3, 0.5);
                Near("первый вход в сферу: сближение до поправки, км", fix.Closest / 1000.0, 918.0, 1.0);
            }
        }

        /// <summary>
        /// Короткие перелёты не меняются: окно у них и так целый виток пути. Числа - код c122e75,
        /// разгон ×0,999 (у Плоцка автора недобор был 0,1 %), поправка сразу за сферой.
        /// </summary>
        private static void CheckCorrectionShortPaths()
        {
            ShortPath("kerbin", "duna", 3.50, 265.7);
            ShortPath("duna", "kerbin", 1.23, 265.2);
            ShortPath("kerbin", "eve", 4.44, 182.9);
            ShortPath("eve", "kerbin", 5.81, 239.0);
            ShortPath("kerbin", "moho", 3.30, 139.1);
            ShortPath("kerbin", "jool", 3.26, 1558.0);
        }

        private static void ShortPath(string fromId, string targetId, double expected, double arrivalDays)
        {
            FlownPath path = Flown(Stock[fromId], Stock[targetId], 0.999);
            double burn = path.TimeAt(AtExit);
            EjectionPlan fix = path.Fix(AtExit);
            string title = fromId + " → " + targetId + " с недобором 0,1 %";
            True(title + ": наведение сошлось", fix != null && fix.Aimed);
            if (fix != null)
            {
                Near(title + ": поправка та же, м/с", fix.DeltaV.Length, expected, 0.02);
                Near(title + ": прибытие то же, сутки", (fix.Arrival - burn) / 21600.0, arrivalDays, 0.1);
            }
        }

        /// <summary>
        /// Второй, кто ищет сближение, - поправка на пути к спутнику (<see cref="Hohmann.ToTarget"/>).
        /// Встреча на 18-м часу при витке в 17 - за концом окна: прежняя поправка 15 м/с остаётся. С
        /// апоцентром в шесть орбит Муны путь сам входит в её сферу через 186 часов, а окно кончалось на
        /// 77-м: был новый разгон 163 м/с вместо поправки 4.
        /// </summary>
        private static void CheckUnderwayPasses()
        {
            TargetTransfer transfer;
            double from = MunPath(1.10, 0.02, 4.2, out transfer);
            True("к Муне, встреча за концом витка: это поправка", transfer != null && transfer.Underway);
            if (transfer != null)
            {
                Near("к Муне, встреча за концом витка: поправка, м/с", transfer.Departure.DeltaV.Length, 14.9, 0.5);
                Near("к Муне, встреча за концом витка: встреча через, ч", (transfer.ArrivalTime - from) / 3600.0, 18.2, 0.2);
            }

            from = MunPath(6.0, 0.10, 0.0, out transfer);
            True("к Муне с высокой орбиты: это поправка, а не разгон (было 163 м/с)", transfer != null && transfer.Underway);
            if (transfer != null)
            {
                Near("к Муне с высокой орбиты: поправка, м/с", transfer.Departure.DeltaV.Length, 4.2, 0.5);
                Near("к Муне с высокой орбиты: встреча через, ч", (transfer.ArrivalTime - from) / 3600.0, 187.4, 2.0);
            }
        }

        /// <summary>Аппарат на орбите Кербина с апоцентром в <paramref name="apoapsis"/> орбит Муны, доля витка пройдена; возвращает «сейчас».</summary>
        private static double MunPath(double apoapsis, double fraction, double anomaly, out TargetTransfer transfer)
        {
            StockBody mun = Stock["mun"];
            const double low = 680000.0;
            double high = apoapsis * mun.Orbit.SemiMajorAxis;
            double semiMajor = 0.5 * (low + high);
            var orbit = new KeplerOrbit
            {
                Mu = KerbinMu, SemiMajorAxis = semiMajor, Eccentricity = (high - low) / (high + low), Inclination = 0.3, Lan = 10.0,
                ArgumentOfPeriapsis = 20.0, MeanAnomalyAtEpoch = anomaly, Epoch = StockNow,
            };
            double t = StockNow + orbit.Period * fraction;
            Vec3 r, v;
            orbit.StateAt(t, out r, out v);
            if (Hohmann.ToTarget(OrbitShape.Of(r, v, KerbinMu, t), mun.Orbit.StateAt, mun.Mu, mun.Low, mun.Sphere, false, t + 60.0, out transfer)
                != PlanTrouble.None)
            {
                transfer = null;
            }
            return t;
        }

        /// <summary>Внешняя планета OPM: μ = g·R² по её конфигу, сфера - формулой игры.</summary>
        private static StockBody OuterPlanet(string id, double radius, double gee, double low, double semiMajor, double e, double inc, double lan,
            double arg, double anomaly, double epoch)
        {
            double mu = gee * 9.80665 * radius * radius;
            return new StockBody
            {
                Id = id, Mu = mu, Sphere = semiMajor * Math.Pow(mu / StockSunMu, 0.4), Low = low,
                Orbit = new KeplerOrbit
                {
                    Mu = StockSunMu, SemiMajorAxis = semiMajor, Eccentricity = e, Inclination = inc, Lan = lan,
                    ArgumentOfPeriapsis = arg, MeanAnomalyAtEpoch = anomaly, Epoch = epoch,
                },
            };
        }

        private const double InSphere = -2.0;
        private const double AtExit = -1.0;

        /// <summary>Путь после разгона с низкой орбиты: тот же узел окна, импульс умножен на долю.</summary>
        private sealed class FlownPath
        {
            public EjectionPlan Node;
            public double Arrival;
            public double Burn;
            public double Left;
            public double SphereTime;
            public EjectionLeg Inside;
            public EjectionLeg Outside;

            public EjectionLeg LegAt(double stage)
            {
                return stage == InSphere ? Inside : Outside;
            }

            /// <summary>Момент поправки: за 30 минут после разгона, через 3 минуты за сферой или доля пути за ней.</summary>
            public double TimeAt(double stage)
            {
                if (stage == InSphere)
                {
                    return Burn + Math.Min(1800.0, 0.5 * SphereTime);
                }
                return stage == AtExit ? Left + 180.0 : Left + stage * (Arrival - Left);
            }

            public EjectionPlan Fix(double stage)
            {
                return Correction.Plan(LegAt(stage), TimeAt(stage));
            }
        }

        private static FlownPath Flown(StockBody from, StockBody target, double factor)
        {
            return Flown(from, target, factor, null);
        }

        /// <summary>То же, но узел разгона задан (<paramref name="pinned"/>), а не строится <see cref="Ejection.Aim"/>.</summary>
        private static FlownPath Flown(StockBody from, StockBody target, double factor, EjectionPlan pinned)
        {
            double earliest = StockNow + 600.0;
            var transfer = new TransferLeg
            {
                From = from.Orbit, To = target.Orbit, FromMu = from.Mu, FromParkingRadius = from.Low, ToMu = target.Mu, ToParkingRadius = target.Low,
            };
            LaunchWindow window;
            string key = from.Id + ">" + target.Id;
            if (!StockWindows.TryGetValue(key, out window))
            {
                window = WindowFinder.Next(transfer, StockNow);
                StockWindows[key] = window;
            }
            double departure = Math.Max(window.Departure, earliest);
            double arrival = departure + (departure > window.Departure ? WindowFinder.FlightTimeAt(transfer, departure, WindowCost.Total) : window.FlightTime);

            var parking = new KeplerOrbit { Mu = from.Mu, SemiMajorAxis = from.Low };
            var leg = new EjectionLeg
            {
                Parking = parking.StateAt, ParkingPeriod = parking.Period, FromMu = from.Mu, FromSphere = from.Sphere, From = from.Orbit.StateAt,
                To = target.Orbit.StateAt, ToMu = target.Mu, ToPeriapsis = target.Low, CenterMu = StockSunMu,
            };
            EjectionTrouble trouble;
            EjectionPlan node = pinned ?? Ejection.Aim(leg, departure, arrival, earliest, out trouble);

            Vec3 r, v;
            parking.StateAt(node.BurnTime, out r, out v);
            Vec3 after = v + node.DeltaV * factor;
            double burn = node.BurnTime;
            double exit = Conic.TimeToRadius(r, after, from.Mu, from.Sphere);
            Vec3 rx, vx, body, bodySpeed;
            Conic.Propagate(r, after, from.Mu, exit, out rx, out vx);
            from.Orbit.StateAt(burn + exit, out body, out bodySpeed);
            Vec3 sunR = body + rx, sunV = bodySpeed + vx;
            double left = burn + exit;
            return new FlownPath
            {
                Node = node, Arrival = arrival, Burn = burn, Left = left, SphereTime = exit,
                Inside = new EjectionLeg
                {
                    Parking = delegate(double ut, out Vec3 p, out Vec3 q) { Conic.Propagate(r, after, from.Mu, ut - burn, out p, out q); },
                    FromMu = from.Mu, FromSphere = from.Sphere, From = from.Orbit.StateAt,
                    To = target.Orbit.StateAt, ToMu = target.Mu, ToPeriapsis = target.Low, CenterMu = StockSunMu,
                },
                Outside = new EjectionLeg
                {
                    Parking = delegate(double ut, out Vec3 p, out Vec3 q) { Conic.Propagate(sunR, sunV, StockSunMu, ut - left, out p, out q); },
                    To = target.Orbit.StateAt, ToMu = target.Mu, ToPeriapsis = target.Low, CenterMu = StockSunMu,
                },
            };
        }

        /// <summary>
        /// Первый вход в сферу цели после импульса - без домена поиска: шаг не больше времени, за
        /// которое при нынешней относительной скорости можно дойти до границы. Перицентр - от входа.
        /// </summary>
        private static bool EntryAfter(EjectionLeg leg, double burn, Vec3 dv, StockBody target, double span, out double entry, out double periapsis)
        {
            entry = double.NaN;
            periapsis = double.NaN;
            Vec3 r, v;
            leg.Parking(burn, out r, out v);
            v = v + dv;
            double start = burn;
            if (leg.From != null)
            {
                double exit = Conic.TimeToRadius(r, v, leg.FromMu, leg.FromSphere);
                Vec3 rx, vx, body, bodySpeed;
                Conic.Propagate(r, v, leg.FromMu, exit, out rx, out vx);
                leg.From(burn + exit, out body, out bodySpeed);
                start = burn + exit;
                r = body + rx;
                v = bodySpeed + vx;
            }

            double t = start;
            double end = burn + span;
            double least = target.Sphere / 100000.0;
            while (t < end)
            {
                Vec3 p, q, tp, tv;
                Conic.Propagate(r, v, leg.CenterMu, t - start, out p, out q);
                target.Orbit.StateAt(t, out tp, out tv);
                double gap = (p - tp).Length;
                if (gap <= target.Sphere)
                {
                    double lo = Math.Max(start, t - 2.0 * least), hi = t;
                    for (int i = 0; i < 50; i++)
                    {
                        double mid = 0.5 * (lo + hi);
                        Conic.Propagate(r, v, leg.CenterMu, mid - start, out p, out q);
                        target.Orbit.StateAt(mid, out tp, out tv);
                        if ((p - tp).Length > target.Sphere)
                        {
                            lo = mid;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }
                    entry = hi;
                    Conic.Propagate(r, v, leg.CenterMu, entry - start, out p, out q);
                    target.Orbit.StateAt(entry, out tp, out tv);
                    periapsis = Conic.Periapsis(p - tp, q - tv, target.Mu);
                    return true;
                }
                t += Math.Max(least, Math.Min(0.45 * (gap - target.Sphere) / Math.Max(1.0, (q - tv).Length), 0.02 * target.Orbit.Period));
            }
            return false;
        }
    }
}
