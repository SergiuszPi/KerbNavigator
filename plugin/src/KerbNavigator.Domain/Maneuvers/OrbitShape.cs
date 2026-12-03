using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Орбита по положению и скорости в один момент - так её отдаёт игра и
    /// для нынешней орбиты аппарата, и для участка после узла. Вкладке Kerb
    /// Maneuvers (2026-10-29) нужно от неё: форма, где на ней аппарат и когда
    /// он будет в перицентре, апоцентре, узле. Эллипс, парабола и гипербола -
    /// одними формулами.
    /// <para>
    /// Оси - любые, правые или левые: всё считается скалярными и векторными
    /// произведениями в одних осях, как в <see cref="Ejection.ToNode"/>.
    /// Перицентр - ось P, ось Q - на 90° вперёд по ходу движения: Q = ĥ × P,
    /// и скорость в перицентре направлена по ней при любых осях.
    /// </para>
    /// </summary>
    public sealed class OrbitShape
    {
        /// <summary>Эксцентриситет, ниже которого перицентр не определён и отсчёт идёт от нынешнего положения.</summary>
        private const double Round = 1e-9;

        public double Mu { get; private set; }

        /// <summary>Момент, в который заданы положение и скорость, - секунды игрового времени.</summary>
        public double Time { get; private set; }

        public Vec3 Position { get; private set; }
        public Vec3 Velocity { get; private set; }

        /// <summary>Момент импульса r × v - нормаль к плоскости орбиты.</summary>
        public Vec3 Normal { get; private set; }

        public double Eccentricity { get; private set; }

        /// <summary>Большая полуось, м; у гиперболы отрицательна, у параболы - бесконечность.</summary>
        public double SemiMajorAxis { get; private set; }

        /// <summary>Расстояние перицентра от центра, м.</summary>
        public double Periapsis { get; private set; }

        /// <summary>Расстояние апоцентра от центра, м; у незамкнутой - бесконечность.</summary>
        public double Apoapsis { get; private set; }

        /// <summary>Период, с; у незамкнутой - <c>NaN</c>.</summary>
        public double Period { get; private set; }

        /// <summary>Истинная аномалия в момент <see cref="Time"/>, радианы, от −π до π.</summary>
        public double TrueAnomaly { get; private set; }

        public bool Closed
        {
            get { return Eccentricity < 1.0; }
        }

        /// <summary>
        /// Куда орбита смотрит «вдаль», единичный вектор (2026-10-30, долгий
        /// разгон): у эллипса - на апоцентр, у гиперболы - по уходящей
        /// асимптоте, истинная аномалия arccos(−1/e). При e → 1 одно переходит
        /// в другое без скачка. У круговой не определено: ось P там - от
        /// нынешнего положения.
        /// </summary>
        public Vec3 Far
        {
            get
            {
                if (Eccentricity < 1.0)
                {
                    return _p * -1.0;
                }
                double cos = -1.0 / Eccentricity;
                return _p * cos + _q * Math.Sqrt(1.0 - cos * cos);
            }
        }

        private Vec3 _p;
        private Vec3 _q;
        private double _semiLatus;

        public static OrbitShape Of(Vec3 position, Vec3 velocity, double mu, double time)
        {
            double r = position.Length;
            double v2 = Vec3.Dot(velocity, velocity);
            Vec3 h = Vec3.Cross(position, velocity);
            double hn = h.Length;
            Vec3 ecc = (position * (v2 - mu / r) - velocity * Vec3.Dot(position, velocity)) / mu;
            double e = ecc.Length;

            var shape = new OrbitShape
            {
                Mu = mu,
                Time = time,
                Position = position,
                Velocity = velocity,
                Normal = h,
                Eccentricity = e,
            };

            shape._semiLatus = hn * hn / mu;
            shape._p = e > Round ? ecc / e : position / r;
            shape._q = hn > 0.0 ? Vec3.Cross(h / hn, shape._p) : new Vec3();
            shape.Periapsis = shape._semiLatus / (1.0 + e);
            shape.Apoapsis = e < 1.0 ? shape._semiLatus / (1.0 - e) : double.PositiveInfinity;
            shape.SemiMajorAxis = Math.Abs(e - 1.0) > Round ? shape._semiLatus / (1.0 - e * e) : double.PositiveInfinity;
            shape.Period = e < 1.0
                ? 2.0 * Math.PI * Math.Sqrt(shape.SemiMajorAxis * shape.SemiMajorAxis * shape.SemiMajorAxis / mu)
                : double.NaN;
            shape.TrueAnomaly = shape.AnomalyOf(position);
            return shape;
        }

        /// <summary>Положение и скорость в момент <paramref name="ut"/> - по коническому сечению, как ведёт игра.</summary>
        public void StateAt(double ut, out Vec3 position, out Vec3 velocity)
        {
            Conic.Propagate(Position, Velocity, Mu, ut - Time, out position, out velocity);
        }

        /// <summary>Истинная аномалия направления - его проекции на плоскость орбиты, радианы.</summary>
        public double AnomalyOf(Vec3 direction)
        {
            return Math.Atan2(Vec3.Dot(direction, _q), Vec3.Dot(direction, _p));
        }
        /// <summary>
        /// Первый момент не раньше <paramref name="after"/>, когда истинная
        /// аномалия равна <paramref name="anomaly"/>. У замкнутой - через сколько
        /// угодно витков; у незамкнутой - <c>NaN</c>, если точка уже пройдена или
        /// лежит за асимптотой.
        /// </summary>
        public double NextAnomaly(double anomaly, double after)
        {
            double dt = TimeTo(anomaly);
            if (double.IsNaN(dt))
            {
                return double.NaN;
            }
            double t = Time + dt;
            if (t >= after)
            {
                return t;
            }
            if (!Closed)
            {
                return double.NaN;
            }
            return t + Math.Ceiling((after - t) / Period) * Period;
        }

        public double NextPeriapsis(double after)
        {
            return NextAnomaly(0.0, after);
        }

        /// <summary>Следующий апоцентр; у незамкнутой его нет - <c>NaN</c>.</summary>
        public double NextApoapsis(double after)
        {
            return Closed ? NextAnomaly(Math.PI, after) : double.NaN;
        }

        /// <summary>
        /// Первый момент не раньше <paramref name="after"/>, когда аппарат на
        /// пути вниз - от апоцентра к перицентру - проходит расстояние
        /// <paramref name="radius"/> от центра (2026-10-30, посадка: до входа
        /// в атмосферу или до высшей точки рельефа можно ускорять время). На
        /// этом пути истинная аномалия отрицательна: r = p/(1 + e·cos ν). Не
        /// проходит - перицентр выше, апоцентр ниже или орбита круговая - <c>NaN</c>.
        /// </summary>
        public double NextDescent(double radius, double after)
        {
            double e = Eccentricity;
            if (e <= Round || radius <= Periapsis || radius >= Apoapsis)
            {
                return double.NaN;
            }
            double cos = (_semiLatus / radius - 1.0) / e;
            if (cos < -1.0 || cos > 1.0)
            {
                return double.NaN;
            }
            return NextAnomaly(-Math.Acos(cos), after);
        }

        /// <summary>
        /// Следующий проход экватора - восходящий узел, где аппарат идёт на
        /// север, или нисходящий. Узел - по линии N × h, как у игры
        /// (<c>Orbit.an</c>: Z × h). У экваториальной орбиты узлов нет - <c>NaN</c>.
        /// </summary>
        /// <param name="north">Ось вращения тела, на север - в тех же осях.</param>
        public double NextNode(Vec3 north, bool ascending, double after)
        {
            Vec3 line = Vec3.Cross(north, Normal);
            if (line.Length <= 1e-9 * north.Length * Normal.Length)
            {
                return double.NaN;
            }
            return NextAnomaly(AnomalyOf(ascending ? line : line * -1.0), after);
        }

        /// <summary>Наклонение к экватору, градусы: угол между нормалью орбиты и осью на север.</summary>
        public double Inclination(Vec3 north)
        {
            return Angle(Normal, north);
        }

        /// <summary>Угол между векторами, градусы.</summary>
        public static double Angle(Vec3 a, Vec3 b)
        {
            double cos = Vec3.Dot(a, b) / (a.Length * b.Length);
            return Math.Acos(Math.Max(-1.0, Math.Min(1.0, cos))) * 180.0 / Math.PI;
        }

        /// <summary>
        /// Секунды от <see cref="Time"/> до истинной аномалии <paramref name="anomaly"/>,
        /// ближайший раз вперёд. Эллипс - по эксцентрической аномалии, гипербола -
        /// по гиперболической, парабола - уравнением Баркера.
        /// </summary>
        private double TimeTo(double anomaly)
        {
            double e = Eccentricity;
            if (e < 1.0 - Round)
            {
                double n = 2.0 * Math.PI / Period;
                double dm = EllipseMean(anomaly) - EllipseMean(TrueAnomaly);
                dm = dm - 2.0 * Math.PI * Math.Floor(dm / (2.0 * Math.PI));
                return dm / n;
            }

            double limit = e > 1.0 + Round ? Math.Acos(-1.0 / e) : Math.PI;
            double target = Math.IEEERemainder(anomaly, 2.0 * Math.PI);
            if (Math.Abs(target) >= limit)
            {
                return double.NaN;
            }

            double dt;
            if (e > 1.0 + Round)
            {
                double a = -SemiMajorAxis;
                double n = Math.Sqrt(Mu / (a * a * a));
                dt = (HyperbolaMean(target) - HyperbolaMean(TrueAnomaly)) / n;
            }
            else
            {
                double k = 0.5 * Math.Sqrt(_semiLatus * _semiLatus * _semiLatus / Mu);
                dt = k * (Barker(target) - Barker(TrueAnomaly));
            }
            return dt >= 0.0 ? dt : double.NaN;
        }

        private double EllipseMean(double anomaly)
        {
            double e = Eccentricity;
            double ecc = 2.0 * Math.Atan2(Math.Sqrt(1.0 - e) * Math.Sin(0.5 * anomaly),
                Math.Sqrt(1.0 + e) * Math.Cos(0.5 * anomaly));
            return ecc - e * Math.Sin(ecc);
        }

        private double HyperbolaMean(double anomaly)
        {
            double e = Eccentricity;
            // F = 2·arth(√((e−1)/(e+1))·tg(ν/2)).
            double x = Math.Sqrt((e - 1.0) / (e + 1.0)) * Math.Tan(0.5 * anomaly);
            double f = Math.Log((1.0 + x) / (1.0 - x));
            return e * Math.Sinh(f) - f;
        }

        private static double Barker(double anomaly)
        {
            double d = Math.Tan(0.5 * anomaly);
            return d + d * d * d / 3.0;
        }
    }
}
