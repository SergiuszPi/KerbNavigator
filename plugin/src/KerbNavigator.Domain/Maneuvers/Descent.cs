using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Посадочный аппарат для расчёта торможения.</summary>
    public struct Lander
    {
        /// <summary>Полная тяга работающих двигателей, кН, - у поверхности, с ограничителем.</summary>
        public double Thrust;

        /// <summary>Масса, т.</summary>
        public double Mass;

        /// <summary>Удельный импульс, с: по нему убывает масса, и к концу торможение сильнее. Ноль - без расхода.</summary>
        public double Isp;

        /// <summary>Сопротивление: его ускорение - DragK·ρ·v², м²/кг; без атмосферы - ноль.</summary>
        public double DragK;

        /// <summary>
        /// Ускорение вращения без тяги, рад/с²: чем аппарат встанет вертикально после торможения
        /// (<see cref="Descent.TurnReserve"/>). Ноль - запас постоянный, <see cref="Descent.Reserve"/>.
        /// </summary>
        public double TurnAccel;

        /// <summary>
        /// Ниже какой высоты над рельефом не должна кончаться остановка, м; ноль - как велит разворот. 2027-01-01, просьба
        /// автора: в точку - гасить скорость над точкой и спускаться отвесно, <see cref="Descent.PointGate"/>.
        /// </summary>
        public double Gate;

        public Lander(double thrust, double mass, double isp, double dragK)
        {
            Thrust = thrust;
            Mass = mass;
            Isp = isp;
            DragK = dragK;
            TurnAccel = 0.0;
            Gate = 0.0;
        }

        /// <summary>Ускорение полной тяги, м/с²: кН на тонну.</summary>
        public double Acceleration
        {
            get { return Mass > 0.0 ? Thrust / Mass : 0.0; }
        }
    }

    /// <summary>Чем кончится торможение на полной тяге из нынешнего состояния (<see cref="Descent.Brake"/>).</summary>
    public struct BrakeStop
    {
        /// <summary>Остановится ли: скорость сходит на нет. Тяги мало - нет.</summary>
        public bool Stops;

        /// <summary>Сколько высоты аппарат потеряет до остановки, м.</summary>
        public double Drop;

        /// <summary>Путь по поверхности до остановки, м.</summary>
        public double Distance;

        /// <summary>Секунды до остановки.</summary>
        public double Time;

        /// <summary>Наименьший запас над рельефом по пути, м; ниже нуля - врежется.</summary>
        public double Clearance;

        /// <summary>Как далеко от вертикали нос к концу торможения, рад: нос - против скорости, и скорость упала до <see cref="Descent.FinalSpeed"/>.</summary>
        public double Tilt;

        /// <summary>Какой запас над рельефом нужен этому аппарату, м (<see cref="Descent.TurnReserve"/>).</summary>
        public double Reserve;
    }

    /// <summary>
    /// Посадка вкладки Kerb Maneuvers (2026-10-30) - где придётся:
    /// <list type="number">
    /// <item>Сход с орбиты: горизонтальный импульс против хода, пока перицентр
    /// не опустится (<see cref="DeorbitPeriapsis"/>); конец - по остатку импульса
    /// (<see cref="DeorbitLeft"/>).</item>
    /// <item>Торможение: на каждом шаге считается, где остановится аппарат,
    /// если тормозить полной тягой против скорости относительно поверхности
    /// (<see cref="Brake"/>), - с тяжестью, кривизной, расходом топлива и
    /// сопротивлением атмосферы. Запас над рельефом по пути подошёл к нужному
    /// (<see cref="TurnReserve"/>) - тяга (<see cref="BrakeThrottle"/>). Так
    /// торможение начинается в последний разумный момент и держит запас до
    /// самой остановки. Кончается оно, когда скорость ниже 10 м/с и боковая почти
    /// погашена (<see cref="BrakeOver"/>).</item>
    /// <item>Плавный спуск (<see cref="Final"/>): вертикальная скорость по высоте
    /// над рельефом, к касанию - заданная, горизонтальная гасится наклоном тяги;
    /// нос далеко от нужного - тяга убывает (<see cref="NoseShare"/>).</item>
    /// </list>
    /// <para>
    /// Запас и правило конца - с 2026-11-03, после того как «Рудовоз» разбился на Айке.
    /// Торможение тогда прошло точно по расчёту: 62 м, 3,5 м/с вниз и 9,4 м/с вбок. Но тяга
    /// была в 25–28 раз сильнее тяжести, скорость за всё торможение почти не повернула вниз,
    /// и нос остался примерно в 70° от вертикали. Маховики 120 кН·м при инерции 1 600 т·м²
    /// разворачивают на 70° самое меньшее за 8,1 с, а до земли было 8,35 с. Плавный спуск дал
    /// тягу при носе ещё далеко от вертикали - она ушла вбок, и аппарат ударился боком на
    /// 17 м/с. У другого автопилота торможение кончается в 200 м над площадкой, дальше гасится боковая
    /// скорость, и только потом спуск (<c>DecelerationEndAltitude</c>, <c>KillHorizontalVelocity</c>).
    /// </para>
    /// </summary>
    public static class Descent
    {
        /// <summary>
        /// Доля тяги в расчёте торможения: остаток - запас на ошибки ориентации
        /// и тяги, им регулятор и держит аппарат на кривой остановки.
        /// </summary>
        public const double Share = 0.9;

        /// <summary>Запас над рельефом в конце торможения, м, - самое меньшее: дальше - плавный спуск.</summary>
        public const double Reserve = 50.0;

        /// <summary>Запас на разворот - не больше, м: тому, кто и за столько не встанет, хватит и тяги с её подвесом.</summary>
        public const double MaxReserve = 1000.0;

        /// <summary>Полоса, в которой тяга торможения растёт от нуля до полной, м - без поправки на скорость.</summary>
        public const double Band = 50.0;

        /// <summary>Ниже этой скорости относительно поверхности торможение может кончиться, м/с.</summary>
        public const double FinalSpeed = 10.0;

        /// <summary>
        /// Торможение кончается, когда боковая скорость ниже этой, м/с: пока нос смотрит
        /// против движения, погасить её стоит доли секунды, а на плавном спуске - долго.
        /// У Айка там наклон тяги даёт 0,5 м/с²: tg 25° от тяжести.
        /// </summary>
        public const double FinalSide = 2.0;

        /// <summary>Под конец торможения тяга такая, чтобы остаток скорости гасился за столько секунд: без перескока через ноль.</summary>
        public const double TailTime = 0.5;

        /// <summary>Плавный спуск: нос ближе стольких градусов к нужному - тяга полная.</summary>
        public const double FinalAngle = 30.0;

        /// <summary>Плавный спуск: нос дальше стольких градусов от нужного - тяги нет: она ушла бы вбок.</summary>
        public const double FinalDrift = 60.0;

        /// <summary>
        /// Ускорение вращения без тяги слабее этого, рад/с², - нос по тяге не ждать. Такой
        /// аппарат поворачивает сама тяга подвесом, и без неё он так и остался бы на боку.
        /// </summary>
        public const double NoseAccel = 0.01;

        /// <summary>Скорость спуска растёт с высотой на столько в секунду: на 40 м - 10 м/с сверх касания.</summary>
        public const double DescentRate = 0.25;

        /// <summary>Вертикальная скорость догоняет нужную за 1/1,5 с.</summary>
        public const double VerticalGain = 1.5;

        /// <summary>Горизонтальная скорость гасится за 1/0,8 с, если хватает наклона.</summary>
        public const double HorizontalGain = 0.8;

        /// <summary>Наклон тяги от вертикали при спуске - не больше, °.</summary>
        public const double MaxTilt = 25.0;

        /// <summary>
        /// Боковую скорость в плавном спуске считать наперёд: нынешний наклон гонит вбок всё время разворота из него,
        /// на эту долю этого времени. 2027-01-01, подобрано моделью: без неё касаний с боком больше 1,5 м/с вдвое больше.
        /// </summary>
        public const double LeadShare = 0.5;

        /// <summary>Наклон - такой, чтобы эта доля времени разворота из него уложилась в оставшееся (<see cref="TiltLimit"/>).</summary>
        public const double TiltShare = 0.75;

        /// <summary>Гасить снос, пока падаем без тяги: вертикальная часть тяги - не больше этой доли тяжести.</summary>
        public const double EarlyShare = 0.75;

        /// <summary>Сопротивление от этой доли тяжести - аппарат на парашютах: заранее не гасим.</summary>
        private const double ChuteDrag = 0.1;

        /// <summary>Ось наклонена сильнее - тяга не растёт: косинус не меньше этого.</summary>
        private const double MinCos = 0.3;

        /// <summary>Скорость, при которой торможение кончено, м/с.</summary>
        private const double EndSpeed = 0.3;

        /// <summary>Шагов на всё торможение - шаг по ним, в пределах 0,02–0,5 с.</summary>
        private const int StepsPerBrake = 300;

        private const double MinStep = 0.02;
        private const double MaxStep = 0.5;

        /// <summary>Рельеф - через столько шагов: его высота - самое дорогое в расчёте.</summary>
        private const int TerrainEvery = 10;

        /// <summary>Аппарат глубже этого в грунте - дальше считать незачем, м.</summary>
        private const double Crash = 500.0;

        /// <summary>
        /// Перицентр, до которого сходить с орбиты, м над уровнем моря: у тела
        /// с атмосферой - 40 % её высоты (Кербин - 28 км): вход пологий, а
        /// перицентр глубоко в воздухе, и второго витка не будет. Без
        /// атмосферы - на десятую радиуса под поверхность: траектория круто
        /// упирается в грунт, и торможение идёт не над самым рельефом.
        /// </summary>
        public static double DeorbitPeriapsis(bool atmosphere, double atmosphereDepth, double radius)
        {
            return atmosphere && atmosphereDepth > 0.0 ? 0.4 * atmosphereDepth : -0.1 * radius;
        }

        /// <summary>
        /// Импульса схода осталось меньше - сход кончен, м/с. Это промах перицентра, а не запас: у Дюны с 62 км
        /// 0,01 м/с - 15 м, у Кербина со 100 км - 11 м, с орбиты Муны - 77 м.
        /// </summary>
        public const double DeorbitEnd = 0.01;

        /// <summary>
        /// Сколько импульса схода ещё нужно, м/с, и сам импульс (<see cref="OrbitBurn.ToPeriapsis"/>). Ноль - сход
        /// кончен: остаток меньше <see cref="DeorbitEnd"/>, перицентр уже ниже цели (импульс вышел бы по ходу) или
        /// гасить нечего.
        /// <para>
        /// И тяга, и смена фазы идут от этого одного числа (2026-11-04). Прежде тягу гасил порог 0,01 м/с, а фазу менял
        /// перицентр не выше цели, и между ними лежали 15 м перицентра. Выйти из них можно было только прыжком за шаг
        /// физики. «Рудовоз» у Дюны (150 т, 17,5 м/с²; при 5 % тяги шаг 0,0175 м/с) встал на 20 002,7 м с остатком
        /// 0,0019 м/с: двигатель выключен, фаза «сход», ускорения времени нет, игрок ждёт. Такой исход выходит у него в
        /// 57 % сходов, а у всех, кто слабее 10 м/с², - всегда.
        /// </para>
        /// </summary>
        /// <param name="r">Положение от центра тела, м.</param>
        /// <param name="v">Скорость относительно центра тела, м/с.</param>
        /// <param name="mu">Гравитационный параметр тела, м³/с².</param>
        /// <param name="periapsis">Цель схода от центра тела, м.</param>
        /// <param name="burn">Импульс, м/с; кончен - нулевой.</param>
        public static double DeorbitLeft(Vec3 r, Vec3 v, double mu, double periapsis, out Vec3 burn)
        {
            burn = new Vec3();
            Vec3 dv;
            if (OrbitBurn.ToPeriapsis(r, v, mu, periapsis, out dv) != PlanTrouble.None || Vec3.Dot(dv, v) > 0.0)
            {
                return 0.0;
            }
            double left = dv.Length;
            if (left < DeorbitEnd)
            {
                return 0.0;
            }
            burn = dv;
            return left;
        }

        /// <summary>
        /// Когда кончить ускорение времени: торможение над высшей точкой рельефа или вход в атмосферу, что раньше. Нет ни
        /// того ни другого - <c>NaN</c>. У тел с атмосферой перицентр схода выше рельефа, поэтому там считается вход.
        /// </summary>
        /// <param name="spin">Угловая скорость тела, рад/с, по оси вращения.</param>
        /// <param name="highest">Высшая точка рельефа над уровнем моря, м.</param>
        /// <param name="bottom">От центра масс до низа аппарата, м.</param>
        /// <param name="depth">Высота атмосферы, м; нет - ноль.</param>
        public static double WarpEnd(OrbitShape orbit, Vec3 spin, double radius, Lander lander, double highest, double bottom,
            double depth, double now)
        {
            double result = double.NaN;
            double until = orbit.NextDescent(radius + highest, now);
            if (!double.IsNaN(until))
            {
                result = BrakeTime(orbit, spin, radius, lander, highest + bottom, now, until);
            }
            if (depth > 0.0)
            {
                double entry = orbit.NextDescent(radius + depth, now);
                if (!double.IsNaN(entry) && (double.IsNaN(result) || entry < result))
                {
                    result = entry;
                }
            }
            return result;
        }

        /// <summary>
        /// Какой запас над рельефом нужен в конце торможения, м (2026-11-03):
        /// <see cref="Reserve"/> и всё, что аппарат пролетит, пока встаёт вертикально из наклона
        /// <paramref name="tilt"/> рад, - без тяги, с тяжестью и с остатком скорости
        /// <see cref="FinalSide"/>. Разворачиваться нечем (ускорение ноль) - просто
        /// <see cref="Reserve"/>; не больше <see cref="MaxReserve"/>.
        /// </summary>
        /// <param name="accel">Ускорение вращения без тяги, рад/с².</param>
        public static double TurnReserve(double tilt, double accel, double gravity)
        {
            if (accel <= 0.0)
            {
                return Reserve;
            }
            double time = AttitudeRegulator.TurnTime(tilt, accel);
            return Math.Min(MaxReserve, Reserve + 0.5 * gravity * time * time + FinalSide * time);
        }

        /// <summary>
        /// Кончено ли торможение: скорость ниже <see cref="FinalSpeed"/>, а боковая - ниже
        /// <see cref="FinalSide"/>; или земля уже близко - вдвое ниже нужного запаса, и ждать нечего.
        /// </summary>
        public static bool BrakeOver(double speed, double horizontal, double height, double reserve)
        {
            return speed < FinalSpeed && (horizontal < FinalSide || height < 0.5 * reserve);
        }

        /// <summary>
        /// Предел тяги под конец торможения: остаток скорости - за <see cref="TailTime"/>. На
        /// 30 м/с² и шаге кадра полная тяга перешла бы через ноль, и нос, что смотрит против
        /// скорости, развернуло бы; а так скорость сходит плавно.
        /// </summary>
        public static double Tail(double speed, double accel)
        {
            return accel > 0.0 ? Math.Min(1.0, speed / (accel * TailTime)) : 1.0;
        }

        /// <summary>
        /// Доля тяги торможения: по запасу (<paramref name="want"/>, <see cref="BrakeThrottle"/>) и не
        /// больше <see cref="Tail"/>. Ниже <see cref="FinalSpeed"/> запас уже ни при чём: остался бок, его
        /// и гасим, пока нос смотрит против движения, - иначе аппарат упал бы с ним на плавный спуск.
        /// </summary>
        public static double BrakeShare(double want, double speed, double accel)
        {
            double tail = Tail(speed, accel);
            return speed < FinalSpeed ? tail : Math.Min(want, tail);
        }

        /// <summary>
        /// Доля тяги плавного спуска по углу носа от нужного направления, °: до
        /// <see cref="FinalAngle"/> вся, к <see cref="FinalDrift"/> - ноль. Без момента, кроме
        /// подвеса (<see cref="NoseAccel"/>), - вся.
        /// </summary>
        /// <param name="accel">Ускорение вращения без тяги, рад/с².</param>
        public static double NoseShare(double angle, double accel)
        {
            return accel < NoseAccel ? 1.0 : Burn.AngleShare(angle, FinalAngle, FinalDrift);
        }

        /// <summary>
        /// На сколько секунд тяга опоздает из-за носа: он в <paramref name="angle"/> рад от нужного,
        /// а полной она станет в <paramref name="ready"/> рад. Хвост разворота общий, поэтому - разность.
        /// </summary>
        /// <param name="accel">Ускорение вращения без тяги, рад/с²; ноль - опоздания не считаем.</param>
        public static double Late(double angle, double ready, double accel)
        {
            return accel <= 0.0 || angle <= ready
                ? 0.0
                : AttitudeRegulator.TurnTime(angle, accel) - AttitudeRegulator.TurnTime(ready, accel);
        }

        /// <summary>
        /// Торможение на полной тяге (её <see cref="Share"/>) против скорости
        /// относительно поверхности - до остановки. Плоскость движения -
        /// вертикаль и горизонтальная скорость; тяжесть μ/r², кривизна
        /// (v²/r вверх и −v_r·v/r по горизонтали), расход топлива - масса
        /// убывает, но не ниже пятой части, - и сопротивление DragK·ρ(h)·v².
        /// Метод средней точки, шаг - около 1/300 торможения. Вращение тела
        /// уже в скорости относительно поверхности; Кориолиса нет.
        /// </summary>
        /// <param name="altitude">Высота низа аппарата над уровнем моря, м.</param>
        /// <param name="vertical">Вертикальная скорость, м/с, вверх - плюс.</param>
        /// <param name="horizontal">Горизонтальная скорость относительно поверхности, м/с.</param>
        /// <param name="density">Плотность воздуха по высоте, кг/м³; <c>null</c> - вакуум.</param>
        /// <param name="terrain">Высота рельефа над уровнем моря по пути, м: от пройденного по поверхности.</param>
        public static BrakeStop Brake(double altitude, double vertical, double horizontal, double radius, double mu,
            Lander lander, Func<double, double> density, Func<double, double> terrain)
        {
            var stop = new BrakeStop { Clearance = double.PositiveInfinity };
            double force = lander.Thrust > 0.0 && lander.Mass > 0.0 ? Share * lander.Thrust : 0.0;
            double flow = force > 0.0 && lander.Isp > 0.0 ? force / (lander.Isp * Burn.G0) : 0.0;
            double lightest = 0.2 * lander.Mass;

            double z = altitude;
            double vz = vertical;
            double vx = Math.Max(0.0, horizontal);
            double m = lander.Mass;
            double x = 0.0;
            double t = 0.0;
            double speed = Math.Sqrt(vx * vx + vz * vz);

            double gravity = mu / ((radius + z) * (radius + z));
            double net = (m > 0.0 ? force / m : 0.0) - gravity;
            double guess = net > 0.05 ? speed / net : 600.0;
            double dt = Math.Max(MinStep, Math.Min(MaxStep, guess / StepsPerBrake));
            double limit = 3.0 * guess + 600.0;
            double tilt = Math.Atan2(vx, -vz);

            for (int i = 0; ; i++)
            {
                if (speed >= FinalSpeed)
                {
                    tilt = Math.Atan2(vx, -vz);
                }
                if (i % TerrainEvery == 0)
                {
                    double clear = z - terrain(x);
                    stop.Clearance = Math.Min(stop.Clearance, clear);
                    if (clear < -Crash)
                    {
                        break;
                    }
                }
                if (speed <= EndSpeed)
                {
                    stop.Stops = true;
                    break;
                }
                if (t >= limit)
                {
                    break;
                }

                double ax1, az1, ax2, az2;
                Accel(z, vx, vz, m, force, lander.DragK, density, radius, mu, out ax1, out az1);
                double hz = z + 0.5 * dt * vz;
                double hvx = vx + 0.5 * dt * ax1;
                double hvz = vz + 0.5 * dt * az1;
                double half = hvx * vx + hvz * vz;
                if (half <= 0.0)
                {
                    // Скорость прошла через ноль уже в первой половине шага (2026-11-03). Считать
                    // дальше нельзя: тяга в середине шага развернётся и толкнёт вперёд, скорость
                    // так и будет метаться около нуля, а аппарат - падать до предела времени.
                    // На длинном торможении, шаг 0,5 с, такое случалось: запас скакал на километры.
                    double start = vx * vx + vz * vz;
                    double share = 0.5 * start / (start - half);
                    x += 0.5 * vx * dt * share * radius / (radius + z);
                    z += 0.5 * vz * dt * share;
                    t += dt * share;
                    stop.Stops = true;
                    break;
                }
                double hm = Math.Max(lightest, m - 0.5 * dt * flow);
                Accel(hz, hvx, hvz, hm, force, lander.DragK, density, radius, mu, out ax2, out az2);

                double nvx = vx + dt * ax2;
                double nvz = vz + dt * az2;
                double before = vx * vx + vz * vz;
                double along = nvx * vx + nvz * vz;
                if (along <= 0.0)
                {
                    // Скорость прошла через ноль внутри шага: остановка - на той
                    // доле шага, где она поперёк прежней, скорость там линейна.
                    double part = before / (before - along);
                    x += hvx * dt * part * radius / (radius + hz);
                    z += hvz * dt * part;
                    t += dt * part;
                    stop.Stops = true;
                    break;
                }

                x += hvx * dt * radius / (radius + hz);
                z += hvz * dt;
                vx = nvx;
                vz = nvz;
                m = Math.Max(lightest, m - dt * flow);
                t += dt;
                speed = Math.Sqrt(vx * vx + vz * vz);
            }

            stop.Clearance = Math.Min(stop.Clearance, z - terrain(x));
            stop.Drop = altitude - z;
            stop.Distance = x;
            stop.Time = t;
            stop.Tilt = tilt;
            double end = radius + z;
            stop.Reserve = Math.Max(lander.Gate, TurnReserve(tilt, lander.TurnAccel, mu / (end * end)));
            return stop;
        }

        /// <summary>
        /// Тяга торможения по запасу над рельефом из <see cref="Brake"/>: запас
        /// больше нужного на полосу - ноль, к самому запасу - полная. Полоса шире на
        /// вертикальную скорость за время набора тяги (<see cref="Burn.SpoolUp"/>):
        /// тяга растёт не сразу, и начинать надо раньше. На кривой остановки нужна
        /// доля <see cref="Share"/> - там регулятор и держит аппарат, чуть выше запаса.
        /// </summary>
        /// <param name="reserve">Нужный запас, м: <see cref="BrakeStop.Reserve"/>.</param>
        public static double BrakeThrottle(double clearance, double vertical, double reserve = Reserve)
        {
            double band = Band + Math.Abs(vertical) * Burn.SpoolUp;
            return Math.Max(0.0, Math.Min(1.0, (reserve + band - clearance) / band));
        }

        /// <summary>
        /// Торможение с воздухом в трёх осях (2026-11-03), для посадки в точку: то же, что
        /// <see cref="Brake"/>, но без плоскости движения. У Кербина на 2 км/с сила Кориолиса -
        /// 1 м/с², для долгого торможения это 2–3 км: плоский расчёт её не знает. И сопротивление
        /// - по числу Маха на каждом участке: K у звукового барьера на 35 % больше дозвукового.
        /// Оси - инерциальные, как у орбит; поверхность вращается с <paramref name="spin"/>.
        /// </summary>
        /// <param name="terrain">Высота рельефа над уровнем моря по пути, м: от пройденного по поверхности.</param>
        /// <param name="point">Где остановится, от центра тела, единичный: в тех же осях, на момент остановки.</param>
        public static BrakeStop BrakeInAir(Vec3 position, Vec3 velocity, Vec3 spin, double radius, double mu, Lander lander,
            LandingAir air, Func<double, double> terrain, out Vec3 point)
        {
            var stop = new BrakeStop { Clearance = double.PositiveInfinity };
            double force = lander.Thrust > 0.0 && lander.Mass > 0.0 ? Share * lander.Thrust : 0.0;
            // Расход от высоты не зависит: наверху растёт удельный импульс, а с ним тяга.
            double flow = force > 0.0 && lander.Isp > 0.0 ? force / (lander.Isp * Burn.G0) : 0.0;
            double lightest = 0.2 * lander.Mass;

            Vec3 r = position;
            Vec3 v = velocity;
            double m = lander.Mass;
            double x = 0.0;
            double t = 0.0;
            Vec3 surface = v - Vec3.Cross(spin, r);
            double speed = surface.Length;
            double rn = r.Length;
            double start = rn - radius;

            double net = (m > 0.0 ? force / m : 0.0) - mu / (rn * rn);
            double guess = net > 0.05 ? speed / net : 600.0;
            double dt = Math.Max(MinStep, Math.Min(MaxStep, guess / StepsPerBrake));
            double limit = 3.0 * guess + 600.0;
            double k = 0.0;
            double tilt = OrbitShape.Angle(surface * -1.0, r) * Math.PI / 180.0;

            for (int i = 0; ; i++)
            {
                if (speed >= FinalSpeed)
                {
                    tilt = OrbitShape.Angle(surface * -1.0, r) * Math.PI / 180.0;
                }
                if (i % TerrainEvery == 0)
                {
                    k = air.K(rn - radius, speed);
                    if (air.Thrust != null)
                    {
                        force = Share * air.Thrust(rn - radius);
                    }
                    double clear = rn - radius - terrain(x);
                    stop.Clearance = Math.Min(stop.Clearance, clear);
                    if (clear < -Crash)
                    {
                        break;
                    }
                }
                if (speed <= EndSpeed)
                {
                    stop.Stops = true;
                    break;
                }
                if (t >= limit)
                {
                    break;
                }

                Vec3 a1 = AirAccel(r, v, spin, m, force, k * lander.Mass / m, air, radius, mu);
                Vec3 hr = r + v * (0.5 * dt);
                Vec3 hv = v + a1 * (0.5 * dt);
                Vec3 hs = hv - Vec3.Cross(spin, hr);
                double half = Vec3.Dot(hs, surface);
                if (half <= 0.0)
                {
                    // Как у Brake: скорость прошла через ноль в первой половине шага.
                    double part = 0.5 * dt * speed * speed / (speed * speed - half);
                    r = r + (v + a1 * (0.5 * part)) * part;
                    x += 0.5 * speed * part;
                    t += part;
                    stop.Stops = true;
                    break;
                }
                double hm = Math.Max(lightest, m - 0.5 * dt * flow);
                Vec3 a2 = AirAccel(hr, hv, spin, hm, force, k * lander.Mass / hm, air, radius, mu);
                Vec3 up = hr / hr.Length;
                double flat = (hs - up * Vec3.Dot(hs, up)).Length * radius / hr.Length;
                Vec3 nr = r + hv * dt;
                Vec3 nv = v + a2 * dt;
                Vec3 ns = nv - Vec3.Cross(spin, nr);
                double along = Vec3.Dot(ns, surface);
                if (along <= 0.0)
                {
                    double part = speed * speed / (speed * speed - along);
                    r = r + hv * (dt * part);
                    x += flat * dt * part;
                    t += dt * part;
                    stop.Stops = true;
                    break;
                }

                r = nr;
                v = nv;
                x += flat * dt;
                m = Math.Max(lightest, m - dt * flow);
                t += dt;
                surface = ns;
                speed = surface.Length;
                rn = r.Length;
            }

            rn = r.Length;
            stop.Clearance = Math.Min(stop.Clearance, rn - radius - terrain(x));
            stop.Drop = start - (rn - radius);
            stop.Distance = x;
            stop.Time = t;
            stop.Tilt = tilt;
            stop.Reserve = TurnReserve(tilt, lander.TurnAccel, mu / (rn * rn));
            point = r / rn;
            return stop;
        }

        private static Vec3 AirAccel(Vec3 r, Vec3 v, Vec3 spin, double m, double force, double k, LandingAir air, double radius,
            double mu)
        {
            double rn = r.Length;
            Vec3 surface = v - Vec3.Cross(spin, r);
            double speed = surface.Length;
            Vec3 a = r * (-mu / (rn * rn * rn));
            if (speed < 1e-9)
            {
                return a;
            }
            double brake = (m > 0.0 ? force / m : 0.0) + k * air.Density(rn - radius) * speed * speed;
            return a - surface * (brake / speed);
        }

        /// <summary>
        /// Тяга торможения при посадке в точку (2026-11-03). У <see cref="BrakeThrottle"/> на
        /// кривой остановки доля ниже <see cref="Share"/>, пока запас не подойдёт к
        /// <see cref="Reserve"/>: на долгом торможении - 0,75–0,85 вместо 0,9, и аппарат
        /// улетал на 2–4 км дальше расчёта. Здесь верхняя половина полосы поднимает тягу до
        /// <see cref="Share"/>, и дальше до самого запаса она такая, как в расчёте; ниже запаса -
        /// растёт до полной.
        /// </summary>
        /// <param name="reserve">Нужный запас, м: <see cref="BrakeStop.Reserve"/>.</param>
        public static double PointThrottle(double clearance, double vertical, double reserve = Reserve)
        {
            double band = Band + Math.Abs(vertical) * Burn.SpoolUp;
            double above = clearance - reserve;
            if (above >= band)
            {
                return 0.0;
            }
            if (above >= 0.5 * band)
            {
                return Share * (band - above) / (0.5 * band);
            }
            return above >= 0.0 ? Share : Math.Min(1.0, Share + (1.0 - Share) * -above / (0.5 * Reserve));
        }

        /// <summary>Тяга торможения в точку не ниже этой доли: слабее тормозить - долго висеть над рельефом и жечь топливо.</summary>
        public const double PointLeast = 0.6;

        /// <summary>Торможение в точку начинать по дальности, только если останавливаться не выше этого над рельефом, м.</summary>
        private const double RangeHigh = 1500.0;

        /// <summary>Бисекций тяги торможения в точку: шестой хватает на 0,6 % тяги.</summary>
        private const int RangeSteps = 6;

        /// <summary>
        /// Тяга торможения при посадке в точку без атмосферы (2026-12-10): та, с которой остановка
        /// придётся на цель. Раньше тяга шла только по запасу над рельефом (<see cref="BrakeThrottle"/>).
        /// Расчёт схода считает, что <see cref="Share"/> тяги идёт с первой секунды, а по запасу она
        /// набиралась постепенно: аппарат проседал на 250 м ниже расчёта и на пологом пути улетал на
        /// километры дальше. На Муне вышло 4,7 км мимо, и сел на крутом склоне.
        /// Промах же самого схода во время торможения не исправлял никто.
        /// <para>
        /// До торможения: пора, когда подошёл запас, как раньше, или когда с <see cref="Share"/> тяги
        /// остановка уже дальше цели. В торможении: наименьшая тяга от <see cref="PointLeast"/> до
        /// полной, с которой остановка не дальше цели и не ниже нужного запаса.
        /// </para>
        /// </summary>
        /// <param name="range">Сколько до цели по поверхности вдоль хода, м; позади - меньше нуля.</param>
        /// <param name="late">Через сколько секунд пойдёт тяга (<see cref="Late"/>): за это время уходит высота.</param>
        /// <param name="braking">Уже тормозим.</param>
        /// <param name="stop">Остановка с расчётной тягой; запас - уже без потери за <paramref name="late"/>.</param>
        /// <returns>Доля тяги; ноль - тормозить рано.</returns>
        public static double PointBrake(double altitude, double vertical, double horizontal, double radius, double mu,
            Lander lander, Func<double, double> terrain, double range, double late, bool braking, out BrakeStop stop)
        {
            stop = Brake(altitude, vertical, horizontal, radius, mu, lander, null, terrain);
            double lost = late * Math.Abs(vertical);
            stop.Clearance -= lost;
            if (!braking)
            {
                if (BrakeThrottle(stop.Clearance, vertical, stop.Reserve) > 0.0)
                {
                    return Share;
                }
                // Дальше четверти радиуса - это ещё цель на следующем витке или почти за спиной.
                bool beyond = stop.Stops && vertical < 0.0 && range > 0.0 && range < 0.25 * radius
                              && stop.Distance >= range && stop.Clearance < RangeHigh;
                return beyond ? Share : 0.0;
            }
            double low = PointLeast;
            double high = 1.0;
            for (int i = 0; i < RangeSteps; i++)
            {
                double share = 0.5 * (low + high);
                Lander part = lander;
                part.Thrust = lander.Thrust * share / Share;
                BrakeStop tried = Brake(altitude, vertical, horizontal, radius, mu, part, null, terrain);
                if (!tried.Stops || tried.Distance > range || tried.Clearance - lost < tried.Reserve)
                {
                    low = share;
                }
                else
                {
                    high = share;
                }
            }
            return high;
        }

        /// <summary>Посадка в точку без атмосферы: на этой высоте над рельефом гасится скорость, дальше - отвесно, м.</summary>
        public const double PointGate = 100.0;

        /// <summary>Насколько перед точкой смотреть рельеф и с каким шагом, м: тормозной путь и снижение перед ним.</summary>
        public const double TopRange = 40000.0;
        private const double TopStep = 250.0;

        /// <summary>
        /// Выше какого уровня идти к точке, м над морем: наибольшая из площадки и рельефа перед ней. 2027-01-01, Муна:
        /// расчёт считал местность ровной на высоте площадки, перед точкой оказалась гора на полтора километра выше,
        /// торможение из-за неё началось на 20 км раньше, и аппарат сел с недолётом. Скорость гасится над этим уровнем,
        /// вниз - отвесно. <paramref name="before"/> - высота рельефа в стольких метрах перед точкой.
        /// </summary>
        public static double ApproachTop(double site, Func<double, double> before)
        {
            double top = site;
            for (double back = TopStep; back <= TopRange; back += TopStep)
            {
                top = Math.Max(top, before(back));
            }
            return top;
        }

        /// <summary>Наклон тяги к точке в торможении - не больше, °.</summary>
        public const double SideTilt = 12.0;

        /// <summary>До остановки меньше стольких секунд - вбок уже не рулим.</summary>
        private const double SideEnd = 4.0;

        /// <summary>Подход к точке над ней: ближе этого, м, наибольшая скорость, м/с, и сколько её на метр расстояния.</summary>
        public const double ApproachRange = 150.0;
        private const double ApproachSpeed = 5.0;
        private const double ApproachGain = 0.3;

        /// <summary>У земли к точке - не быстрее стольких м/с на метр высоты над <see cref="ApproachFloor"/>.</summary>
        private const double ApproachRamp = 0.15;

        /// <summary>...и не быстрее этого, делённого на время разворота из <see cref="MaxTilt"/>, с: остановиться надо успеть.</summary>
        private const double ApproachAgile = 15.0;

        /// <summary>Пока точка дальше, м, ниже <see cref="HoldHeight"/> не спускаться - но не дольше <see cref="HoldTime"/> с.</summary>
        public const double ApproachDone = 5.0;
        public const double HoldHeight = 40.0;
        public const double HoldTime = 25.0;

        /// <summary>Ниже этой высоты к точке не идём: касание с боковой скоростью опрокидывает (модель: 4,8 м/с).</summary>
        public const double ApproachFloor = 15.0;

        /// <summary>
        /// Боковое ускорение тяги в торможении, чтобы остановка пришлась на точку: <paramref name="side"/> - насколько точка
        /// в стороне от пути, м, <paramref name="time"/> - сколько до остановки, с. Знак - как у <paramref name="side"/>.
        /// Прежде торможение в вакууме гасило скорость, где придётся, и промах вбок оставался.
        /// </summary>
        public static double SideAccel(double side, double time, double accel)
        {
            if (time < SideEnd || accel <= 0.0)
            {
                return 0.0;
            }
            double limit = accel * Math.Tan(SideTilt * Math.PI / 180.0);
            return Math.Max(-limit, Math.Min(limit, 4.0 * side / (time * time)));
        }

        /// <summary>
        /// Какой горизонтальной скорости держаться в плавном спуске, чтобы сойтись с точкой в <paramref name="offset"/> от
        /// неё, м. Не быстрее, чем успеешь остановиться: у земли - по высоте (<see cref="ApproachRamp"/>), а кто
        /// поворачивается медленно, тот и идёт тише (<see cref="ApproachAgile"/>).
        /// </summary>
        /// <param name="height">Настоящая высота над рельефом, м.</param>
        /// <param name="turnAccel">Наибольшее ускорение вращения поперёк носа, рад/с².</param>
        public static Vec3 Approach(Vec3 offset, double height, double turnAccel)
        {
            double distance = offset.Length;
            if (distance > ApproachRange || distance < 1e-6 || height < ApproachFloor)
            {
                return new Vec3();
            }
            double speed = Math.Min(Math.Min(ApproachSpeed, ApproachGain * distance), ApproachRamp * (height - ApproachFloor));
            if (turnAccel >= NoseAccel)
            {
                speed = Math.Min(speed, ApproachAgile / AttitudeRegulator.TurnTime(MaxTilt * Math.PI / 180.0, turnAccel));
            }
            return offset * (speed / distance);
        }

        /// <summary>
        /// Скорость спуска на высоте <paramref name="height"/> над рельефом, м/с
        /// вниз: у земли - скорость касания, выше растёт на
        /// <see cref="DescentRate"/> высоты в секунду, но не быстрее 80 % той,
        /// что успеет погасить тяга.
        /// </summary>
        public static double DescentSpeed(double height, double touchdown, double maxAccel, double gravity)
        {
            double h = Math.Max(0.0, height);
            double brake = Math.Max(0.5, Share * maxAccel - gravity);
            return touchdown + Math.Min(DescentRate * h, 0.8 * Math.Sqrt(2.0 * brake * h));
        }

        /// <summary>Сколько секунд до касания по закону спуска v = касание + <see cref="DescentRate"/>·h.</summary>
        public static double TimeToGround(double height, double touchdown)
        {
            return Math.Log(1.0 + DescentRate * Math.Max(0.0, height) / Math.Max(0.1, touchdown)) / DescentRate;
        }

        /// <summary>
        /// Сколько секунд падать без тяги, пока скорость дойдёт до закона спуска: там тяга включится в полную силу, и нос
        /// к тому времени должен стоять. <paramref name="spare"/> - на сколько скорость сейчас меньше нужной, м/с.
        /// </summary>
        public static double TimeToBrake(double spare, double vertical, double gravity)
        {
            if (spare <= 0.0 || gravity <= 0.0)
            {
                return 0.0;
            }
            double a = 0.5 * DescentRate * gravity;
            double b = gravity - DescentRate * vertical;
            return (-b + Math.Sqrt(b * b + 4.0 * a * spare)) / (2.0 * a);
        }

        /// <summary>
        /// Наклон тяги, до которого можно в плавном спуске, рад: не больше <see cref="MaxTilt"/> и не больше того, из
        /// которого аппарат успеет встать за <paramref name="time"/> секунд (<see cref="TiltShare"/> времени разворота:
        /// хвост у регулятора долгий, а наклон в градус касанию не помеха). Разворачиваться нечем, кроме подвеса
        /// (<see cref="NoseAccel"/>), - <see cref="MaxTilt"/>.
        /// </summary>
        /// <param name="turnAccel">Наибольшее ускорение вращения поперёк носа, рад/с².</param>
        public static double TiltLimit(double time, double turnAccel)
        {
            double most = MaxTilt * Math.PI / 180.0;
            if (!(turnAccel >= NoseAccel) || TiltShare * AttitudeRegulator.TurnTime(most, turnAccel) <= time)
            {
                return most;
            }
            double from = 0.0;
            double to = most;
            for (int i = 0; i < 20; i++)
            {
                double half = 0.5 * (from + to);
                if (TiltShare * AttitudeRegulator.TurnTime(half, turnAccel) <= time)
                {
                    from = half;
                }
                else
                {
                    to = half;
                }
            }
            return from;
        }

        /// <summary>
        /// Плавный спуск: куда направить тягу и какую дать долю. По вертикали -
        /// к скорости <see cref="DescentSpeed"/>: нужное ускорение - тяжесть за
        /// вычетом вертикального сопротивления (парашюты) и поправка по
        /// разнице скоростей. По горизонтали - гасить скорость наклоном тяги не
        /// больше <see cref="TiltLimit"/>. Доля - чтобы при нынешнем наклоне оси
        /// вертикальная часть тяги дала нужное. Подниматься не нужно и сносить
        /// нечего - ноль, направление - вверх.
        /// <para>
        /// 2027-01-01, Минмус: 69 т без подвеса (LV-N), на одних маховиках наклон в 25° снимается 7 с. Пока аппарат
        /// падал без тяги, снос 2 м/с не гасили вовсе, в последние 50 м клали нос на 25° и вставать не успевали:
        /// нос ходил из стороны в сторону, касание - с креном 22°. Поэтому у того, кто поворачивает сам: снос гасится
        /// и в падении, малой тягой (<see cref="EarlyShare"/>); наклон - такой, из которого нос встанет до торможения
        /// и до касания; боковая скорость берётся наперёд - с тем, что нынешний наклон добавит, пока нос
        /// разворачивается (<see cref="LeadShare"/>).
        /// </para>
        /// </summary>
        /// <param name="height">Высота для скорости спуска, м: пока аппарат идёт к точке, меньше настоящей.</param>
        /// <param name="horizontal">Горизонтальная скорость относительно поверхности, за вычетом нужной, - вектор.</param>
        /// <param name="up">Вертикаль, единичная.</param>
        /// <param name="nose">Ось аппарата сейчас, единичная.</param>
        /// <param name="dragUp">Вертикальная часть ускорения сопротивления, м/с², вверх - плюс.</param>
        /// <param name="maxAccel">Ускорение полной тяги, м/с².</param>
        /// <param name="ground">Настоящая высота над рельефом, м.</param>
        /// <param name="turnAccel">Наибольшее ускорение вращения поперёк носа, рад/с².</param>
        /// <param name="thrusting">Ускорение тяги сейчас, м/с².</param>
        public static double Final(double height, double vertical, Vec3 horizontal, Vec3 up, Vec3 nose,
            double gravity, double dragUp, double maxAccel, double touchdown, double ground, double turnAccel,
            double thrusting, out Vec3 direction)
        {
            direction = up;
            if (maxAccel <= 0.0)
            {
                return 0.0;
            }
            double spare = DescentSpeed(height, touchdown, maxAccel, gravity) + vertical;
            double lift = gravity - dragUp - VerticalGain * spare;

            Vec3 drift = horizontal;
            double tilt = MaxTilt * Math.PI / 180.0;
            bool turns = turnAccel >= NoseAccel;
            if (turns)
            {
                Vec3 flat = nose - up * Vec3.Dot(nose, up);
                double off = Math.Atan2(flat.Length, Vec3.Dot(nose, up));
                drift += flat * (thrusting * LeadShare * AttitudeRegulator.TurnTime(off, turnAccel));
                tilt = TiltLimit(lift <= 0.0 ? TimeToBrake(spare, vertical, gravity) : TimeToGround(ground, touchdown),
                    turnAccel);
            }
            Vec3 side = drift * -HorizontalGain;
            double length = side.Length;
            // Под парашютами (сопротивление заметно) аппарат висит на них: их не ломать.
            if (turns && dragUp < ChuteDrag * gravity && tilt > 1e-3)
            {
                lift = Math.Max(lift, Math.Min(EarlyShare * gravity, length / Math.Tan(tilt)));
            }
            if (lift <= 0.0)
            {
                return 0.0;
            }

            double room = Math.Tan(tilt) * lift;
            if (length > room)
            {
                side = side * (room / length);
            }
            Vec3 thrust = up * lift + side;
            direction = thrust / thrust.Length;
            double cos = Math.Max(MinCos, Vec3.Dot(nose, up));
            return Math.Min(1.0, lift / (maxAccel * cos));
        }

        /// <summary>
        /// Когда пора тормозить, если лететь по коническому сечению без тяги, -
        /// для ускорения времени: первый момент от <paramref name="after"/> до
        /// <paramref name="until"/>, когда <see cref="BrakeThrottle"/> над
        /// ровным рельефом высотой <paramref name="terrain"/> уже не ноль.
        /// Рельеф берут высшей точкой тела, сопротивления нет - осторожно: на
        /// деле тормозить придётся позже. За 100 отрезков, потом делением до
        /// полусекунды. Ни разу - <paramref name="until"/>.
        /// </summary>
        /// <param name="spin">Угловая скорость тела в осях орбиты, рад/с: скорость поверхности - spin × r.</param>
        public static double BrakeTime(OrbitShape orbit, Vec3 spin, double radius, Lander lander,
            double terrain, double after, double until)
        {
            if (double.IsNaN(until) || until <= after)
            {
                return double.NaN;
            }
            Func<double, double> flat = x => terrain;
            Func<double, bool> due = time =>
            {
                Vec3 r, v;
                orbit.StateAt(time, out r, out v);
                double rn = r.Length;
                Vec3 up = r / rn;
                Vec3 surface = v - Vec3.Cross(spin, r);
                double vz = Vec3.Dot(surface, up);
                double vh = (surface - up * vz).Length;
                BrakeStop stop = Brake(rn - radius, vz, vh, radius, orbit.Mu, lander, null, flat);
                return BrakeThrottle(stop.Clearance, vz, stop.Reserve) > 0.0;
            };

            if (due(after))
            {
                return after;
            }
            const int Samples = 100;
            double previous = after;
            for (int i = 1; i <= Samples; i++)
            {
                double time = after + (until - after) * i / Samples;
                if (!due(time))
                {
                    previous = time;
                    continue;
                }
                double lo = previous;
                double hi = time;
                for (int k = 0; k < 40 && hi - lo > 0.5; k++)
                {
                    double mid = 0.5 * (lo + hi);
                    if (due(mid))
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }
                return lo;
            }
            return until;
        }

        /// <summary>Ускорение в плоскости движения: торможение против скорости, тяжесть, кривизна.</summary>
        internal static void Accel(double z, double vx, double vz, double m, double force, double dragK,
            Func<double, double> density, double radius, double mu, out double ax, out double az)
        {
            double r = radius + z;
            double v = Math.Sqrt(vx * vx + vz * vz);
            double brake = m > 0.0 ? force / m : 0.0;
            if (dragK > 0.0 && density != null)
            {
                brake += dragK * density(z) * v * v;
            }
            double ux = v > 1e-9 ? vx / v : 0.0;
            double uz = v > 1e-9 ? vz / v : 0.0;
            ax = -brake * ux - vx * vz / r;
            az = -brake * uz - mu / (r * r) + vx * vx / r;
        }
    }
}
