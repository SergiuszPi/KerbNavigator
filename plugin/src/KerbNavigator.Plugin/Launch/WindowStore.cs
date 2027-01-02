using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Пусковые окна для обеих вкладок: Kerb Window Finder и Kerb Path Finder
    /// берут их отсюда (2026-10-26). Одно окно считается один раз, и числа на
    /// вкладках совпадают - посчитанные порознь, они расходились бы на метр в
    /// секунду из-за разного «сейчас» у поиска.
    /// <para>
    /// Поиск окна - тысячи задач Ламберта, десятки и сотни миллисекунд на
    /// пару. Он идёт в пуле потоков, до <see cref="Threads"/> пар сразу (с 2026-12-17; по одной «считаю...»
    /// висело секундами): кадр игры не ждёт.
    /// Потоку отдаются только объекты домена, собранные заранее, - к типам
    /// игры он не прикасается. Найденное окно хранится, пока не закроется или
    /// пока время не пойдёт назад (загрузка сохранения).
    /// </para>
    /// <para>
    /// Очередь - порядок просьб: вкладки каждый кадр просят нужные им окна по
    /// важности, и первые недостающие уходят в потоки, когда те свободны.
    /// </para>
    /// </summary>
    internal static class WindowStore
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Найденное окно. <c>Window == null</c> - окна нет, искать снова незачем.</summary>
        internal sealed class Entry
        {
            public LaunchWindow Window;

            /// <summary>Окно не раньше заданного момента, а не ближайшее от «сейчас».</summary>
            public bool Later;

            /// <summary>Когда считали - по часам игры.</summary>
            public double ComputedAt;

            /// <summary>У быстрого окна - экономное, от которого его искали: сменилось то - искать заново.</summary>
            public LaunchWindow Economy;
        }

        /// <summary>Поиск окна одной пары в пуле потоков.</summary>
        private sealed class Job
        {
            public string Key;
            public int Generation;
            public TransferLeg Leg;
            public WindowCost Cost;
            public double Start;
            public double Clock;
            public bool Later;
            public LaunchWindow Economy;
            public double Limit;
            public LaunchWindow Result;
            public string Error;

            // volatile: запись результата видна главному потоку раньше флага.
            private volatile bool _done;

            public bool Done
            {
                get { return _done; }
            }

            public void Run(object state)
            {
                try
                {
                    Result = Economy == null
                        ? WindowFinder.Later(Leg, Clock, Start, Cost)
                        : WindowFinder.Fast(Leg, Clock, Start, Economy, new[] { Limit }, Cost)[0];
                }
                catch (Exception e)
                {
                    Error = e.ToString();
                }
                _done = true;
            }
        }

        private static readonly Dictionary<string, Entry> Windows = new Dictionary<string, Entry>();
        private static readonly List<Job> Jobs = new List<Job>();

        /// <summary>Два ядра оставлены игре; больше четырёх поисков разом не нужно: окон всего десятка два.</summary>
        private static readonly int Threads = Math.Max(1, Math.Min(4, Environment.ProcessorCount - 2));

        /// <summary>Номер игры: окно, досчитанное после выхода в главное меню, - про прежнюю систему.</summary>
        private static int _generation;

        private static Dictionary<string, LaunchBody> _bodies;

        /// <summary>Имя тела в нижнем регистре → имя игры: у Path Finder тела так и называются.</summary>
        private static Dictionary<string, string> _ids;

        /// <summary>Растёт с каждым найденным окном - вкладкам пора пересобрать надписи.</summary>
        public static int Version { get; private set; }

        /// <summary>
        /// Выход в главное меню - конец игры: следующая может быть с другим
        /// планетным паком и другим временем.
        /// </summary>
        public static void Reset()
        {
            _generation++;
            Windows.Clear();
            _bodies = null;
            _ids = null;
            Version++;
        }

        /// <summary>Тела игры для поиска окон - снимок на всю игру. <c>null</c> - игра ещё не готова.</summary>
        public static Dictionary<string, LaunchBody> Bodies()
        {
            if (_bodies != null || !LaunchScan.Ready)
            {
                return _bodies;
            }

            Dictionary<string, LaunchBody> bodies;
            try
            {
                bodies = LaunchScan.Bodies();
            }
            catch (Exception e)
            {
                Debug.LogWarning(Tag + " тела для окон запуска не собрались: " + e);
                return null;
            }
            if (bodies.Count == 0)
            {
                return null;
            }

            _bodies = bodies;
            _ids = new Dictionary<string, string>();
            foreach (string id in bodies.Keys)
            {
                _ids[id.ToLowerInvariant()] = id;
            }
            return _bodies;
        }

        /// <summary>Забрать досчитанные окна. Можно звать сколько угодно раз за кадр.</summary>
        public static void Pump()
        {
            for (int i = Jobs.Count - 1; i >= 0; i--)
            {
                Job job = Jobs[i];
                if (!job.Done)
                {
                    continue;
                }

                Jobs.RemoveAt(i);
                if (job.Generation != _generation)
                {
                    continue;
                }

                if (job.Error != null)
                {
                    Debug.LogWarning(Tag + " окно " + job.Key + " не посчиталось: " + job.Error);
                }
                Windows[job.Key] = new Entry
                {
                    Window = job.Result, Later = job.Later, ComputedAt = job.Clock, Economy = job.Economy,
                };
                Version++;
            }
        }

        /// <summary>Окно по ключу как есть, даже устаревшее; <c>null</c> - не считали.</summary>
        public static Entry Find(string key)
        {
            Entry entry;
            return key != null && Windows.TryGetValue(key, out entry) ? entry : null;
        }

        /// <summary>
        /// Ближайшее окно пары: найдено и действует - <c>true</c>. Нет - уходит
        /// в поток, если тот свободен, и <c>false</c>.
        /// </summary>
        public static bool Want(string key, TransferRoute route, WindowCost cost, double now)
        {
            return Want(key, route, cost, now, now);
        }

        /// <summary>Окно пары с отлётом не раньше <paramref name="notBefore"/>.</summary>
        public static bool Want(string key, TransferRoute route, WindowCost cost, double now, double notBefore)
        {
            if (key == null)
            {
                return false;
            }

            Pump();
            Entry entry;
            if (Windows.TryGetValue(key, out entry) && Fresh(entry, now))
            {
                return true;
            }
            if (Jobs.Count >= Threads || Jobs.Exists(j => j.Key == key && j.Generation == _generation))
            {
                return false;
            }

            TransferLeg leg = LaunchScan.Leg(route);
            if (leg == null)
            {
                Windows[key] = new Entry { ComputedAt = now };
                Version++;
                return true;
            }

            bool later = notBefore > now;
            var job = new Job
            {
                Key = key, Generation = _generation, Leg = leg, Cost = cost,
                Start = later ? notBefore : now, Clock = now, Later = later,
            };
            Jobs.Add(job);
            ThreadPool.QueueUserWorkItem(job.Run);
            return false;
        }

        /// <summary>
        /// Ключ быстрого окна (2026-12-23): ключ экономного и предел. Предел - вниз до десятка м/с: иначе каждое дрожание
        /// цены на доли метра было бы новым поиском.
        /// </summary>
        public static string FastKey(string economyKey, double limit, WindowCost by)
        {
            return economyKey + "~" + RoundLimit(limit).ToString(CultureInfo.InvariantCulture)
                   + (by == WindowCost.Ejection ? "e" : "");
        }

        private static double RoundLimit(double limit)
        {
            return 10.0 * Math.Floor(limit / 10.0);
        }

        /// <summary>
        /// Самый короткий перелёт не дороже <paramref name="limit"/>. <c>true</c> - посчитан, окно - в
        /// <paramref name="entry"/>; его окно <c>null</c> - заметно быстрее экономного не долететь.
        /// </summary>
        public static bool WantFast(string key, TransferRoute route, LaunchWindow economy, double limit, WindowCost by,
            double now, double notBefore, out Entry entry)
        {
            Pump();
            if (Windows.TryGetValue(key, out entry) && entry.Economy == economy && Fresh(entry, now))
            {
                return true;
            }
            entry = null;
            if (Jobs.Count >= Threads || Jobs.Exists(j => j.Key == key && j.Generation == _generation))
            {
                return false;
            }
            TransferLeg leg = LaunchScan.Leg(route);
            if (leg == null)
            {
                return false;
            }

            bool later = notBefore > now;
            var job = new Job
            {
                Key = key, Generation = _generation, Leg = leg, Cost = by, Economy = economy, Limit = RoundLimit(limit),
                Start = later ? notBefore : now, Clock = now, Later = later,
            };
            Jobs.Add(job);
            ThreadPool.QueueUserWorkItem(job.Run);
            return false;
        }

        /// <summary>То же для Kerb Path Finder: тела именами в нижнем регистре, аргументы как у <see cref="Planets"/>.</summary>
        public static bool FastPlanets(string fromId, string toId, double now, double notBefore, LaunchWindow economy,
            double limit, WindowCost by, out LaunchWindow window)
        {
            window = null;
            Dictionary<string, LaunchBody> bodies = Bodies();
            string from, to;
            if (bodies == null || !_ids.TryGetValue(fromId, out from) || !_ids.TryGetValue(toId, out to))
            {
                return bodies != null;
            }
            TransferRoute route = TransferRoute.Resolve(bodies, from, to);
            Entry entry;
            if (!WantFast(FastKey(Key(route, now, notBefore), limit, by), route, economy, limit, by, now, notBefore, out entry))
            {
                return false;
            }
            window = entry.Window;
            return true;
        }

        /// <summary>
        /// Окно перелёта между планетами для Kerb Path Finder - по сумме разгона
        /// и торможения, как в списке Kerb Window Finder. Тела - именами Path
        /// Finder, в нижнем регистре. <c>false</c> - окно ещё ищется;
        /// <c>true</c> и <c>null</c> - окна нет.
        /// </summary>
        public static bool Planets(string fromId, string toId, double now, double notBefore,
            out LaunchWindow window)
        {
            window = null;
            Dictionary<string, LaunchBody> bodies = Bodies();
            if (bodies == null)
            {
                return false;
            }

            string from, to;
            if (fromId == null || toId == null
                || !_ids.TryGetValue(fromId, out from) || !_ids.TryGetValue(toId, out to))
            {
                return true;
            }

            TransferRoute route = TransferRoute.Resolve(bodies, from, to);
            if (route.Kind != RouteKind.Transfer)
            {
                return true;
            }

            string key = Key(route, now, notBefore);
            if (!Want(key, route, WindowCost.Total, now, notBefore))
            {
                return false;
            }

            window = Windows[key].Window;
            return true;
        }

        /// <summary>
        /// Ключ, под которым лежит это окно перелёта <paramref name="route"/>; <c>null</c> - окно ближайшее или его тут нет.
        /// Сравниваются отлёт и срок, а не сам объект: быстрый тариф маршрута держит прежнее окно, пока ищется новое.
        /// </summary>
        public static string KeyOf(TransferRoute route, LaunchWindow window)
        {
            string nearest = route.From.Id + ">" + route.To.Id;
            string found = null;
            foreach (KeyValuePair<string, Entry> pair in Windows)
            {
                LaunchWindow other = pair.Value.Window;
                if (other == null || !pair.Key.StartsWith(nearest, StringComparison.Ordinal)
                    || pair.Key.Length > nearest.Length && pair.Key[nearest.Length] != '@' && pair.Key[nearest.Length] != '~'
                    || Math.Abs(other.Departure - window.Departure) > 1.0
                    || Math.Abs(other.FlightTime - window.FlightTime) > 1.0)
                {
                    continue;
                }
                if (pair.Key == nearest)
                {
                    return null;
                }
                found = pair.Key;
            }
            return found;
        }

        /// <summary>
        /// Окна пары на год вперёд по порядку, начиная с ближайшего (ключ <paramref name="key"/>), и их ключи.
        /// <c>true</c> - найдены все. <paramref name="want"/> - первое недостающее просить у поиска.
        /// </summary>
        public static bool Series(TransferRoute route, string key, double now, double year, bool want,
            List<LaunchWindow> series, List<string> keys)
        {
            series.Clear();
            keys.Clear();
            if (key == null)
            {
                return false;
            }

            double after = now;
            for (int i = 0; i < WindowChoice.Limit; i++)
            {
                if (want)
                {
                    Want(key, route, WindowCost.Total, now, after);
                }
                Entry entry = Find(key);
                if (entry == null || now < entry.ComputedAt
                    || entry.Window != null && LaunchClock.Stale(entry.Window, now))
                {
                    return false;
                }
                if (entry.Window == null)
                {
                    return true;
                }
                series.Add(entry.Window);
                keys.Add(key);
                after = WindowFinder.After(entry.Window);
                if (after > now + year)
                {
                    return true;
                }
                key = Key(route, now, after);
            }
            return true;
        }

        /// <summary>
        /// Дешёвое окно в пределах года для перелёта Kerb Path Finder (2026-12-17): маршрут считается по ближайшему,
        /// а у Игни от окна к окну торможение меняется от 5,2 до 9 км/с, и без подсказки виден только этот счёт.
        /// Тела и аргументы - как у <see cref="Planets"/>. <c>null</c> - такого нет или окна года ещё ищутся.
        /// </summary>
        public static LaunchWindow CheaperPlanets(string fromId, string toId, double now, double year, bool arrivalByAir)
        {
            Dictionary<string, LaunchBody> bodies = Bodies();
            string from, to;
            if (bodies == null || fromId == null || toId == null
                || !_ids.TryGetValue(fromId, out from) || !_ids.TryGetValue(toId, out to))
            {
                return null;
            }

            TransferRoute route = TransferRoute.Resolve(bodies, from, to);
            var series = new List<LaunchWindow>();
            if (route.Kind != RouteKind.Transfer
                || !Series(route, Key(route, now, now), now, year, true, series, new List<string>()))
            {
                return null;
            }

            int index = WindowChoice.Cheaper(series, now, year, arrivalByAir);
            return index < 0 ? null : series[index];
        }

        /// <summary>
        /// План отлёта со спутника <paramref name="moonName"/> к окну - один расчёт на обе вкладки (2026-12-16).
        /// Имена - как у игры. Стоит аппарат на орбите этого спутника - план с неё (<paramref name="ship"/>), иначе
        /// с низкой круговой. <c>false</c> - ещё считается; <c>true</c> и <c>null</c> - плана нет.
        /// </summary>
        public static bool MoonPlan(MoonPriceCache cache, string moonName, TransferRoute route, double lowRadius,
            LaunchWindow window, out MoonDeparturePlan plan, out bool ship)
        {
            plan = null;
            ship = false;
            CelestialBody moon = FlightGlobals.GetBodyByName(moonName);
            if (moon == null)
            {
                return true;
            }

            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            Orbit orbit = vessel != null && vessel.mainBody == moon && vessel.situation == Vessel.Situations.ORBITING
                ? vessel.orbit
                : null;
            ship = orbit != null;
            string signature = orbit == null
                ? "low"
                : vessel.id + "|" + Math.Round(orbit.semiMajorAxis / 100.0) + "|" + Math.Round(orbit.eccentricity, 4)
                  + "|" + Math.Round(orbit.inclination, 2);
            string slot = moonName + "|" + route.To.Id + "|" + Math.Round(window.Departure) + "|"
                + Math.Round(window.FlightTime);

            return cache.Find(slot, signature, LaunchScan.Now, Time.realtimeSinceStartup, () =>
            {
                EjectionTrouble trouble;
                MoonDeparturePlan made = ManeuverBuilder.MoonPlan(route, window, moon, orbit, out trouble, lowRadius);
                if (DebugMode.On)
                {
                    Debug.Log(Tag + " цена со спутника " + slot + (orbit != null ? ", орбита аппарата: " : ", низкая орбита: ")
                              + (made != null
                                  ? made.Total.ToString("0", CultureInfo.InvariantCulture) + " м/с, узлов "
                                    + (made.TwoNodes ? "2" : "1")
                                  : "плана нет, " + trouble));
                }
                return made;
            }, out plan);
        }

        /// <summary>То же для Kerb Path Finder: тела именами в нижнем регистре, аргументы как у <see cref="Planets"/>.</summary>
        public static bool MoonPlan(MoonPriceCache cache, string moonId, string toId, LaunchWindow window,
            out MoonDeparturePlan plan, out bool ship)
        {
            plan = null;
            ship = false;
            Dictionary<string, LaunchBody> bodies = Bodies();
            if (bodies == null)
            {
                return false;
            }

            string from, to;
            if (window == null || !_ids.TryGetValue(moonId, out from) || !_ids.TryGetValue(toId, out to))
            {
                return true;
            }

            LaunchBody origin = bodies[from];
            TransferRoute route = TransferRoute.Resolve(bodies, from, to);
            return !MoonDeparture.Applies(route, from, origin.ParentId)
                   || MoonPlan(cache, from, route, origin.LowOrbitRadius, window, out plan, out ship);
        }

        /// <summary>
        /// Ключ окна пары по сумме. Ближайшее - «Откуда&gt;Куда», тот же, что у
        /// списка Kerb Window Finder: окно одно на обе вкладки. Не раньше
        /// заданного момента - обратный путь Kerb Path Finder, следующее окно
        /// формы - с этим моментом, с точностью до минуты.
        /// </summary>
        public static string Key(TransferRoute route, double now, double notBefore)
        {
            string key = route.From.Id + ">" + route.To.Id;
            return notBefore > now
                ? key + "@" + Math.Floor(notBefore / 60.0).ToString(CultureInfo.InvariantCulture)
                : key;
        }

        /// <summary>
        /// Окно ещё годится. Ближайшее - пока не закрылось и время не пошло
        /// назад; «не раньше» - пока время не пошло назад. Окна нет - и искать
        /// снова незачем.
        /// </summary>
        private static bool Fresh(Entry entry, double now)
        {
            if (entry.Window == null)
            {
                return true;
            }
            return entry.Later ? now >= entry.ComputedAt : !LaunchClock.Stale(entry.Window, now);
        }
    }
}
