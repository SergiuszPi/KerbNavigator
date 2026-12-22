using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Всё, что нужно возврату к планете (<see cref="PlanetReturn"/>). Оси - орбит игры.</summary>
    public sealed class HomeLeg
    {
        /// <summary>Аппарат вокруг центра - того же тела, вокруг которого обращается планета.</summary>
        public OrbitState Vessel;

        /// <summary>Параметр центра.</summary>
        public double CenterMu;

        /// <summary>Планета: орбита вокруг центра, её период, параметр и радиус сферы влияния.</summary>
        public OrbitState Planet;
        public double PlanetPeriod;
        public double PlanetMu;
        public double PlanetSphere;

        /// <summary>Перицентр у планеты, на который целимся, м от центра.</summary>
        public double Periapsis;
    }

    /// <summary>Строка таблицы возврата: от быстрого и дорогого к самому дешёвому.</summary>
    public enum HomeKind
    {
        Fast,
        Middle,
        Thrifty,
        Cheapest,
    }

    /// <summary>Вариант возврата (<see cref="PlanetReturn.Plan"/>).</summary>
    public sealed class HomeOption
    {
        public HomeKind Kind;

        /// <summary>Дороже самого дешёвого на столько, м/с.</summary>
        public double Extra;

        /// <summary>Узел: когда и импульс в осях орбит, м/с.</summary>
        public double BurnTime;
        public Vec3 DeltaV;

        /// <summary>
        /// Вход в сферу планеты, перицентр у неё (м от центра) и скорость
        /// относительно неё на входе - по коническим сечениям, как у игры.
        /// </summary>
        public double Entry;
        public double Periapsis;
        public double Speed;

        /// <summary>Путь входит в сферу, перицентр - заданный.</summary>
        public bool Aimed;
    }

    /// <summary>
    /// Возврат к планете (2026-11-01). Станция автора вышла из сферы Кербина
    /// на орбиту вокруг Солнца, почти такую же, как у Кербина, и игра
    /// строила гомановский переход через 10 лет: окно Гомана между почти
    /// одинаковыми орбитами бывает раз в синодический период. Вернуться можно
    /// и раньше, но дороже: цена - почти вся скорость, с которой аппарат
    /// уходит от планеты, и чем дольше лететь назад, тем меньше к ней надбавка.
    /// <list type="bullet">
    /// <item>Сроки до трёх четвертей года - перебор как у пусковых окон, только
    /// старт - сам аппарат: момент узла (четверть года планеты) и срок
    /// перелёта, в каждой точке - задача Ламберта до центра планеты, цена -
    /// разность скоростей в начале. Для каждого срока (<see cref="Shares"/>)
    /// лучшее уточняется мелкой сеткой.</item>
    /// <item>Год и два - через виток (<see cref="Lap"/>): там угол перелёта
    /// подходит к 360°, и задача Ламберта на одно обращение вырождается, а
    /// дешевле всего именно там (проверки: со станции автора 357 м/с за ¾
    /// года и около 285 за год с четвертью). Начало - скорость планеты в
    /// точке аппарата, круговая по её ходу: аппарат стоит рядом с ней и через
    /// год приходит туда же; от него Ньютон доводит до встречи.</item>
    /// </list>
    /// Лучшее наводится по коническим сечениям: мимо центра на прицельное
    /// расстояние, облёт прямой (<see cref="Aiming.Refine"/>), перицентр - от
    /// первого входа в сферу, как у игры (<see cref="Entry"/>).
    /// </summary>
    public static class PlanetReturn
    {
        /// <summary>
        /// Где искать самое дешёвое - доли года планеты: у Кербина 53, 107, 213
        /// и 320 суток - Ламбертом; полтора и два с четвертью года - через один
        /// и два витка. До 2026-12-22 это были и строки окна: «53 суток» читалось
        /// как время возврата, хотя вход в сферу мог быть через 46 минут, а
        /// быстрых вариантов дороже на десятки м/с не было вовсе.
        /// </summary>
        private static readonly double[] Shares = { 0.125, 0.25, 0.5, 0.75, 1.25, 2.25 };

        /// <summary>Сроки до этой доли года - Ламбертом; дальше - через витки (<see cref="Lap"/>).</summary>
        private const double LambertShare = 0.75;

        /// <summary>Прибытие через виток ищется в пределах этой доли года от целого числа витков.</summary>
        private const double LapSpan = 0.15;
        private const int LapSamples = 12;
        private const int LapSteps = 20;

        /// <summary>
        /// На какую долю строка может быть дороже самого дешёвого, по порядку
        /// <see cref="HomeKind"/>: в своём пределе берётся самый ранний вход.
        /// Выделена по умолчанию <see cref="HomeKind.Middle"/> (выбор автора).
        /// </summary>
        public static readonly double[] Overpay = { 0.6, 0.25, 0.05 };

        /// <summary>Поиск быстрых вариантов: сроки перелёта по логарифму от часа и деления отрезка.</summary>
        private const int QuickFlights = 40;
        private const double QuickShortest = 3600.0;
        private const int QuickHalves = 14;

        /// <summary>Наведённая цена выше Ламбертовой не больше чем в столько раз - наводить стоит.</summary>
        private const double AimMargin = 1.15;

        /// <summary>Строки с входом ближе этого, с, - одна и та же.</summary>
        private const double SameEntry = 60.0;

        /// <summary>Перицентр точнее этой доли - сошлось: у Кербина 635 м.</summary>
        public const double Precision = 1e-3;

        private const int Departures = 24;
        private const double DepartureShare = 0.25;
        private const int Flights = 64;
        private const double ShortestFlight = 0.02;
        private const int Zooms = 4;
        private const int ZoomSteps = 4;
        private const int PeriapsisPasses = 6;
        private const int Steps = 12;
        private const double Probe = 0.01;

        /// <summary>Цены, различающиеся меньше чем на столько, м/с, равны: из них берётся ранний вход.</summary>
        private const double WorthWaiting = 1.0;

        private struct Cell
        {
            public double Cost;
            public double Burn;
            public double Flight;
        }

        /// <summary>
        /// Строки таблицы, от быстрой к самой дешёвой (<see cref="HomeKind"/>).
        /// Строка, которая входит не раньше следующей, не показывается. Пусто - к
        /// планете не навестись.
        /// </summary>
        public static List<HomeOption> Plan(HomeLeg leg, double earliest)
        {
            var options = new List<HomeOption>();
            double year = leg.PlanetPeriod;
            if (!(year > 0.0) || leg.CenterMu <= 0.0)
            {
                return options;
            }

            var best = new Cell[Shares.Length];
            for (int k = 0; k < best.Length; k++)
            {
                best[k].Cost = double.MaxValue;
            }

            double longest = LambertShare * year;
            double shortest = ShortestFlight * year;
            double burnStep = DepartureShare * year / Departures;
            double flightStep = (longest - shortest) / Flights;
            for (int i = 0; i <= Departures; i++)
            {
                for (int j = 0; j <= Flights; j++)
                {
                    Consider(leg, earliest, year, earliest + i * burnStep, shortest + j * flightStep, best, -1);
                }
            }

            // Мелкая сетка вокруг лучшего у каждого срока: ±шаг, затем вдвое уже.
            for (int k = 0; k < best.Length && Shares[k] <= LambertShare; k++)
            {
                double wb = burnStep;
                double wf = flightStep;
                for (int z = 0; z < Zooms && best[k].Cost < double.MaxValue; z++)
                {
                    Cell centre = best[k];
                    for (int a = -ZoomSteps; a <= ZoomSteps; a++)
                    {
                        for (int b = -ZoomSteps; b <= ZoomSteps; b++)
                        {
                            Consider(leg, earliest, year, centre.Burn + a * wb / ZoomSteps,
                                centre.Flight + b * wf / ZoomSteps, best, k);
                        }
                    }
                    wb *= 0.5;
                    wf *= 0.5;
                }
            }

            // Наведённые кандидаты: лучшие по Ламберту и через витки. Срок
            // берёт самого дешёвого из тех, кто входит в сферу до его конца.
            var candidates = new List<HomeOption>();
            for (int k = 0; k < best.Length && Shares[k] <= LambertShare; k++)
            {
                if (best[k].Cost < double.MaxValue)
                {
                    Add(candidates, Aim(leg, best[k]));
                }
            }
            for (int laps = 1; laps <= 2; laps++)
            {
                Add(candidates, Lap(leg, earliest, laps));
            }

            double cheapest = double.MaxValue;
            foreach (HomeOption candidate in candidates)
            {
                cheapest = Math.Min(cheapest, candidate.DeltaV.Length);
            }
            if (cheapest >= double.MaxValue)
            {
                return options;
            }

            // Самое дешёвое: из равных по цене - ранний вход.
            HomeOption next = Earliest(candidates, cheapest + WorthWaiting);
            next.Kind = HomeKind.Cheapest;
            options.Add(next);
            for (int kind = Overpay.Length - 1; kind >= 0; kind--)
            {
                double limit = cheapest * (1.0 + Overpay[kind]);
                HomeOption pick = Earliest(candidates, limit);
                HomeOption quick = Quick(leg, earliest, limit, pick);
                if (quick.Entry > next.Entry - SameEntry)
                {
                    continue;
                }
                // Копия: тот же кандидат мог уже стать другой строкой.
                next = new HomeOption
                {
                    Kind = (HomeKind)kind,
                    BurnTime = quick.BurnTime,
                    DeltaV = quick.DeltaV,
                    Entry = quick.Entry,
                    Periapsis = quick.Periapsis,
                    Speed = quick.Speed,
                    Aimed = true,
                };
                options.Insert(0, next);
            }
            foreach (HomeOption option in options)
            {
                option.Extra = Math.Max(0.0, option.DeltaV.Length - cheapest);
            }
            return options;
        }

        private static HomeOption Earliest(List<HomeOption> candidates, double limit)
        {
            HomeOption pick = null;
            foreach (HomeOption candidate in candidates)
            {
                if (candidate.DeltaV.Length <= limit && (pick == null || candidate.Entry < pick.Entry))
                {
                    pick = candidate;
                }
            }
            return pick;
        }

        /// <summary>
        /// Самый ранний вход не дороже <paramref name="limit"/>: по моментам узла
        /// (они же, что у сетки) - сроки перелёта от коротких, первый
        /// уложившийся в цену уточняется делением. Узел позже уже найденного входа
        /// не нужен - так у только что вышедшего из сферы перебирается один узел.
        /// </summary>
        private static HomeOption Quick(HomeLeg leg, double earliest, double limit, HomeOption best)
        {
            double year = leg.PlanetPeriod;
            double burnStep = DepartureShare * year / Departures;
            double growth = Math.Pow(LambertShare * year / QuickShortest, 1.0 / QuickFlights);
            for (int i = 0; i <= Departures; i++)
            {
                double burn = earliest + i * burnStep;
                if (burn >= best.Entry)
                {
                    break;
                }
                double shorter = 0.0;
                double flight = QuickShortest;
                for (int j = 0; j <= QuickFlights; j++, shorter = flight, flight *= growth)
                {
                    HomeOption found = Within(leg, burn, flight, limit);
                    if (found == null)
                    {
                        continue;
                    }
                    double lo = shorter;
                    double hi = flight;
                    for (int half = 0; half < QuickHalves; half++)
                    {
                        double mid = 0.5 * (lo + hi);
                        HomeOption closer = Within(leg, burn, mid, limit);
                        if (closer == null)
                        {
                            lo = mid;
                        }
                        else
                        {
                            hi = mid;
                            found = closer;
                        }
                    }
                    if (found.Entry < best.Entry)
                    {
                        best = found;
                    }
                    break;
                }
            }
            return best;
        }

        /// <summary>Наведённый вариант с этими узлом и сроком, если он не дороже <paramref name="limit"/>, иначе <c>null</c>.</summary>
        private static HomeOption Within(HomeLeg leg, double burn, double flight, double limit)
        {
            Vec3 dv;
            if (flight <= 0.0 || Cost(leg, burn, flight, out dv) > limit * AimMargin)
            {
                return null;
            }
            Vec3 r1, v1;
            leg.Vessel(burn, out r1, out v1);
            HomeOption option = Finish(leg, burn, burn + flight, r1, v1, dv);
            return option != null && option.Aimed && option.DeltaV.Length <= limit ? option : null;
        }

        private static void Add(List<HomeOption> candidates, HomeOption option)
        {
            if (option != null && option.Aimed)
            {
                candidates.Add(option);
            }
        }

        /// <summary>
        /// Возврат через <paramref name="laps"/> витков, узел - сразу. Начало -
        /// круговая скорость в точке аппарата по ходу планеты: так аппарат
        /// стоит рядом с ней, и через год возвращается почти туда же. Прибытие
        /// перебирается в пределах <see cref="LapSpan"/> года от целого числа
        /// витков - от середины в обе стороны, каждое следующее от решения
        /// соседнего, - и уточняется золотым сечением; в каждой точке -
        /// наведение <see cref="Aiming.Refine"/>.
        /// </summary>
        private static HomeOption Lap(HomeLeg leg, double earliest, int laps)
        {
            double year = leg.PlanetPeriod;
            double burn = earliest;
            Vec3 r1, v1, pr, pv;
            leg.Vessel(burn, out r1, out v1);
            leg.Planet(burn, out pr, out pv);
            Vec3 ahead = Vec3.Cross(Vec3.Cross(pr, pv), r1);
            if (ahead.Length <= 0.0)
            {
                return null;
            }
            Vec3 guess = ahead * (Math.Sqrt(leg.CenterMu / r1.Length) / ahead.Length) - v1;

            double centre = burn + laps * year;
            double step = LapSpan * year / (LapSamples / 2);
            double bestCost = double.MaxValue;
            double bestArrival = double.NaN;
            Vec3 bestDv = guess;
            for (int side = 0; side < 2; side++)
            {
                Vec3 warm = guess;
                for (int i = side; i <= LapSamples / 2; i++)
                {
                    double arrival = centre + (side == 0 ? i : -i) * step;
                    Vec3 dv = warm;
                    double cost = LapCost(leg, burn, arrival, r1, v1, ref dv);
                    if (cost >= double.MaxValue)
                    {
                        continue;
                    }
                    warm = dv;
                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestArrival = arrival;
                        bestDv = dv;
                    }
                }
            }
            if (double.IsNaN(bestArrival))
            {
                return null;
            }

            double lo = bestArrival - step;
            double hi = bestArrival + step;
            for (int i = 0; i < LapSteps; i++)
            {
                double a1 = lo + 0.382 * (hi - lo);
                double a2 = lo + 0.618 * (hi - lo);
                Vec3 dv1 = bestDv;
                Vec3 dv2 = bestDv;
                double cost1 = LapCost(leg, burn, a1, r1, v1, ref dv1);
                double cost2 = LapCost(leg, burn, a2, r1, v1, ref dv2);
                if (cost1 < bestCost)
                {
                    bestCost = cost1;
                    bestArrival = a1;
                    bestDv = dv1;
                }
                if (cost2 < bestCost)
                {
                    bestCost = cost2;
                    bestArrival = a2;
                    bestDv = dv2;
                }
                if (cost1 < cost2)
                {
                    hi = a2;
                }
                else
                {
                    lo = a1;
                }
            }
            return Finish(leg, burn, bestArrival, r1, v1, bestDv);
        }

        /// <summary>Цена прибытия через виток к моменту <paramref name="arrival"/>: наведение уточняет <paramref name="dv"/>; не сошлось - <c>double.MaxValue</c>.</summary>
        private static double LapCost(HomeLeg leg, double burn, double arrival, Vec3 r1, Vec3 v1, ref Vec3 dv)
        {
            EjectionLeg aim = AimLeg(leg);
            Vec3 tr, tv;
            leg.Planet(arrival, out tr, out tv);
            Vec3 trial = dv;
            double miss = Aiming.Refine(aim, burn, r1, v1, arrival, Vec3.Cross(tr, tv), ref trial);
            if (!Aiming.Converged(aim, miss))
            {
                return double.MaxValue;
            }
            dv = trial;
            return dv.Length;
        }

        private static EjectionLeg AimLeg(HomeLeg leg)
        {
            return new EjectionLeg
            {
                Parking = leg.Vessel,
                To = leg.Planet,
                ToMu = leg.PlanetMu,
                ToPeriapsis = leg.Periapsis,
                CenterMu = leg.CenterMu,
            };
        }

        /// <summary>Какая строка выделена сразу: средняя, а её нет - следующая дешевле. Пусто - −1.</summary>
        public static int Default(List<HomeOption> options)
        {
            if (options == null)
            {
                return -1;
            }
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].Kind >= HomeKind.Middle)
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Точка сетки: цена по Ламберту и в какие сроки она укладывается.
        /// <paramref name="only"/> не меньше нуля - только этот срок.
        /// </summary>
        private static void Consider(HomeLeg leg, double earliest, double year, double burn, double flight,
            Cell[] best, int only)
        {
            if (burn < earliest || flight <= 0.0)
            {
                return;
            }
            Vec3 dv;
            double cost = Cost(leg, burn, flight, out dv);
            if (cost >= double.MaxValue)
            {
                return;
            }
            double arrival = burn + flight - earliest;
            for (int k = 0; k < best.Length; k++)
            {
                if ((only < 0 || only == k) && arrival <= Shares[k] * year && cost < best[k].Cost)
                {
                    best[k] = new Cell { Cost = cost, Burn = burn, Flight = flight };
                }
            }
        }

        /// <summary>Импульс по Ламберту до центра планеты; решения нет - <c>double.MaxValue</c>.</summary>
        private static double Cost(HomeLeg leg, double burn, double flight, out Vec3 dv)
        {
            dv = new Vec3();
            Vec3 r1, v1, r2, v2, w1, w2;
            leg.Vessel(burn, out r1, out v1);
            leg.Planet(burn + flight, out r2, out v2);
            if (!Lambert.Solve(r1, r2, flight, leg.CenterMu, Vec3.Cross(r1, v1), out w1, out w2))
            {
                return double.MaxValue;
            }
            dv = w1 - v1;
            double cost = dv.Length;
            return double.IsNaN(cost) ? double.MaxValue : cost;
        }

        /// <summary>Наведение лучшего по Ламберту: от его импульса - <see cref="Finish"/>.</summary>
        private static HomeOption Aim(HomeLeg leg, Cell cell)
        {
            Vec3 r1, v1, dv;
            leg.Vessel(cell.Burn, out r1, out v1);
            Cost(leg, cell.Burn, cell.Flight, out dv);
            return Finish(leg, cell.Burn, cell.Burn + cell.Flight, r1, v1, dv);
        }

        /// <summary>
        /// Наведение к моменту <paramref name="arrival"/>: мимо центра на
        /// прицельное расстояние, облёт прямой; перицентр от входа в сферу
        /// подгоняется сначала масштабом прицела, как у гомановского перехода
        /// к телу, затем - шагами Ньютона наименьшей длины по нему самому: у
        /// медленного подлёта прицельное расстояние «с бесконечности» с ним
        /// расходится сильно.
        /// </summary>
        private static HomeOption Finish(HomeLeg leg, double burn, double arrival, Vec3 r1, Vec3 v1, Vec3 dv)
        {
            Vec3 tr, tv;
            leg.Planet(arrival, out tr, out tv);
            Vec3 north = Vec3.Cross(tr, tv);
            EjectionLeg aim = AimLeg(leg);
            double miss = Aiming.Refine(aim, burn, r1, v1, arrival, north, ref dv);
            if (!Aiming.Converged(aim, miss))
            {
                return null;
            }
            for (int pass = 0; pass < PeriapsisPasses; pass++)
            {
                double gap = Gap(leg, burn, arrival, r1, v1, dv);
                double periapsis = gap + leg.Periapsis;
                if (double.IsNaN(gap) || periapsis <= 0.0 || Math.Abs(gap) <= Precision * leg.Periapsis)
                {
                    break;
                }
                aim.ToPeriapsis *= leg.Periapsis / periapsis;
                Vec3 trial = dv;
                if (!Aiming.Converged(aim, Aiming.Refine(aim, burn, r1, v1, arrival, north, ref trial)))
                {
                    break;
                }
                dv = trial;
            }
            RefinePeriapsis(leg, burn, arrival, r1, v1, ref dv);

            var option = new HomeOption { BurnTime = burn, DeltaV = dv, Entry = double.NaN, Periapsis = double.NaN };
            double entry;
            Vec3 position, velocity;
            if (Entry(leg, r1, v1 + dv, burn, arrival, out entry, out position, out velocity))
            {
                option.Entry = entry;
                option.Periapsis = Conic.Periapsis(position, velocity, leg.PlanetMu);
                option.Speed = velocity.Length;
                option.Aimed = Math.Abs(option.Periapsis - leg.Periapsis) <= Precision * leg.Periapsis;
            }
            return option;
        }

        /// <summary>Невязка перицентра от входа в сферу, м; в сферу не входит - <c>NaN</c>.</summary>
        private static double Gap(HomeLeg leg, double burn, double arrival, Vec3 r1, Vec3 v1, Vec3 dv)
        {
            double entry;
            Vec3 position, velocity;
            if (!Entry(leg, r1, v1 + dv, burn, arrival, out entry, out position, out velocity))
            {
                return double.NaN;
            }
            return Conic.Periapsis(position, velocity, leg.PlanetMu) - leg.Periapsis;
        }

        /// <summary>Перицентр - шагами Ньютона наименьшей длины по трём составляющим импульса; шаг хуже - пополам.</summary>
        private static void RefinePeriapsis(HomeLeg leg, double burn, double arrival, Vec3 r1, Vec3 v1, ref Vec3 dv)
        {
            double gap = Gap(leg, burn, arrival, r1, v1, dv);
            if (double.IsNaN(gap))
            {
                return;
            }
            var basis = new[] { new Vec3(1.0, 0.0, 0.0), new Vec3(0.0, 1.0, 0.0), new Vec3(0.0, 0.0, 1.0) };
            for (int step = 0; step < Steps && Math.Abs(gap) > Precision * leg.Periapsis; step++)
            {
                var grad = new Vec3();
                for (int k = 0; k < 3; k++)
                {
                    double moved = Gap(leg, burn, arrival, r1, v1, dv + basis[k] * Probe);
                    if (double.IsNaN(moved))
                    {
                        return;
                    }
                    grad = grad + basis[k] * ((moved - gap) / Probe);
                }
                double norm = Vec3.Dot(grad, grad);
                if (norm < 1e-12)
                {
                    return;
                }
                Vec3 change = grad * (-gap / norm);
                bool better = false;
                for (int half = 0; half < 10 && !better; half++)
                {
                    double next = Gap(leg, burn, arrival, r1, v1, dv + change);
                    if (!double.IsNaN(next) && Math.Abs(next) < Math.Abs(gap))
                    {
                        dv = dv + change;
                        gap = next;
                        better = true;
                    }
                    change = change * 0.5;
                }
                if (!better)
                {
                    return;
                }
            }
        }

        /// <summary>Точек пути, по которым ищется первый вход в сферу.</summary>
        private const int EntrySamples = 128;

        /// <summary>
        /// Первый вход в сферу планеты на пути вокруг центра от узла до
        /// прибытия: точками - первая внутри, затем делением отрезка до неё;
        /// положение и скорость - уже относительно планеты. Только делением,
        /// как <see cref="Hohmann.EntryPeriapsis"/>, нельзя: аппарат, едва
        /// вышедший из сферы, в первые же часы может зайти в неё снова, и
        /// деление нашло бы не тот вход (проверки: станция автора в сохранении -
        /// в 600 км от границы). Сам узел за вход не считается. В сферу до
        /// прибытия не заходит - <c>false</c>.
        /// </summary>
        private static bool Entry(HomeLeg leg, Vec3 r0, Vec3 v0, double departure, double arrival,
            out double time, out Vec3 position, out Vec3 velocity)
        {
            time = double.NaN;
            position = new Vec3();
            velocity = new Vec3();
            Vec3 r, v, at, atSpeed;
            double flight = arrival - departure;
            double lo = 0.0;
            double hi = double.NaN;
            for (int k = 1; k <= EntrySamples; k++)
            {
                double t = flight * k / EntrySamples;
                Conic.Propagate(r0, v0, leg.CenterMu, t, out r, out v);
                leg.Planet(departure + t, out at, out atSpeed);
                if ((r - at).Length <= leg.PlanetSphere)
                {
                    hi = t;
                    break;
                }
                lo = t;
            }
            if (double.IsNaN(hi))
            {
                return false;
            }

            for (int i = 0; i < 50; i++)
            {
                double mid = 0.5 * (lo + hi);
                Conic.Propagate(r0, v0, leg.CenterMu, mid, out r, out v);
                leg.Planet(departure + mid, out at, out atSpeed);
                if ((r - at).Length > leg.PlanetSphere)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }
            Conic.Propagate(r0, v0, leg.CenterMu, hi, out r, out v);
            leg.Planet(departure + hi, out at, out atSpeed);
            time = departure + hi;
            position = r - at;
            velocity = v - atSpeed;
            return true;
        }
    }
}
