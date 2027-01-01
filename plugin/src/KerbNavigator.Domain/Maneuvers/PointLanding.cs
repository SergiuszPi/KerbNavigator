using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Где остановится аппарат - по <see cref="PointLanding.Predict"/>.</summary>
    public struct LandingSpot
    {
        /// <summary>Сядет: путь без тяги доходит до высоты места, и торможение успевает остановить.</summary>
        public bool Lands;

        /// <summary>
        /// Точка остановки - единичный вектор от центра тела в осях, связанных с
        /// телом так, как оно стоит в момент расчёта.
        /// </summary>
        public Vec3 Point;

        /// <summary>Куда аппарат движется по поверхности в точке остановки - единичный, в тех же осях.</summary>
        public Vec3 Heading;

        /// <summary>Когда начнётся торможение, секунды игрового времени.</summary>
        public double BrakeAt;

        /// <summary>Когда аппарат остановится.</summary>
        public double StopAt;

        /// <summary>С воздухом: когда путь войдёт в атмосферу или с какого момента считался, если уже в ней.</summary>
        public double EntryAt;
    }

    /// <summary>
    /// Воздух для расчёта места посадки (2026-11-03): плотность и скорость звука по
    /// высоте и сопротивление аппарата. Ускорение сопротивления - K·ρ·v², как у игры
    /// (<c>FlightIntegrator.UpdateAerodynamics</c>): K зависит от числа Маха (кубы
    /// сопротивления) и от ρ·v (псевдо-Рейнольдс). Скорость - относительно воздуха: он
    /// вращается с телом, ветра нет.
    /// </summary>
    public sealed class LandingAir
    {
        /// <summary>Верх атмосферы, м над уровнем моря.</summary>
        public double Depth;

        /// <summary>Плотность по высоте над уровнем моря, кг/м³.</summary>
        public Func<double, double> Density;

        /// <summary>Скорость звука по высоте над уровнем моря, м/с.</summary>
        public Func<double, double> Sound;

        /// <summary>K по числу Маха и ρ·v, м²/кг.</summary>
        public Func<double, double, double> DragK;

        /// <summary>Тяга на этой высоте над уровнем моря, кН: наверху двигатель сильнее; <c>null</c> - как у <see cref="Lander"/>.</summary>
        public Func<double, double> Thrust;

        /// <summary>K на высоте <paramref name="height"/> при скорости <paramref name="speed"/>.</summary>
        public double K(double height, double speed)
        {
            double sound = Sound(height);
            return DragK(sound > 0.0 ? speed / sound : 0.0, Density(height) * speed);
        }

        /// <summary>Тот же воздух, а сопротивление в <paramref name="factor"/> раз больше.</summary>
        public LandingAir Scaled(double factor)
        {
            Func<double, double, double> drag = DragK;
            return new LandingAir
            {
                Depth = Depth,
                Density = Density,
                Sound = Sound,
                DragK = (mach, flow) => factor * drag(mach, flow),
                Thrust = Thrust,
            };
        }
    }

    /// <summary>Поправка тягой в верхней атмосфере - <see cref="PointLanding.Trim"/>.</summary>
    public struct AirTrim
    {
        /// <summary>Расчёт удался: аппарат садится, и <see cref="Long"/> и <see cref="Side"/> имеют смысл.</summary>
        public bool Known;

        /// <summary>Дать тягу сейчас: промах вдоль пути большой, а импульс ещё действует.</summary>
        public bool Due;

        /// <summary>На сколько остановка дальше цели вдоль пути, м; минус - недолёт.</summary>
        public double Long;

        /// <summary>На сколько остановка в стороне от цели, м.</summary>
        public double Side;

        /// <summary>Сколько дать, м/с.</summary>
        public double DeltaV;

        /// <summary>Куда направить тягу, единичный, в осях орбиты.</summary>
        public Vec3 Direction;
    }

    /// <summary>Сход с орбиты в точку - <see cref="PointLanding.Deorbit"/>.</summary>
    public struct DeorbitPlan
    {
        /// <summary>Нашёлся: путь после схода доходит до площадки, и точка остановки - у цели.</summary>
        public bool Found;

        /// <summary>Когда импульс, секунды игрового времени.</summary>
        public double Time;

        /// <summary>Импульс в осях орбиты, м/с.</summary>
        public Vec3 DeltaV;

        /// <summary>Его боковая часть - поворот плоскости к цели, м/с.</summary>
        public double Normal;

        /// <summary>Промах по расчёту, м.</summary>
        public double Miss;

        /// <summary>Когда аппарат остановится у цели по расчёту.</summary>
        public double StopAt;

        /// <summary>С воздухом: прицел дальше цели вдоль пути на столько метров (<see cref="PointLanding.Margin"/>).</summary>
        public double Ahead;

        /// <summary>С воздухом: путь проходит в стороне от цели на столько метров, это уберёт поправка перед входом.</summary>
        public double Across;
    }

    /// <summary>
    /// Посадка в точку (2026-10-31, выбор автора из недостающего у автопилотов).
    /// <list type="number">
    /// <item>Где остановится аппарат (<see cref="Predict"/>): полёт без тяги по
    /// коническому сечению до начала торможения над ровной площадкой высотой
    /// цели - того же, что ведёт автопилот (<see cref="Descent.Brake"/>, 90 %
    /// тяги против скорости относительно поверхности), - и путь торможения
    /// по поверхности. Тело за это время поворачивается: точка переводится в
    /// оси, связанные с телом, поворотом назад вокруг его оси.</item>
    /// <item>Сход (<see cref="Deorbit"/>): импульс против хода до перицентра
    /// схода, как у посадки где угодно, - в такой момент, чтобы точка
    /// остановки пришлась на цель вдоль пути, и с боковой частью, чтобы и
    /// поперёк. Момент - сначала по точке падения без торможения (дёшево, за
    /// виток), потом по полному расчёту секущими; бок - секущими.</item>
    /// <item>Поправки по пути (<see cref="Correction"/>): наименьший импульс,
    /// гасящий промах на восток и на север, - по производным промаха от
    /// пробных импульсов наружу, по нормали и по ходу.</item>
    /// <item>Что осталось после торможения, не добирается (2026-12-22): аппарат
    /// садится там, где остановился.</item>
    /// </list>
    /// Оси - правые, как у орбит игры (<c>Orbit.getRelativePositionAtUT</c>):
    /// тело вращается вокруг оси на север против часовой стрелки, скорость
    /// поверхности - ось × r.
    /// <para>
    /// С атмосферой (2026-11-03, просьба автора; <see cref="LandingAir"/>). Ошибка
    /// сопротивления на 10 % сдвигает место на 13–30 км вдоль пути, а поправка тем
    /// слабее, чем ниже: 1 м/с против хода у Кербина на 66 км - 7–12 км, на 42 км - 0,7–2,
    /// на 28 км - 0,07–0,24; вбок - 0,2 км и меньше. Поэтому:
    /// <list type="number">
    /// <item>Место считается численно от верха атмосферы: тяжесть и сопротивление,
    /// торможение начинается, как у автопилота, по запасу над площадкой.</item>
    /// <item>Прицел - с перелётом (<see cref="Margin"/>): столько, сколько съест
    /// сопротивление на 12 % больше расчётного. Погасить лишнюю скорость можно, не
    /// разворачиваясь, а добавить - нет.</item>
    /// <item>В верхней атмосфере сопротивление уже замерено, и импульс ещё действует:
    /// перелёт гасится короткой тягой против потока (<see cref="Trim"/>).</item>
    /// <item>В торможении тяга наклоняется к цели (<see cref="BrakeDirection"/>), а что
    /// осталось - остаётся промахом.</item>
    /// </list>
    /// </para>
    /// </summary>
    public static class PointLanding
    {
        /// <summary>Прицел - с запасом на сопротивление на столько больше расчётного: кубы и температура воздуха дают до 12 %.</summary>
        public const double DragMargin = 0.12;

        /// <summary>
        /// Зазор от своих деталей до деталей аппарата на поверхности у цели, м (2026-12-08). Цель игры
        /// копировалась в поля точь-в-точь, и посадка шла в самый центр того аппарата: на базу или
        /// рудовоз сверху. 20 м - просьба автора.
        /// </summary>
        public const double AsideGap = 20.0;

        /// <summary>Шаг сдвига точки назад по ходу, м.</summary>
        public const double AsideStep = 5.0;

        /// <summary>Дальше не сдвигать, м: такое скопление - не «рядом с целью», пусть автор выберет место сам.</summary>
        public const double AsideMost = 1000.0;

        /// <summary>
        /// Точка касания не на аппаратах у цели (2026-12-08): <paramref name="site"/> (от центра тела)
        /// сдвигается назад против хода <paramref name="heading"/> шагами <see cref="AsideStep"/>, пока
        /// до каждого из <paramref name="others"/> по поверхности не станет <see cref="AsideGap"/> плюс
        /// <paramref name="reaches"/> его и <paramref name="ownReach"/> свой. Назад, а не вбок: торможение
        /// кончается до цели, и аппарат не летит над ней. Сдвиг на высоте площадки - по дуге того же
        /// радиуса. Свободно сразу - та же точка, <paramref name="shift"/> 0; за <see cref="AsideMost"/>
        /// не освободилось - тоже та же точка и <paramref name="shift"/> <c>NaN</c>.
        /// </summary>
        public static Vec3 Aside(Vec3 site, Vec3 heading, Vec3[] others, double[] reaches, double ownReach, out double shift)
        {
            double radius = site.Length;
            Vec3 up = site / radius;
            Vec3 back = heading - up * Vec3.Dot(heading, up);
            shift = 0.0;
            if (back.Length < 1e-9 || others.Length == 0)
            {
                return site;
            }
            back = back * (-1.0 / back.Length);
            for (double d = 0.0; d <= AsideMost; d += AsideStep)
            {
                double angle = d / radius;
                Vec3 point = (up * Math.Cos(angle) + back * Math.Sin(angle)) * radius;
                bool clear = true;
                for (int i = 0; i < others.Length && clear; i++)
                {
                    Vec3 o = others[i];
                    // По поверхности: высоту соседа сводим к радиусу площадки, иначе склон «отодвинул» бы его.
                    Vec3 flat = o * (radius / o.Length);
                    clear = (flat - point).Length >= AsideGap + reaches[i] + ownReach;
                }
                if (clear)
                {
                    shift = d;
                    return point;
                }
            }
            shift = double.NaN;
            return site;
        }

        /// <summary>Перелёт в прицеле - не меньше, м.</summary>
        public const double MinAhead = 1000.0;

        /// <summary>Перелёт больше - начать подрезать, м.</summary>
        public const double TrimStart = 400.0;

        /// <summary>Подрезать, пока перелёт больше, м: чуть дальше цели лучше, чем недолёт - его уже не вернуть.</summary>
        public const double TrimStop = 150.0;

        /// <summary>
        /// Недолёт больше - начать добавлять, м (2026-12-08). Прежде порог был общий, 400 м, а кончали на недолёте 150 м:
        /// Дюна, 20 т, сопротивление в плотнеющем воздухе всё больше расчётного, и недолёт за 10-15 с снова дорастал до
        /// 400 м - пять поправок за полторы минуты, и на каждую аппарат разворачивался по потоку и обратно. Меньший
        /// недолёт доберёт наклон тяги в торможении или он останется промахом.
        /// </summary>
        public const double TrimShortStart = 1000.0;

        /// <summary>Недолёт добавлять с прицелом на столько дальше цели, м, и кончать, когда он погашен: чуть дальше цели лучше.</summary>
        public const double TrimShortAim = 100.0;

        /// <summary>Импульс сдвигает место слабее, м на 1 м/с, - подрезать незачем: топливо дороже толку.</summary>
        public const double TrimLeast = 100.0;

        /// <summary>Больше, м/с, - не подрезать: расчёт сопротивления совсем неверен.</summary>
        public const double TrimMost = 150.0;

        /// <summary>Отклонение тяги от потока при подрезании, не больше, °.</summary>
        public const double TrimTilt = 15.0;

        /// <summary>Отклонение тяги от торможения к цели, не больше, °: cos 12° - 2 % тяги, запас тяги 10 %.</summary>
        public const double BrakeTilt = 12.0;

        /// <summary>До остановки меньше стольких секунд - тормозить прямо.</summary>
        private const double BrakeSteerEnd = 2.0;

        /// <summary>Расчёт в воздухе дольше - путь не садится, с.</summary>
        private const double AirLimit = 3000.0;

        /// <summary>Шаг пути в воздухе, с: разреженный и плотный воздух.</summary>
        private const double ThinStep = 0.5;
        private const double DenseStep = 0.2;

        /// <summary>Сопротивление сильнее, м/с², - воздух плотный, шаг мельче.</summary>
        private const double DenseDrag = 0.5;

        /// <summary>Торможение проверяется у самого начала с таким шагом, с.</summary>
        private const double FineCheck = 0.25;

        /// <summary>Вдали от начала торможения - не реже чем раз в столько секунд: на пологом пути запас тает резко.</summary>
        private const double CoarseCheck = 10.0;

        /// <summary>С воздухом: витков, среди которых выбирается ближний к цели, - не больше.</summary>
        private const int MaxPasses = 30;

        /// <summary>Путь проходит ближе к цели, м, - лучшего витка не ждать: поправка вбок выйдет около 10 м/с.</summary>
        private const double AcrossEnough = 3000.0;

        /// <summary>Направление пути - от начала расчёта, если оно дальше этого синуса (0,1 % радиуса) ...</summary>
        private const double PathNear = 1e-3;

        /// <summary>... и ближе этого косинуса: у самого обратного конца большой круг ни о чём не говорит.</summary>
        private const double PathFar = -0.5;

        /// <summary>Ждать ещё виток, если путь ляжет ближе к цели хотя бы на столько метров.</summary>
        private const double PassGain = 2000.0;

        /// <summary>Сопротивление слабее, м/с², - воздух ещё даст развернуться, чтобы дотянуть при недолёте.</summary>
        private const double TrimTurnDrag = 1.0;

        /// <summary>Промах меньше - сход найден, м.</summary>
        public const double Tolerance = 20.0;

        /// <summary>
        /// Поправка слабее, м/с, не ставится. 2027-01-01, Муна, «Relic.To.Mun.Base»: порог был 0,1, а сход за 23 минуты
        /// до посадки даёт 5 км на 1 м/с по ходу - промах в 544 м остался без поправки, ей хватало меньше 0,1.
        /// Исполнитель кончает узел на остатке 0,02 м/с.
        /// </summary>
        public const double LeastCorrection = 0.03;

        /// <summary>Боковая часть схода - не больше этой доли скорости: дальше от пути цель - дороже, чем стоит.</summary>
        public const double MaxSide = 0.3;

        /// <summary>Пробный импульс для производных промаха, м/с.</summary>
        private const double Probe = 1.0;

        /// <summary>Точек на виток, ищущих момент схода по точке падения.</summary>
        private const int Samples = 72;

        /// <summary>Шагов секущих - не больше.</summary>
        private const int Refine = 12;

        /// <summary>
        /// Где остановится аппарат: путь без тяги с <paramref name="after"/> до
        /// начала торможения над ровной площадкой высотой <paramref name="ground"/>
        /// (м над уровнем моря - у центра масс в момент касания), затем
        /// торможение до остановки. Точка - в осях тела, как оно стоит в
        /// <paramref name="reference"/>.
        /// </summary>
        /// <param name="axis">Ось вращения тела на север, единичная.</param>
        /// <param name="rate">Угловая скорость тела, рад/с.</param>
        /// <param name="air">Воздух; <c>null</c> - тело без атмосферы.</param>
        public static LandingSpot Predict(OrbitShape orbit, double after, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, LandingAir air = null)
        {
            if (air != null)
            {
                return PredictInAir(orbit, after, reference, axis, rate, radius, lander, ground, air);
            }
            var spot = new LandingSpot();
            Vec3 spin = axis * rate;
            double until = orbit.NextDescent(radius + ground, after);
            if (double.IsNaN(until))
            {
                return spot;
            }
            double brakeAt = Descent.BrakeTime(orbit, spin, radius, lander, ground, after, until);
            if (double.IsNaN(brakeAt))
            {
                return spot;
            }

            Vec3 r, v;
            orbit.StateAt(brakeAt, out r, out v);
            double rn = r.Length;
            Vec3 up = r / rn;
            Vec3 surface = v - Vec3.Cross(spin, r);
            double vz = Vec3.Dot(surface, up);
            Vec3 flat = surface - up * vz;
            double vh = flat.Length;
            Vec3 along = vh > 1e-6 ? flat / vh : Any(up);
            Func<double, double> level = x => ground;
            BrakeStop stop = Descent.Brake(rn - radius, vz, vh, radius, orbit.Mu, lander, null, level);
            if (!stop.Stops)
            {
                return spot;
            }

            double back = -rate * (brakeAt - reference);
            Vec3 p = Rotate(up, axis, back);
            Vec3 d = Rotate(along, axis, back);
            double arc = stop.Distance / radius;
            spot.Point = p * Math.Cos(arc) + d * Math.Sin(arc);
            spot.Heading = d * Math.Cos(arc) - p * Math.Sin(arc);
            spot.BrakeAt = brakeAt;
            spot.StopAt = brakeAt + stop.Time;
            spot.Lands = true;
            return spot;
        }

        /// <summary>
        /// Где остановится аппарат с воздухом: по коническому сечению до верха атмосферы,
        /// дальше численно - тяжесть, сопротивление относительно вращающегося воздуха и
        /// набор тяги, как у автопилота: тяга растёт с падением запаса
        /// (<see cref="Descent.PointThrottle"/>), а когда дошла до <see cref="Descent.Share"/> -
        /// торможение считает <see cref="Descent.Brake"/>. С первой же тяги его считать нельзя:
        /// полосу запаса в сотни метров аппарат проходит секунды, и на 2 км/с это километры
        /// перелёта. Вылетел обратно, упал или не останавливается - не садится.
        /// </summary>
        private static LandingSpot PredictInAir(OrbitShape orbit, double after, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, LandingAir air)
        {
            var spot = new LandingSpot();
            Vec3 spin = axis * rate;
            double mu = orbit.Mu;
            double top = radius + air.Depth;
            double t = after;
            Vec3 r, v;
            orbit.StateAt(t, out r, out v);
            if (r.Length > top)
            {
                t = orbit.NextDescent(top, after);
                if (double.IsNaN(t))
                {
                    return spot;
                }
                orbit.StateAt(t, out r, out v);
            }
            spot.EntryAt = t;
            Vec3 origin = Rotate(r / r.Length, axis, -rate * (t - reference));

            double end = t + AirLimit;
            double check = t;
            bool fine = false;
            bool saved = false;
            Vec3 savedR = r;
            Vec3 savedV = v;
            double savedT = t;
            double savedRoom = 0.0;
            double want = 0.0;
            double throttle = 0.0;
            while (t < end)
            {
                double rn = r.Length;
                double height = rn - radius;
                Vec3 up = r / rn;
                Vec3 surface = v - Vec3.Cross(spin, r);
                double vz = Vec3.Dot(surface, up);
                if (throttle > 0.0 && vz >= 0.0)
                {
                    // Сильная тяга в густом воздухе погасила падение раньше, чем набралась доля расчёта: здесь и встал.
                    return SpotAt(spot, r, v, t, new BrakeStop { Stops = true, Clearance = height - ground }, up, reference, spin,
                        axis, rate, radius, origin);
                }
                if ((height >= air.Depth && vz > 0.0) || height <= ground)
                {
                    return spot;
                }

                if (t >= check && vz < 0.0)
                {
                    Vec3 point;
                    BrakeStop stop = Descent.BrakeInAir(r, v, spin, radius, mu, lander, air, x => ground, out point);
                    want = Descent.PointThrottle(stop.Clearance, vz, stop.Reserve);
                    if (want > 0.0 && !fine)
                    {
                        fine = true;
                        if (saved)
                        {
                            // Проверки шли редко: набор тяги - с последней спокойной точки, чаще.
                            r = savedR;
                            v = savedV;
                            t = savedT;
                            check = t + FineCheck;
                            want = 0.0;
                            throttle = 0.0;
                            continue;
                        }
                    }
                    if (want >= Descent.Share && (throttle >= Descent.Share || !saved))
                    {
                        return SpotAt(spot, r, v, t, stop, point, reference, spin, axis, rate, radius, origin);
                    }
                    double room = stop.Clearance - stop.Reserve - Descent.Band - Math.Abs(vz) * Burn.SpoolUp;
                    if (room > Descent.Band + Math.Abs(vz) * Burn.SpoolUp)
                    {
                        fine = false;
                    }
                    // Запас уходит то быстрее, то медленнее: срок - по тому, как он менялся, но не реже, чем раз в CoarseCheck.
                    double fall = saved && t > savedT ? (savedRoom - room) / (t - savedT) : 0.0;
                    saved = true;
                    savedR = r;
                    savedV = v;
                    savedT = t;
                    savedRoom = room;
                    check = t + (fine
                        ? FineCheck
                        : Math.Max(FineCheck, Math.Min(CoarseCheck, 0.5 * room / Math.Max(Math.Max(1.0, -vz), fall))));
                }

                double speed = surface.Length;
                double dt = fine
                    ? FineCheck
                    : (air.K(height, speed) * air.Density(height) * speed * speed > DenseDrag ? DenseStep : ThinStep);
                throttle = Burn.Rise(throttle, want, dt);
                double push = throttle * (air.Thrust != null ? air.Thrust(height) / lander.Mass : lander.Acceleration);
                Vec3 a1 = AirAccel(r, v, spin, mu, radius, air, push);
                Vec3 midR = r + v * (0.5 * dt);
                Vec3 midV = v + a1 * (0.5 * dt);
                Vec3 a2 = AirAccel(midR, midV, spin, mu, radius, air, push);
                r = r + midV * dt;
                v = v + a2 * dt;
                t += dt;
            }
            return spot;
        }

        /// <summary>
        /// Заполнить место остановки: торможение начинается в этом состоянии и кончается по
        /// <paramref name="stop"/>. Куда идёт путь - от <paramref name="origin"/>, начала расчёта:
        /// у плотного воздуха к торможению аппарат падает почти отвесно, и горизонтальная
        /// скорость, а с ней «вперёд» и «вбок», там случайны (Ева: перелёт 31 км менял знак).
        /// </summary>
        private static LandingSpot SpotAt(LandingSpot spot, Vec3 r, Vec3 v, double time, BrakeStop stop, Vec3 point,
            double reference, Vec3 spin, Vec3 axis, double rate, double radius, Vec3 origin)
        {
            if (!stop.Stops)
            {
                return spot;
            }
            Vec3 up = r / r.Length;
            Vec3 surface = v - Vec3.Cross(spin, r);
            Vec3 flat = surface - up * Vec3.Dot(surface, up);
            double vh = flat.Length;
            Vec3 along = vh > 1e-6 ? flat / vh : Any(up);
            double back = -rate * (time - reference);
            Vec3 p = Rotate(up, axis, back);
            Vec3 d = Rotate(along, axis, back);
            double arc = stop.Distance / radius;
            spot.Point = Rotate(point, axis, -rate * (time + stop.Time - reference));
            spot.Heading = d * Math.Cos(arc) - p * Math.Sin(arc);
            double cos = Vec3.Dot(spot.Point, origin);
            Vec3 path = spot.Point * cos - origin;
            if (cos > PathFar && path.Length > PathNear)
            {
                spot.Heading = path / path.Length;
            }
            spot.BrakeAt = time;
            spot.StopAt = time + stop.Time;
            spot.Lands = true;
            return spot;
        }

        /// <summary>Ускорение: тяжесть, сопротивление относительно воздуха и тяга <paramref name="push"/>, м/с², против потока.</summary>
        private static Vec3 AirAccel(Vec3 r, Vec3 v, Vec3 spin, double mu, double radius, LandingAir air, double push)
        {
            double rn = r.Length;
            Vec3 a = r * (-mu / (rn * rn * rn));
            double height = rn - radius;
            Vec3 surface = v - Vec3.Cross(spin, r);
            double speed = surface.Length;
            if (speed < 1e-6)
            {
                return a;
            }
            double drag = height < air.Depth ? air.K(height, speed) * air.Density(height) * speed * speed : 0.0;
            return a - surface * ((drag + push) / speed);
        }

        /// <summary>
        /// Перелёт в прицеле с воздухом, м: на столько короче ляжет путь, если
        /// сопротивление на <see cref="DragMargin"/> больше расчётного, - но не меньше
        /// <see cref="MinAhead"/>. Погасить лишнее можно короткой тягой против потока,
        /// а недолёт вернуть нечем.
        /// </summary>
        public static double Margin(OrbitShape orbit, double after, double reference, Vec3 axis, double rate, double radius,
            Lander lander, double ground, LandingAir air)
        {
            LandingSpot plain = Predict(orbit, after, reference, axis, rate, radius, lander, ground, air);
            LandingSpot draggy = Predict(orbit, after, reference, axis, rate, radius, lander, ground,
                air.Scaled(1.0 + DragMargin));
            if (!plain.Lands || !draggy.Lands)
            {
                return MinAhead;
            }
            double along, across;
            Offset(plain, draggy.Point, out along, out across);
            return Math.Max(MinAhead, Math.Abs(along) * radius);
        }

        /// <summary>
        /// Единичный вектор цели, сдвинутый вдоль <paramref name="heading"/> на
        /// <paramref name="angle"/> рад: куда целиться с перелётом.
        /// </summary>
        public static Vec3 Ahead(Vec3 target, Vec3 heading, double angle)
        {
            Vec3 t = target / target.Length;
            if (angle == 0.0)
            {
                return t;
            }
            Vec3 d = heading - t * Vec3.Dot(heading, t);
            double length = d.Length;
            return length > 1e-9 ? t * Math.Cos(angle) + d * (Math.Sin(angle) / length) : t;
        }

        /// <summary>
        /// Поправка тягой в атмосфере из нынешнего состояния <paramref name="now"/>:
        /// где остановится аппарат при замеренном сопротивлении, сколько дать вдоль
        /// потока (по пробному импульсу) и куда наклонить тягу, чтобы убрать и боковой
        /// промах. Только пока импульс действует сильнее <see cref="TrimLeast"/>. Перелёт
        /// гасится против потока, как летит аппарат; недолёт - по потоку, только пока воздух
        /// разрежен (<see cref="TrimTurnDrag"/>): иначе не развернуться. Цель - единичный вектор
        /// в осях тела на момент <paramref name="now"/>.
        /// </summary>
        /// <param name="running">Уже подрезаем: порог останова ниже порога начала, чтобы не дёргать тягу.</param>
        public static AirTrim Trim(OrbitShape now, Vec3 axis, double rate, double radius, Lander lander, double ground,
            Vec3 target, LandingAir air, bool running)
        {
            var trim = new AirTrim();
            Vec3 t = target / target.Length;
            double time = now.Time;
            LandingSpot spot = Predict(now, time, time, axis, rate, radius, lander, ground, air);
            if (!spot.Lands)
            {
                return trim;
            }
            double along, across;
            Offset(spot, t, out along, out across);
            trim.Known = true;
            trim.Long = -along * radius;
            trim.Side = across * radius;
            // Перелёт: начать от TrimStart, кончить на TrimStop. Недолёт: начать от TrimShortStart, а начали - вести до нуля.
            bool idle = trim.Long >= 0.0
                ? trim.Long <= (running ? TrimStop : TrimStart)
                : !running && -trim.Long <= TrimShortStart;
            if (idle)
            {
                return trim;
            }

            Vec3 r = now.Position;
            Vec3 v = now.Velocity;
            Vec3 surface = v - Vec3.Cross(axis * rate, r);
            double speed = surface.Length;
            if (speed < 1.0)
            {
                return trim;
            }
            double height = r.Length - radius;
            if (trim.Long < 0.0 && air.K(height, speed) * air.Density(height) * speed * speed > TrimTurnDrag)
            {
                return trim;
            }
            Vec3 flow = surface / speed;
            OrbitShape slower = OrbitShape.Of(r, v - flow * Probe, now.Mu, time);
            LandingSpot back = Predict(slower, time, time, axis, rate, radius, lander, ground, air);
            if (!back.Lands)
            {
                return trim;
            }
            double along2, across2;
            Offset(back, t, out along2, out across2);
            double strength = (along2 - along) * radius / Probe;
            if (strength < TrimLeast)
            {
                return trim;
            }
            trim.DeltaV = (trim.Long > 0.0 ? trim.Long : TrimShortAim - trim.Long) / strength;
            if (trim.DeltaV > TrimMost)
            {
                return trim;
            }
            trim.Due = true;
            Vec3 ahead = trim.Long > 0.0 ? flow * -1.0 : flow;
            trim.Direction = ahead;

            // Боковая часть - по пробному импульсу вбок, в пределах наклона.
            Vec3 normal = Vec3.Cross(r, flow);
            double length = normal.Length;
            if (length <= 1e-6)
            {
                return trim;
            }
            normal = normal / length;
            OrbitShape aside = OrbitShape.Of(r, v + normal * Probe, now.Mu, time);
            LandingSpot off = Predict(aside, time, time, axis, rate, radius, lander, ground, air);
            if (off.Lands)
            {
                double along3, across3;
                Offset(off, t, out along3, out across3);
                double slope = (across3 - across) / Probe;
                if (Math.Abs(slope) > 1e-9)
                {
                    double limit = trim.DeltaV * Math.Tan(TrimTilt * Math.PI / 180.0);
                    double side = Math.Max(-limit, Math.Min(limit, -across / slope));
                    Vec3 burn = ahead * trim.DeltaV + normal * side;
                    trim.Direction = burn / burn.Length;
                }
            }
            return trim;
        }

        /// <summary>
        /// Куда направить тягу в торможении, чтобы остановиться ближе к цели: против
        /// скорости и с наклоном к ней, не больше <see cref="BrakeTilt"/>. Нужное боковое
        /// ускорение - 2·промах/T²: столько сдвинет остановку за оставшееся время T. Под
        /// конец торможения - прямо. Остановка - <paramref name="point"/> и <paramref name="stop"/>
        /// из <see cref="Descent.BrakeInAir"/>; все векторы - в его осях.
        /// </summary>
        /// <param name="surface">Скорость относительно поверхности.</param>
        /// <param name="target">Цель, единичный вектор на этот момент; к остановке тело ещё повернётся.</param>
        /// <param name="accel">Ускорение тормозящей тяги, м/с².</param>
        public static Vec3 BrakeDirection(Vec3 surface, BrakeStop stop, Vec3 point, double radius, Vec3 target, Vec3 axis,
            double rate, double accel)
        {
            double speed = surface.Length;
            Vec3 retro = speed > 1e-6 ? surface * (-1.0 / speed) : point;
            if (accel <= 0.0 || stop.Time < BrakeSteerEnd)
            {
                return retro;
            }
            Vec3 aim = Rotate(target, axis, rate * stop.Time);
            Vec3 miss = (aim - point * Vec3.Dot(aim, point)) * radius;
            Vec3 side = miss * (2.0 / (stop.Time * stop.Time));
            side = side - retro * Vec3.Dot(side, retro);
            double limit = accel * Math.Tan(BrakeTilt * Math.PI / 180.0);
            double length = side.Length;
            if (length > limit)
            {
                side = side * (limit / length);
            }
            Vec3 thrust = retro * accel + side;
            return thrust / thrust.Length;
        }

        /// <summary>
        /// Промах точки от цели по поверхности, м: по большому кругу от цели,
        /// разложенный на восток и север у цели.
        /// </summary>
        public static void Miss(Vec3 point, Vec3 target, Vec3 axis, double radius, out double east, out double north)
        {
            Vec3 t = target / target.Length;
            Vec3 p = point / point.Length;
            Vec3 e = Vec3.Cross(axis, t);
            e = e.Length > 1e-9 ? e / e.Length : Any(t);
            Vec3 n = Vec3.Cross(t, e);
            double cos = Vec3.Dot(p, t);
            Vec3 side = p - t * cos;
            double length = side.Length;
            if (length < 1e-12)
            {
                east = 0.0;
                north = 0.0;
                return;
            }
            double distance = radius * Math.Atan2(length, cos);
            east = distance * Vec3.Dot(side, e) / length;
            north = distance * Vec3.Dot(side, n) / length;
        }

        /// <summary>Промах по поверхности, м.</summary>
        public static double MissLength(Vec3 point, Vec3 target, Vec3 axis, double radius)
        {
            double east, north;
            Miss(point, target, axis, radius, out east, out north);
            return Math.Sqrt(east * east + north * north);
        }

        /// <summary>
        /// Сход в точку: импульс против хода не раньше <paramref name="earliest"/>,
        /// после которого перицентр - <paramref name="periapsis"/> от центра,
        /// плюс боковая часть по нормали орбиты. Момент - чтобы точка остановки
        /// (<see cref="Predict"/>) пришлась на цель вдоль пути, бок - поперёк.
        /// Цель - единичный вектор в осях тела на <paramref name="reference"/>.
        /// Орбита не замкнута - не ищем: сходить не с чего.
        /// </summary>
        public static DeorbitPlan Deorbit(OrbitShape orbit, double earliest, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, Vec3 target, double periapsis, LandingAir air = null)
        {
            var plan = new DeorbitPlan();
            if (!orbit.Closed)
            {
                return plan;
            }
            Vec3 t = target / target.Length;
            if (air != null)
            {
                return DeorbitInAir(orbit, earliest, reference, axis, rate, radius, lander, ground, t, periapsis, air);
            }
            double side = 0.0;
            double time = double.NaN;
            for (int pass = 0; pass < 3; pass++)
            {
                time = AlongRoot(orbit, earliest, reference, axis, rate, radius, lander, ground, t, periapsis, side,
                    double.IsNaN(time) ? double.NaN : time, null, 0.0);
                if (double.IsNaN(time))
                {
                    return plan;
                }

                // Бок - секущими: поперечный угол линеен по малой боковой части.
                double across0 = Across(orbit, time, reference, axis, rate, radius, lander, ground, t, periapsis, side, null);
                double across1 = Across(orbit, time, reference, axis, rate, radius, lander, ground, t, periapsis,
                    side + 5.0 * Probe, null);
                if (double.IsNaN(across0) || double.IsNaN(across1) || Math.Abs(across1 - across0) < 1e-12)
                {
                    break;
                }
                Vec3 r, v;
                orbit.StateAt(time, out r, out v);
                double limit = MaxSide * v.Length;
                double next = side - across0 * 5.0 * Probe / (across1 - across0);
                side = Math.Max(-limit, Math.Min(limit, next));
                if (Math.Abs(across0) * radius < 0.5 * Tolerance)
                {
                    break;
                }
            }

            time = AlongRoot(orbit, earliest, reference, axis, rate, radius, lander, ground, t, periapsis, side, time, null, 0.0);
            if (double.IsNaN(time))
            {
                return plan;
            }
            Vec3 dv;
            LandingSpot spot = After(orbit, time, reference, axis, rate, radius, lander, ground, periapsis, side, out dv, null);
            if (!spot.Lands)
            {
                return plan;
            }
            plan.Time = time;
            plan.DeltaV = dv;
            plan.Normal = side;
            plan.Miss = MissLength(spot.Point, t, axis, radius);
            plan.StopAt = spot.StopAt;
            plan.Found = plan.Miss < Tolerance;
            return plan;
        }

        /// <summary>
        /// Сход с воздухом (2026-11-03). Вход пологий, и от схода до посадки - почти полвитка:
        /// импульс по нормали там почти не двигает место (Дюна - 40 м на 1 м/с, боковая часть
        /// вышла бы в сотни м/с). Поэтому бока нет, поперёк - поправка перед входом, где 1 м/с
        /// даёт около R/v (<see cref="Correction"/>); зато виток выбирается тот, где путь ближе к
        /// цели: тело поворачивается, и след витка ложится иначе. Момент - чтобы остановка пришлась
        /// дальше цели на прицел <see cref="Margin"/>. Промах в плане - только вдоль пути.
        /// </summary>
        private static DeorbitPlan DeorbitInAir(OrbitShape orbit, double earliest, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, Vec3 target, double periapsis, LandingAir air)
        {
            var plan = new DeorbitPlan();
            double time = AlongRoot(orbit, earliest, reference, axis, rate, radius, lander, ground, target, periapsis, 0.0,
                double.NaN, air, 0.0);
            if (double.IsNaN(time))
            {
                return plan;
            }
            Vec3 dv;
            OrbitShape down = Burned(orbit, time, periapsis, 0.0, out dv);
            double shift = down != null
                ? Margin(down, time, reference, axis, rate, radius, lander, ground, air) / radius
                : 0.0;

            // Плоскость витка проходит над любой доступной точкой дважды за сутки тела: полусуток хватит.
            double day = rate != 0.0 ? 2.0 * Math.PI / Math.Abs(rate) : orbit.Period;
            int passes = Math.Min(MaxPasses, 1 + (int)Math.Ceiling(0.5 * day / orbit.Period));
            double best = double.NaN;
            double bestAcross = double.PositiveInfinity;
            double guess = time;
            for (int i = 0; i < passes; i++)
            {
                double found = AlongRoot(orbit, earliest, reference, axis, rate, radius, lander, ground, target, periapsis, 0.0,
                    guess, air, shift);
                if (double.IsNaN(found))
                {
                    break;
                }
                double across = Math.Abs(Across(orbit, found, reference, axis, rate, radius, lander, ground, target, periapsis,
                    0.0, air)) * radius;
                if (across < bestAcross - PassGain)
                {
                    best = found;
                    bestAcross = across;
                }
                if (bestAcross < AcrossEnough)
                {
                    break;
                }
                guess = found + orbit.Period;
            }
            if (double.IsNaN(best))
            {
                return plan;
            }

            LandingSpot spot = After(orbit, best, reference, axis, rate, radius, lander, ground, periapsis, 0.0, out dv, air);
            if (!spot.Lands)
            {
                return plan;
            }
            plan.Time = best;
            plan.DeltaV = dv;
            plan.Ahead = shift * radius;
            plan.Across = bestAcross;
            plan.Miss = Math.Abs(Along(orbit, best, reference, axis, rate, radius, lander, ground, target, periapsis, 0.0, air,
                shift)) * radius;
            plan.StopAt = spot.StopAt;
            plan.Found = plan.Miss < Tolerance;
            return plan;
        }

        /// <summary>
        /// Поправка в момент орбиты <paramref name="orbit"/> (<c>Time</c>):
        /// наименьший импульс, гасящий промах на восток и на север, - шагами
        /// Гаусса - Ньютона по производным от пробных импульсов наружу, по
        /// нормали и по ходу; шаг, после которого промах больше, дробится
        /// пополам. Промах там нелинеен: у Муны ошибка схода в 3 м/с - 49 км,
        /// и один шаг гасил их лишь до 14 км. Промах до поправки -
        /// <paramref name="miss"/>, после по расчёту - <paramref name="left"/>, м;
        /// не садится - <c>NaN</c> и ноль.
        /// </summary>
        public static Vec3 Correction(OrbitShape orbit, Vec3 axis, double rate, double radius, Lander lander,
            double ground, Vec3 target, out double miss, out double left, LandingAir air = null)
        {
            Vec3 t = target / target.Length;
            Vec3 dv = new Vec3();
            double e0, n0;
            if (!MissAfter(orbit, dv, axis, rate, radius, lander, ground, t, air, out e0, out n0))
            {
                miss = double.NaN;
                left = double.NaN;
                return dv;
            }
            miss = Math.Sqrt(e0 * e0 + n0 * n0);
            left = miss;
            for (int iteration = 0; iteration < 8 && left > 0.25 * Tolerance; iteration++)
            {
                Vec3 step;
                if (!Step(orbit, dv, axis, rate, radius, lander, ground, t, air, e0, n0, out step))
                {
                    break;
                }
                bool better = false;
                for (int half = 0; half < 6; half++)
                {
                    double e1, n1;
                    if (MissAfter(orbit, dv + step, axis, rate, radius, lander, ground, t, air, out e1, out n1)
                        && Math.Sqrt(e1 * e1 + n1 * n1) < left)
                    {
                        dv = dv + step;
                        e0 = e1;
                        n0 = n1;
                        left = Math.Sqrt(e1 * e1 + n1 * n1);
                        better = true;
                        break;
                    }
                    step = step * 0.5;
                }
                if (!better)
                {
                    break;
                }
            }
            return dv;
        }

        /// <summary>Промах после импульса <paramref name="dv"/> в момент орбиты, м на восток и на север; не садится - <c>false</c>.</summary>
        private static bool MissAfter(OrbitShape orbit, Vec3 dv, Vec3 axis, double rate, double radius, Lander lander,
            double ground, Vec3 target, LandingAir air, out double east, out double north)
        {
            OrbitShape moved = OrbitShape.Of(orbit.Position, orbit.Velocity + dv, orbit.Mu, orbit.Time);
            LandingSpot spot = Predict(moved, orbit.Time, orbit.Time, axis, rate, radius, lander, ground, air);
            if (!spot.Lands)
            {
                east = double.NaN;
                north = double.NaN;
                return false;
            }
            Miss(spot.Point, target, axis, radius, out east, out north);
            return true;
        }

        /// <summary>
        /// Шаг Гаусса - Ньютона от импульса <paramref name="dv"/> с промахом
        /// (e0, n0): производные - по пробным импульсам наружу, по нормали и
        /// по ходу, шаг - наименьший x с J·x = −промах: x = −Jᵀ·(J·Jᵀ)⁻¹·промах.
        /// </summary>
        private static bool Step(OrbitShape orbit, Vec3 dv, Vec3 axis, double rate, double radius, Lander lander,
            double ground, Vec3 target, LandingAir air, double e0, double n0, out Vec3 step)
        {
            step = new Vec3();
            Vec3 r = orbit.Position;
            Vec3 up = r / r.Length;
            Vec3 normal = orbit.Normal / orbit.Normal.Length;
            Vec3 ahead = Vec3.Cross(normal, up);
            var basis = new[] { up, normal, ahead };
            var de = new double[3];
            var dn = new double[3];
            for (int k = 0; k < 3; k++)
            {
                double ek, nk;
                if (!MissAfter(orbit, dv + basis[k] * Probe, axis, rate, radius, lander, ground, target, air, out ek, out nk))
                {
                    continue;
                }
                de[k] = (ek - e0) / Probe;
                dn[k] = (nk - n0) / Probe;
            }

            double a11 = de[0] * de[0] + de[1] * de[1] + de[2] * de[2];
            double a12 = de[0] * dn[0] + de[1] * dn[1] + de[2] * dn[2];
            double a22 = dn[0] * dn[0] + dn[1] * dn[1] + dn[2] * dn[2];
            double det = a11 * a22 - a12 * a12;
            if (Math.Abs(det) < 1e-12 * Math.Max(1.0, a11 * a22))
            {
                return false;
            }
            double y1 = (a22 * e0 - a12 * n0) / det;
            double y2 = (a11 * n0 - a12 * e0) / det;
            for (int k = 0; k < 3; k++)
            {
                step = step + basis[k] * -(de[k] * y1 + dn[k] * y2);
            }
            return true;
        }

        /// <summary>
        /// Момент схода, при котором цель - на пути: сначала по точке падения
        /// без торможения на витке от <paramref name="earliest"/> (переход
        /// угла вдоль пути с плюса на минус), потом по полной точке остановки
        /// секущими. <paramref name="guess"/> - прежний момент: тогда только
        /// уточнить.
        /// </summary>
        private static double AlongRoot(OrbitShape orbit, double earliest, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, Vec3 target, double periapsis, double side, double guess,
            LandingAir air, double shift)
        {
            double time = guess;
            if (double.IsNaN(time))
            {
                time = ImpactRoot(orbit, earliest, reference, axis, rate, radius, lander, ground, target, periapsis, side,
                    air, shift);
                if (double.IsNaN(time))
                {
                    return double.NaN;
                }
            }

            // Точка остановки уходит вперёд со сходом на угловую скорость
            // аппарата - с неё первый шаг секущих.
            double motion = 2.0 * Math.PI / orbit.Period;
            double t0 = time;
            double a0 = Along(orbit, t0, reference, axis, rate, radius, lander, ground, target, periapsis, side, air, shift);
            if (double.IsNaN(a0))
            {
                return double.NaN;
            }
            double t1 = Math.Max(earliest, t0 + a0 / motion);
            // С воздухом расчёт гладкий, а орбита быстрая: 0,05 с у Кербина - 110 м, больше допуска.
            double still = air != null ? 0.002 : 0.05;
            for (int i = 0; i < Refine; i++)
            {
                if (Math.Abs(t1 - t0) < still || Math.Abs(a0) * radius < 0.1 * Tolerance)
                {
                    return t0;
                }
                double a1 = Along(orbit, t1, reference, axis, rate, radius, lander, ground, target, periapsis, side, air, shift);
                if (double.IsNaN(a1))
                {
                    return double.NaN;
                }
                double slope = (a1 - a0) / (t1 - t0);
                double next = Math.Abs(slope) > 1e-12 ? t1 - a1 / slope : t1 + a1 / motion;
                // Секущая не уводит дальше четверти витка: там корень другого прохода.
                next = Math.Max(earliest, Math.Min(t1 + 0.25 * orbit.Period, Math.Max(t1 - 0.25 * orbit.Period, next)));
                t0 = t1;
                a0 = a1;
                t1 = next;
            }
            return Math.Abs(a0) * radius < Tolerance ? t0 : double.NaN;
        }

        /// <summary>Момент схода по точке падения без торможения: скан по витку, потом делением.</summary>
        private static double ImpactRoot(OrbitShape orbit, double earliest, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, Vec3 target, double periapsis, double side, LandingAir air,
            double shift)
        {
            double period = orbit.Period;
            double previous = double.NaN;
            double previousTime = earliest;
            for (int i = 0; i <= Samples; i++)
            {
                double time = earliest + period * i / Samples;
                double along = air != null
                    ? Along(orbit, time, reference, axis, rate, radius, lander, ground, target, periapsis, side, air, shift)
                    : ImpactAlong(orbit, time, reference, axis, rate, radius, ground, target, periapsis, side);
                if (!double.IsNaN(along) && !double.IsNaN(previous) && previous > 0.0 && along <= 0.0
                    && previous < 0.5 * Math.PI && along > -0.5 * Math.PI)
                {
                    double lo = previousTime;
                    double hi = time;
                    for (int k = 0; k < 40 && hi - lo > 0.5; k++)
                    {
                        double mid = 0.5 * (lo + hi);
                        double a = air != null
                            ? Along(orbit, mid, reference, axis, rate, radius, lander, ground, target, periapsis, side, air, shift)
                            : ImpactAlong(orbit, mid, reference, axis, rate, radius, ground, target, periapsis, side);
                        if (double.IsNaN(a) || a > 0.0)
                        {
                            lo = mid;
                        }
                        else
                        {
                            hi = mid;
                        }
                    }
                    return 0.5 * (lo + hi);
                }
                previous = along;
                previousTime = time;
            }
            return double.NaN;
        }

        /// <summary>Угол вдоль пути от точки падения без торможения до цели, рад; не падает - <c>NaN</c>.</summary>
        private static double ImpactAlong(OrbitShape orbit, double time, double reference, Vec3 axis, double rate,
            double radius, double ground, Vec3 target, double periapsis, double side)
        {
            Vec3 dv;
            OrbitShape after = Burned(orbit, time, periapsis, side, out dv);
            if (after == null)
            {
                return double.NaN;
            }
            double impact = after.NextDescent(radius + ground, time);
            if (double.IsNaN(impact))
            {
                return double.NaN;
            }
            Vec3 r, v;
            after.StateAt(impact, out r, out v);
            Vec3 up = r / r.Length;
            Vec3 surface = v - Vec3.Cross(axis * rate, r);
            Vec3 flat = surface - up * Vec3.Dot(surface, up);
            if (flat.Length < 1e-6)
            {
                return double.NaN;
            }
            double back = -rate * (impact - reference);
            var spot = new LandingSpot
            {
                Lands = true,
                Point = Rotate(up, axis, back),
                Heading = Rotate(flat / flat.Length, axis, back),
            };
            double along, across;
            Offset(spot, target, out along, out across);
            return along;
        }

        /// <summary>Угол вдоль пути от точки остановки до цели после схода в <paramref name="time"/>, рад.</summary>
        private static double Along(OrbitShape orbit, double time, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, Vec3 target, double periapsis, double side, LandingAir air,
            double shift)
        {
            Vec3 dv;
            LandingSpot spot = After(orbit, time, reference, axis, rate, radius, lander, ground, periapsis, side, out dv, air);
            if (!spot.Lands)
            {
                return double.NaN;
            }
            double along, across;
            Offset(spot, target, out along, out across);
            return along + shift;
        }

        /// <summary>Угол поперёк пути от точки остановки до цели после схода, рад.</summary>
        private static double Across(OrbitShape orbit, double time, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, Vec3 target, double periapsis, double side, LandingAir air)
        {
            Vec3 dv;
            LandingSpot spot = After(orbit, time, reference, axis, rate, radius, lander, ground, periapsis, side, out dv, air);
            if (!spot.Lands)
            {
                return double.NaN;
            }
            double along, across;
            Offset(spot, target, out along, out across);
            return across;
        }

        /// <summary>Точка остановки после схода в <paramref name="time"/>; импульс - <paramref name="dv"/>.</summary>
        private static LandingSpot After(OrbitShape orbit, double time, double reference, Vec3 axis, double rate,
            double radius, Lander lander, double ground, double periapsis, double side, out Vec3 dv, LandingAir air)
        {
            OrbitShape after = Burned(orbit, time, periapsis, side, out dv);
            return after != null
                ? Predict(after, time, reference, axis, rate, radius, lander, ground, air)
                : new LandingSpot();
        }

        /// <summary>
        /// Орбита после схода в <paramref name="time"/>: горизонтально против
        /// хода до перицентра <paramref name="periapsis"/> (<see cref="OrbitBurn.ToPeriapsis"/>)
        /// плюс <paramref name="side"/> м/с по нормали. Перицентр уже ниже - без
        /// импульса против хода. Нельзя - <c>null</c>.
        /// </summary>
        private static OrbitShape Burned(OrbitShape orbit, double time, double periapsis, double side, out Vec3 dv)
        {
            Vec3 r, v;
            orbit.StateAt(time, out r, out v);
            dv = new Vec3();
            if (orbit.Periapsis > periapsis)
            {
                PlanTrouble trouble = OrbitBurn.ToPeriapsis(r, v, orbit.Mu, periapsis, out dv);
                if (trouble != PlanTrouble.None)
                {
                    return null;
                }
            }
            Vec3 normal = orbit.Normal / orbit.Normal.Length;
            dv = dv + normal * side;
            return OrbitShape.Of(r, v + dv, orbit.Mu, time);
        }

        /// <summary>Углы от точки остановки до цели, рад: вдоль пути (вперёд - плюс) и поперёк.</summary>
        private static void Offset(LandingSpot spot, Vec3 target, out double along, out double across)
        {
            along = Math.Atan2(Vec3.Dot(target, spot.Heading), Vec3.Dot(target, spot.Point));
            Vec3 normal = Vec3.Cross(spot.Point, spot.Heading);
            across = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(target, normal))));
        }

        /// <summary>Поворот вектора вокруг единичной оси на угол, рад, - против часовой, если смотреть с конца оси.</summary>
        public static Vec3 Rotate(Vec3 v, Vec3 axis, double angle)
        {
            double cos = Math.Cos(angle);
            double sin = Math.Sin(angle);
            return v * cos + Vec3.Cross(axis, v) * sin + axis * (Vec3.Dot(axis, v) * (1.0 - cos));
        }

        /// <summary>Любой единичный вектор поперёк <paramref name="v"/>.</summary>
        private static Vec3 Any(Vec3 v)
        {
            Vec3 other = Math.Abs(v.X) < 0.9 ? new Vec3(1.0, 0.0, 0.0) : new Vec3(0.0, 1.0, 0.0);
            Vec3 p = other - v * (Vec3.Dot(other, v) / Vec3.Dot(v, v));
            return p / p.Length;
        }
    }
}
