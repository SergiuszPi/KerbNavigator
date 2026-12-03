using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Поиск возврата с наклонением 0 по моменту импульса (2026-11-04). У Айка (0,2°) ни один из 16
    /// вылетов старого поиска не сходился, и вышел узел за 363,5 м/с сквозь поверхность, а настоящий
    /// 0° там стоит 106 м/с. Уточнение при заданном моменте почти всегда уходит на дорогую
    /// ветвь, потому что дешёвое решение на витке лежит в узкой полосе моментов.
    /// <para>
    /// Почему полоса. Орбита вокруг луны лежит в плоскости через центр луны и точку импульса.
    /// Пусть в этой плоскости точка выхода из сферы (x, y) и скорость на выходе (a, b), ось x -
    /// на точку импульса, а ось y наклонена к экватору на S (синус). На выходе нужно: высота луны
    /// Z + x·sin φ + y·S = 0 и её вертикальная скорость V + a·sin φ + b·S = 0, φ - широта
    /// точки импульса. Из двух равенств S уходит, и остаётся
    /// <c>G = b·(Z + x·sin φ) − y·(V + a·sin φ) = 0</c>. Если умножить наклонение луны на 100,
    /// G просто умножится на 100: условие одно и то же у луны под 0,2° и под 12°, и малой
    /// поправкой к импульсу его не выполнить. Оно задаёт угол от импульса до выхода, то есть
    /// форму орбиты и момент импульса. У Муны Z = V = 0, и остаётся sin φ = 0: узел орбиты аппарата.
    /// </para>
    /// <para>
    /// Как ищется: на витке - сетка из момента импульса и угла скорости к горизонту, только там, где
    /// скорость на выходе смотрит против хода луны в пределах конуса (у Минмуса всего ±11°).
    /// В каждом узле сетки скорость после импульса подбирается под нужный перицентр, а S
    /// считается формулой. Узел сетки, где наклонение уже в допуске, годится сам; где G меняет знак
    /// между соседями, там между ними и корень. Лучшие по цене проверяются настоящим расчётом
    /// (<see cref="MoonReturn.Finish"/>) по одному, пока их просят: каждая проверка - несколько
    /// узлов сетки, а нужен обычно один план.
    /// </para>
    /// </summary>
    internal sealed class FlatSearch
    {
        /// <summary>Витков за просмотр - не больше, равномерно по сроку: от витка к витку цена меняется плавно.</summary>
        private const int MaxPasses = 16;

        /// <summary>Моментов на виток: не меньше 24, а в узком конусе до 96.</summary>
        private const int FewMoments = 24;
        private const int ManyMoments = 96;

        /// <summary>Моментов на окно короче витка: у Гилли окно всего 0,2 витка.</summary>
        private const int MomentsPerWindow = 8;

        /// <summary>Углов на сетке: столько, чтобы конус накрывали пять узлов, но в этих пределах.</summary>
        private const int FewAngles = 9;
        private const int ManyAngles = 21;
        private const int ManyWideAngles = 41;

        /// <summary>
        /// Угол скорости к горизонту - не меньше этого в каждую сторону, рад: у Айка на витке,
        /// где Z и V неудобны, дешевле всего −23°.
        /// </summary>
        private const double SmallestReach = 25.0 * Math.PI / 180.0;

        /// <summary>
        /// То же после <see cref="Widen"/>: у Минмуса с 30 км бывает, что момент на витке не тот, и в
        /// 25° корня нет, а в 60° есть, 217 м/с вместо обычных 165. Считается дольше, поэтому только когда иначе нет ничего.
        /// </summary>
        private const double WideReach = 60.0 * Math.PI / 180.0;

        /// <summary>
        /// Сколько лишнего к цене без угла допустимо при выборе наибольшего угла: 15 %. При большой
        /// скорости после импульса угол почти ничего не стоит: у Гилли подходят все.
        /// </summary>
        private const double AngleCost = 1.15;

        /// <summary>Наибольший угол скорости к горизонту, рад.</summary>
        private const double WidestReach = 84.0 * Math.PI / 180.0;

        /// <summary>Запас к конусу: выход у сферы луны - в стороне от неё, и скорость у планеты там другая.</summary>
        private const double ConeMargin = 1.15;

        /// <summary>Перицентр точнее этой доли: в пять раз строже проверки <see cref="MoonReturn.Precision"/>.</summary>
        private const double SpeedPrecision = 2e-5;

        /// <summary>Наибольший наклон плоскости к экватору, синус: дальше формула не держит и цена огромна.</summary>
        private const double SteepestTilt = 0.98;

        /// <summary>Узел сетки с таким наклонением у планеты годится и без корня, °.</summary>
        private const double FlatEnough = 0.5 * MoonReturn.Flat;

        /// <summary>Шагов уточнения корня - не больше.</summary>
        private const int RootSteps = 16;

        /// <summary>Шагов по скорости, когда секущие не сошлись: первый переход перицентра всё равно внизу.</summary>
        private const int SpeedSteps = 6;

        private readonly ReturnLeg _leg;
        private readonly List<Lead> _leads = new List<Lead>();
        private bool _sorted;
        private double _smallestReach = SmallestReach;
        private int _manyAngles = ManyAngles;

        public FlatSearch(ReturnLeg leg)
        {
            _leg = leg;
        }

        /// <summary>Точка импульса и плоскости через неё.</summary>
        private struct Burn
        {
            public double Time;
            public double Radius;
            public Vec3 Up;

            /// <summary>Нормаль самой плоской из плоскостей через точку и в ней направление вперёд.</summary>
            public Vec3 Normal;
            public Vec3 Ahead;

            public Vec3 Velocity;

            /// <summary>Широта точки: синус и косинус.</summary>
            public double Sine;
            public double Cosine;
        }

        /// <summary>Узел сетки: один импульс в полном расчёте.</summary>
        private struct Point
        {
            public bool Ok;
            public double Time;
            public double Angle;
            public double Speed;

            /// <summary>Невязка G; ноль - и высота, и вертикальная скорость на выходе ноль.</summary>
            public double Mismatch;

            /// <summary>Перицентр у планеты минус нужный, м.</summary>
            public double Gap;

            /// <summary>Наклон плоскости держится формулой.</summary>
            public bool Steady;

            /// <summary>Наклонение у планеты, °.</summary>
            public double Inclination;

            public Vec3 DeltaV;
        }

        /// <summary>Что проверить: узел, годный сам, или ребро сетки с корнем G.</summary>
        private sealed class Lead
        {
            public Point A;
            public Point B;
            public bool Edge;
            public double Sign;
            public double Cost;
        }

        /// <summary>Дальше - с большими углами к горизонту и более частой сеткой.</summary>
        public void Widen()
        {
            _smallestReach = WideReach;
            _manyAngles = ManyWideAngles;
        }

        private Burn At(double time, double sign)
        {
            Vec3 r, v;
            _leg.Parking(time, out r, out v);
            double radius = r.Length;
            Vec3 up = r / radius;
            double sine = Vec3.Dot(up, _leg.Axis);
            Vec3 flat = _leg.Axis - up * sine;
            double cosine = flat.Length;
            Vec3 normal;
            if (cosine > 1e-9)
            {
                normal = flat / cosine;
            }
            else
            {
                // Точно над полюсом через точку проходит любая плоскость, и все одинаково круты.
                Vec3 any = Vec3.Cross(up, new Vec3(1.0, 0.0, 0.0));
                normal = any.Length > 0.1 ? any : Vec3.Cross(up, new Vec3(0.0, 1.0, 0.0));
                normal = normal / normal.Length;
            }
            return new Burn
            {
                Time = time,
                Radius = radius,
                Up = up,
                Normal = normal,
                Ahead = Vec3.Cross(normal, up) * sign,
                Velocity = v,
                Sine = sine,
                Cosine = cosine,
            };
        }

        /// <summary>
        /// Импульс в момент точки: скорость <paramref name="speed"/> под углом <paramref name="angle"/>
        /// к горизонту. Орбита считается в её плоскости, наклон плоскости - формулой (см. класс).
        /// </summary>
        private Point Evaluate(ref Burn burn, double angle, double speed)
        {
            var point = new Point { Time = burn.Time, Angle = angle, Speed = speed };
            var start = new Vec3(burn.Radius, 0.0, 0.0);
            var leaving = new Vec3(speed * Math.Sin(angle), speed * Math.Cos(angle), 0.0);
            double delay = Conic.TimeToRadius(start, leaving, _leg.MoonMu, _leg.MoonSphere);
            if (double.IsNaN(delay))
            {
                return point;
            }
            Vec3 at, going, rm, vm;
            Conic.Propagate(start, leaving, _leg.MoonMu, delay, out at, out going);
            _leg.Moon(burn.Time + delay, out rm, out vm);

            double height = Vec3.Dot(rm, _leg.Axis) + at.X * burn.Sine;
            double climb = Vec3.Dot(vm, _leg.Axis) + going.X * burn.Sine;
            point.Mismatch = going.Y * height - at.Y * climb;

            // Из двух равенств S берётся то, где оно считается точнее.
            double tilt = Math.Abs(at.Y) / at.Length >= Math.Abs(going.Y) / going.Length
                ? (at.Y != 0.0 ? -height / at.Y : 0.0)
                : -climb / going.Y;
            point.Steady = Math.Abs(tilt) < SteepestTilt * burn.Cosine;
            double sine = burn.Cosine > 1e-9
                ? Math.Max(-SteepestTilt, Math.Min(SteepestTilt, tilt / burn.Cosine))
                : 0.0;
            Vec3 side = burn.Ahead * Math.Sqrt(1.0 - sine * sine) + burn.Normal * sine;

            Vec3 position = rm + burn.Up * at.X + side * at.Y;
            Vec3 velocity = vm + burn.Up * going.X + side * going.Y;
            point.Gap = Conic.Periapsis(position, velocity, _leg.PlanetMu) - _leg.Periapsis;
            Vec3 h = Vec3.Cross(position, velocity);
            point.Inclination = Math.Acos(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(h, _leg.Axis) / h.Length))) * 180.0 / Math.PI;
            point.DeltaV = burn.Up * leaving.X + side * leaving.Y - burn.Velocity;
            point.Ok = true;
            return point;
        }

        /// <summary>Наименьшая скорость под этим углом, с которой орбита дотягивается до границы сферы.</summary>
        private double LeastSpeed(double radius, double angle)
        {
            double sphere = _leg.MoonSphere;
            double k = radius * Math.Cos(angle) / sphere;
            return Math.Sqrt(2.0 * _leg.MoonMu * (1.0 / radius - 1.0 / sphere) / Math.Max(1e-6, 1.0 - k * k)) * (1.0 + 1e-6);
        }

        /// <summary>
        /// Скорость после импульса под нужный перицентр у планеты: с ростом скорости перицентр
        /// падает, а за полной остановкой у планеты снова растёт (там орбита уже обратная), поэтому
        /// нужен первый переход. Сначала секущими от <paramref name="guess"/>, не вышло - сканом.
        /// </summary>
        private bool SolveSpeed(ref Burn burn, double angle, double guess, double top, out Point found)
        {
            found = new Point();
            double tolerance = SpeedPrecision * _leg.Periapsis;
            double least = LeastSpeed(burn.Radius, angle);
            if (!double.IsNaN(guess) && guess > least)
            {
                Point a = Evaluate(ref burn, angle, guess);
                Point b = a.Ok ? Evaluate(ref burn, angle, guess * 1.002) : new Point();
                for (int i = 0; i < 6 && b.Ok && a.Gap != b.Gap; i++)
                {
                    if (Math.Abs(b.Gap) <= tolerance)
                    {
                        if (b.Inclination < 90.0)
                        {
                            found = b;
                            return true;
                        }
                        break;
                    }
                    double next = b.Speed - b.Gap * (b.Speed - a.Speed) / (b.Gap - a.Gap);
                    if (next <= least || Math.Abs(next - b.Speed) > 0.15 * guess)
                    {
                        break;
                    }
                    a = b;
                    b = Evaluate(ref burn, angle, next);
                }
            }

            double need = 2.0 * _leg.MoonMu * (1.0 / burn.Radius - 1.0 / _leg.MoonSphere);
            Point previous = new Point();
            for (int i = 0; i <= SpeedSteps; i++)
            {
                double edge = top * i / SpeedSteps;
                Point point = Evaluate(ref burn, angle, Math.Max(least, Math.Sqrt(edge * edge + need)));
                if (point.Ok && previous.Ok && Math.Sign(point.Gap) != Math.Sign(previous.Gap))
                {
                    return Bracket(ref burn, angle, previous, point, tolerance, out found);
                }
                previous = point;
            }
            return false;
        }

        private bool Bracket(ref Burn burn, double angle, Point lo, Point hi, double tolerance, out Point found)
        {
            found = lo;
            for (int i = 0; i < 16; i++)
            {
                double share = lo.Gap / (lo.Gap - hi.Gap);
                double speed = i % 3 == 2
                    ? 0.5 * (lo.Speed + hi.Speed)
                    : lo.Speed + Math.Max(0.05, Math.Min(0.95, share)) * (hi.Speed - lo.Speed);
                Point middle = Evaluate(ref burn, angle, speed);
                if (!middle.Ok)
                {
                    return false;
                }
                found = middle;
                if (Math.Abs(middle.Gap) <= tolerance)
                {
                    return middle.Inclination < 90.0;
                }
                if (Math.Sign(middle.Gap) == Math.Sign(lo.Gap))
                {
                    lo = middle;
                }
                else
                {
                    hi = middle;
                }
            }
            return false;
        }

        /// <summary>
        /// Просмотреть витки от <paramref name="from"/> до <paramref name="to"/>. Не больше
        /// <see cref="MaxPasses"/>, равномерно: у Тило их полторы сотни почти одинаковых.
        /// </summary>
        public void Scan(double from, double to)
        {
            double period = _leg.ParkingPeriod;
            if (!(to > from) || !(period > 0.0))
            {
                return;
            }
            int passes = (int)Math.Ceiling((to - from) / period);

            // Сторона обхода - как летит аппарат; над самым полюсом обе почти равны,
            // и каждая стоит столько же, поэтому витков вдвое меньше.
            Burn first = At(from, 1.0);
            double along = Vec3.Dot(first.Velocity, first.Ahead);
            bool both = Math.Abs(along) < 0.5 * first.Velocity.Length;
            int stride = Math.Max(1, passes / (both ? MaxPasses / 2 : MaxPasses));
            for (int k = 0; k < passes; k += stride)
            {
                double start = from + k * period;
                double end = Math.Min(to, start + period);
                if (both)
                {
                    Pass(start, end, 1.0);
                    Pass(start, end, -1.0);
                }
                else
                {
                    Pass(start, end, along >= 0.0 ? 1.0 : -1.0);
                }
            }
        }

        /// <summary>Сетка на одном витке.</summary>
        private void Pass(double from, double to, double sign)
        {
            double middle = 0.5 * (from + to);
            Vec3 rm, vm;
            _leg.Moon(middle, out rm, out vm);
            double moonSpeed = vm.Length;
            double most = HomeSpeed(Math.Max(rm.Length - _leg.MoonSphere, 0.5 * rm.Length));
            double ratio = ConeMargin * most / moonSpeed;
            double cone = ratio >= 1.0 ? Math.PI : Math.Asin(ratio);
            double cosCone = Math.Cos(cone);
            Vec3 axis = vm * (-1.0 / moonSpeed);
            double edgeSpeed = Math.Max(moonSpeed - HomeSpeed(rm.Length), 0.2 * moonSpeed);
            double top = moonSpeed + 1.5 * most;

            Burn sample = At(middle, sign);
            double reach = Reach(SpeedAt(sample.Radius, edgeSpeed) / sample.Velocity.Length);

            double period = _leg.ParkingPeriod;
            double step = Math.Max(period / ManyMoments, Math.Min(period / FewMoments, cone / (2.0 * Math.PI) * period / 2.0));
            if (to - from < MomentsPerWindow * step)
            {
                step = (to - from) / MomentsPerWindow;
            }
            int moments = Math.Max(1, (int)Math.Ceiling((to - from) / step));
            step = (to - from) / moments;

            int angles = Math.Max(FewAngles, Math.Min(_manyAngles, 1 + 2 * (int)Math.Ceiling(reach / (cone / 2.5))));
            var grid = new Point[angles, moments + 1];
            for (int j = 0; j <= moments; j++)
            {
                Burn burn = At(from + j * step, sign);
                double level = Math.Atan2(Vec3.Dot(burn.Velocity, burn.Up), Math.Abs(Vec3.Dot(burn.Velocity, burn.Ahead)) + 1e-9);
                for (int i = 0; i < angles; i++)
                {
                    double angle = level + reach * (2.0 * i / (angles - 1) - 1.0);
                    if (!Faces(ref burn, angle, edgeSpeed, vm, axis, cosCone))
                    {
                        continue;
                    }
                    double guess = j > 0 && grid[i, j - 1].Ok ? grid[i, j - 1].Speed : SpeedAt(burn.Radius, edgeSpeed);
                    Point point;
                    if (SolveSpeed(ref burn, angle, guess, top, out point))
                    {
                        grid[i, j] = point;
                    }
                }
            }

            for (int i = 0; i < angles; i++)
            {
                for (int j = 0; j <= moments; j++)
                {
                    if (!grid[i, j].Ok)
                    {
                        continue;
                    }
                    AddPoint(grid[i, j], sign);
                    if (j < moments && grid[i, j + 1].Ok)
                    {
                        AddEdge(grid[i, j], grid[i, j + 1], sign);
                    }
                    if (i + 1 < angles && grid[i + 1, j].Ok)
                    {
                        AddEdge(grid[i, j], grid[i + 1, j], sign);
                    }
                }
            }
        }

        /// <summary>Скорость у планеты в апоцентре на этом расстоянии: √(2μ·r_p / (r·(r + r_p))).</summary>
        private double HomeSpeed(double distance)
        {
            return Math.Sqrt(2.0 * _leg.PlanetMu * _leg.Periapsis / (distance * (distance + _leg.Periapsis)));
        }

        /// <summary>Скорость на расстоянии <paramref name="radius"/>, дающая на границе сферы скорость <paramref name="edgeSpeed"/>.</summary>
        private double SpeedAt(double radius, double edgeSpeed)
        {
            return Math.Sqrt(edgeSpeed * edgeSpeed + 2.0 * _leg.MoonMu * (1.0 / radius - 1.0 / _leg.MoonSphere));
        }

        /// <summary>
        /// Наибольший угол к горизонту при отношении скорости после импульса к скорости на орбите
        /// <paramref name="k"/>: цена √(k² − 2k·cos γ + 1) не больше <see cref="AngleCost"/> цены k − 1.
        /// </summary>
        private double Reach(double k)
        {
            double cos = (k * k + 1.0 - AngleCost * AngleCost * (k - 1.0) * (k - 1.0)) / (2.0 * k);
            if (cos <= Math.Cos(WidestReach))
            {
                return WidestReach;
            }
            return Math.Max(_smallestReach, Math.Acos(Math.Min(1.0, cos)));
        }

        /// <summary>Скорость на выходе смотрит против хода луны в пределах конуса: без этого перицентра не получить.</summary>
        private bool Faces(ref Burn burn, double angle, double edgeSpeed, Vec3 moonVelocity, Vec3 axis, double cosCone)
        {
            double speed = SpeedAt(burn.Radius, edgeSpeed);
            var start = new Vec3(burn.Radius, 0.0, 0.0);
            var leaving = new Vec3(speed * Math.Sin(angle), speed * Math.Cos(angle), 0.0);
            double delay = Conic.TimeToRadius(start, leaving, _leg.MoonMu, _leg.MoonSphere);
            if (double.IsNaN(delay))
            {
                return false;
            }
            Vec3 at, going;
            Conic.Propagate(start, leaving, _leg.MoonMu, delay, out at, out going);

            // Плоскость наклонена, чтобы погасить вертикальную скорость луны.
            double tilt = Math.Abs(going.Y) > 0.05 * going.Length ? -Vec3.Dot(moonVelocity, _leg.Axis) / going.Y : 0.0;
            double sine = Math.Max(-0.9, Math.Min(0.9, tilt));
            Vec3 side = burn.Ahead * Math.Sqrt(1.0 - sine * sine) + burn.Normal * sine;
            Vec3 direction = (burn.Up * going.X + side * going.Y) / going.Length;
            return Vec3.Dot(direction, axis) >= cosCone;
        }

        /// <summary>Узел сетки, у которого наклонение уже в допуске, годится сам.</summary>
        private void AddPoint(Point point, double sign)
        {
            if (point.Inclination < FlatEnough && point.Steady)
            {
                _leads.Add(new Lead { A = point, Sign = sign, Cost = point.DeltaV.Length });
                _sorted = false;
            }
        }

        private void AddEdge(Point a, Point b, double sign)
        {
            if (!a.Steady || !b.Steady || Math.Sign(a.Mismatch) == Math.Sign(b.Mismatch))
            {
                return;
            }
            double share = a.Mismatch / (a.Mismatch - b.Mismatch);
            _leads.Add(new Lead
            {
                A = a,
                B = b,
                Edge = true,
                Sign = sign,
                Cost = a.DeltaV.Length + share * (b.DeltaV.Length - a.DeltaV.Length),
            });
            _sorted = false;
        }

        /// <summary>
        /// Следующий план по цене: настоящий расчёт, 0° и выше поверхности. <c>null</c> - больше нет.
        /// </summary>
        public ReturnPlan Next()
        {
            if (!_sorted)
            {
                _leads.Sort((a, b) => b.Cost.CompareTo(a.Cost));
                _sorted = true;
            }
            while (_leads.Count > 0)
            {
                Lead lead = _leads[_leads.Count - 1];
                _leads.RemoveAt(_leads.Count - 1);
                Point point = lead.A;
                if (lead.Edge && !Root(lead, out point))
                {
                    continue;
                }
                var plan = new ReturnPlan { BurnTime = point.Time, DeltaV = point.DeltaV };
                if (MoonReturn.Finish(_leg, plan) && plan.Converged && !double.IsNaN(plan.Arrival))
                {
                    return plan;
                }
            }
            return null;
        }

        /// <summary>Корень G на ребре: момент и угол - между концами ребра, скорость - под перицентр.</summary>
        private bool Root(Lead lead, out Point point)
        {
            Point lo = lead.A;
            Point hi = lead.B;
            point = lo;
            double from = 0.0;
            double to = 1.0;
            double top = 2.0 * Math.Max(lo.Speed, hi.Speed);
            double guess = lo.Speed;
            for (int i = 0; i < RootSteps; i++)
            {
                double share = lo.Mismatch / (lo.Mismatch - hi.Mismatch);
                double f = i % 3 == 2 ? 0.5 * (from + to) : from + Math.Max(0.05, Math.Min(0.95, share)) * (to - from);
                Burn burn = At(lead.A.Time + f * (lead.B.Time - lead.A.Time), lead.Sign);
                if (!SolveSpeed(ref burn, lead.A.Angle + f * (lead.B.Angle - lead.A.Angle), guess, top, out point))
                {
                    return false;
                }
                guess = point.Speed;
                if (point.Inclination < 0.1 * MoonReturn.Flat)
                {
                    return point.Steady;
                }
                if (Math.Sign(point.Mismatch) == Math.Sign(lo.Mismatch))
                {
                    lo = point;
                    from = f;
                }
                else
                {
                    hi = point;
                    to = f;
                }
            }
            return point.Steady;
        }
    }
}
