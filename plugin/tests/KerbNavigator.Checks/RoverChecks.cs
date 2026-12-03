using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Автопилот ровера (2026-11-03): расчёты по отдельности и поездки на модели. Модель - плоская
    /// карта вокруг нуля широты и долготы: велосипед с запаздыванием руля и тяги, кривая руля по
    /// скорости, сцепление, скатывание, отрыв на гребне и опрокидывание по боковому ускорению.
    /// </summary>
    internal static class RoverChecks
    {
        private static int _passed;
        private static int _failed;

        private const double Deg = Math.PI / 180.0;

        public static int Run()
        {
            _passed = 0;
            _failed = 0;
            Console.WriteLine("Ровер:");
            CheckMath();
            CheckLimits();
            CheckDrives();
            CheckRestart();
            CheckRouteShelf();
            CheckObstacles();
            CheckMapRay();
            CheckMapSurface();
            CheckMapInput();
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed;
        }

        private static void CheckMath()
        {
            Near("1° по экватору на теле 600 км, м", RoverMath.Distance(0.0, 0.0, 0.0, 1.0, 600000.0), 10471.98, 0.01);
            Near("1° по меридиану, м", RoverMath.Distance(10.0, 20.0, 11.0, 20.0, 600000.0), 10471.98, 0.01);
            Near("на север, °", RoverMath.Bearing(0.0, 0.0, 1.0, 0.0), 0.0, 1e-9);
            Near("на восток, °", RoverMath.Bearing(0.0, 0.0, 0.0, 1.0), 90.0, 1e-9);
            Near("на юг, °", RoverMath.Bearing(0.0, 0.0, -1.0, 0.0), 180.0, 1e-9);
            Near("на запад, °", RoverMath.Bearing(0.0, 0.0, 0.0, -1.0), 270.0, 1e-9);
            Near("разница углов через север, °", RoverMath.Wrap(10.0 - 350.0), 20.0, 1e-9);
            Near("разница углов назад, °", RoverMath.Wrap(350.0 - 10.0), -20.0, 1e-9);
            double lat, lon;
            RoverMath.Ahead(40.0, 30.0, 70.0, 5000.0, 600000.0, out lat, out lon);
            Near("пройти 5 км по направлению - и правда 5 км, м", RoverMath.Distance(40.0, 30.0, lat, lon, 600000.0), 5000.0, 1e-6);
            Near("и по тому направлению, °", RoverMath.Bearing(40.0, 30.0, lat, lon), 70.0, 1e-6);
        }

        /// <summary>Выбор точки на карте (2026-11-06): луч и сфера, широта и долгота в осях тела, видимость метки.</summary>
        private static void CheckMapRay()
        {
            double along;
            True("луч в центр сферы задел её", SurfacePick.RaySphere(new Vec3(0.0, 0.0, 10.0), new Vec3(0.0, 0.0, -1.0), 1.0, out along));
            Near("ближняя точка - через 9", along, 9.0, 1e-12);
            SurfacePick.RaySphere(new Vec3(0.0, 0.0, 10.0), new Vec3(0.0, 0.0, -5.0), 1.0, out along);
            Near("направление длиной 5: доля 1,8", along, 1.8, 1e-12);
            True("луч мимо сферы", !SurfacePick.RaySphere(new Vec3(0.0, 1.5, 10.0), new Vec3(0.0, 0.0, -1.0), 1.0, out along));
            True("сфера за спиной - не пересечение", !SurfacePick.RaySphere(new Vec3(0.0, 0.0, 10.0), new Vec3(0.0, 0.0, 1.0), 1.0, out along));
            SurfacePick.RaySphere(new Vec3(0.0, 0.0, 0.0), new Vec3(1.0, 0.0, 0.0), 2.0, out along);
            Near("изнутри сферы - выход из неё", along, 2.0, 1e-12);

            // Как на карте: камера в 5000 км от точки Муны, луч наискось, на 39° от вертикали.
            const double mun = 200000.0;
            Vec3 normal = SurfacePick.Direction(30.0, 40.0);
            Vec3 back = Unit(normal + Unit(Vec3.Cross(new Vec3(0.0, 0.0, 1.0), normal)) * 0.8);
            Vec3 camera = normal * mun + back * 5.0e6;
            True("наискось издалека: задел", SurfacePick.RaySphere(camera, back * -1.0, mun, out along));
            Near("до точки 5000 км, м", along, 5.0e6, 1e-4);
            double lat, lon;
            SurfacePick.LatLon(camera + back * -along, out lat, out lon);
            Near("широта точки, °", lat, 30.0, 1e-9);
            Near("долгота точки, °", lon, 40.0, 1e-9);

            // Оси игры (CelestialBody.GetLatitude): широта - asin(z), долгота - atan2(y, x).
            SurfacePick.LatLon(new Vec3(1.0, 0.0, 0.0), out lat, out lon);
            True("x: 0° и 0°", Math.Abs(lat) < 1e-12 && Math.Abs(lon) < 1e-12);
            SurfacePick.LatLon(new Vec3(0.0, 3.0, 0.0), out lat, out lon);
            Near("y: 90° в. д.", lon, 90.0, 1e-12);
            SurfacePick.LatLon(new Vec3(0.0, -3.0, 0.0), out lat, out lon);
            Near("−y: 90° з. д.", lon, -90.0, 1e-12);
            SurfacePick.LatLon(new Vec3(-2.0, 0.0, 0.0), out lat, out lon);
            Near("−x: 180°", lon, 180.0, 1e-12);
            SurfacePick.LatLon(new Vec3(0.0, 0.0, 2.0), out lat, out lon);
            Near("z: северный полюс", lat, 90.0, 1e-12);
            SurfacePick.LatLon(new Vec3(1.0, 1.0, Math.Sqrt(2.0)), out lat, out lon);
            True("(1, 1, √2): 45° и 45°", Math.Abs(lat - 45.0) < 1e-9 && Math.Abs(lon - 45.0) < 1e-9);
            SurfacePick.LatLon(SurfacePick.Direction(-33.3, -170.4) * 7.0, out lat, out lon);
            True("широта и долгота туда и обратно", Math.Abs(lat + 33.3) < 1e-9 && Math.Abs(lon + 170.4) < 1e-9);

            Vec3 point = new Vec3(mun, 0.0, 0.0);
            True("метка с той стороны, где камера, видна", SurfacePick.Visible(point, new Vec3(3.0 * mun, 0.0, 0.0)));
            True("метка на обратной стороне спрятана", !SurfacePick.Visible(point, new Vec3(-3.0 * mun, 0.0, 0.0)));
            True("метка за краем диска спрятана", !SurfacePick.Visible(point, new Vec3(0.5 * mun, 3.0 * mun, 0.0)));
        }

        private static void CheckMapSurface()
        {
            const double kerbin = 600000.0;
            Vec3 eye = SurfacePick.Direction(10.0, 20.0) * (3.0 * kerbin);
            SurfaceHit hit = SurfacePick.Pick(eye, eye * -1.0, kerbin, kerbin, (lat, lon) => kerbin);
            True("гладкий шар, взгляд в центр: нашёл и сошёлся", hit.Found && hit.Settled);
            True("широта и долгота - 10° и 20°", Math.Abs(hit.Latitude - 10.0) < 1e-9 && Math.Abs(hit.Longitude - 20.0) < 1e-9);
            Near("рельеф спрошен раз", hit.Steps, 1.0, 0.0);
            hit = SurfacePick.Pick(new Vec3(0.0, 0.0, 3.0 * kerbin), new Vec3(1.0, 0.0, 0.0), kerbin, kerbin, (lat, lon) => kerbin);
            True("луч мимо тела: точки нет", !hit.Found);
            hit = SurfacePick.Pick(eye, eye * -1.0, kerbin + 6764.0, kerbin, (lat, lon) => Math.Max(kerbin, kerbin - 500.0));
            Near("дно ниже моря: точка на уровне моря, м", hit.Radius, kerbin, 1e-9);

            // Холмы Муны от −1 до 7 км: пологие (склон до 14°) и крутые (до 39°), взгляд на 40–75° от вертикали.
            // Ответ сверяется с первым пересечением луча с рельефом, найденным шагом в метр и делением пополам.
            // Крутые под 75°: радиус по способу другого автопилота качается и за 50 запросов остаётся в 113 м от точки -
            // выручает деление отрезка пополам.
            Surface("Муна, пологие холмы, 40°", 12.0, 40.0, 10.0, 4);
            Surface("Муна, пологие холмы, 60°", 12.0, 60.0, 20.0, 6);
            Surface("Муна, крутые холмы, 40°", 40.0, 40.0, 20.0, 15);
            Surface("Муна, крутые холмы, 60°", 40.0, 60.0, 20.0, 20);
            Surface("Муна, крутые холмы, 75°", 40.0, 75.0, 20.0, 30);

            // У самого края диска луч идёт над рельефом в слое гор: точка всё равно ставится, у края.
            const double mun = 200000.0;
            Func<double, double, double> hills = Hills(12.0);
            Vec3 edge = new Vec3(mun + 6000.0, 0.0, 0.0);
            hit = SurfacePick.Pick(edge + new Vec3(0.0, -1.0e6, 0.0), new Vec3(0.0, 1.0, 0.0), mun + 7000.0, mun - 1000.0, hills);
            True(string.Format("край диска: точка есть, {0:0.000}° и {1:0.000}°, запросов {2}", hit.Latitude, hit.Longitude, hit.Steps),
                hit.Found && Math.Abs(hit.Latitude) < 5.0 && Math.Abs(hit.Longitude) < 25.0);
        }

        /// <summary>Холмы Муны: середина на 3 км, размах ±4 км, <paramref name="waves"/> волн на радиан.</summary>
        private static Func<double, double, double> Hills(double waves)
        {
            const double mun = 200000.0;
            return (lat, lon) => mun + 3000.0 + 4000.0 * Math.Sin(waves * lat * Deg) * Math.Cos(waves * lon * Deg);
        }

        private static void Surface(string title, double waves, double tilt, double within, int steps)
        {
            const double mun = 200000.0;
            Func<double, double, double> hills = Hills(waves);
            Vec3 normal = SurfacePick.Direction(20.0, -30.0);
            Vec3 east = Unit(Vec3.Cross(new Vec3(0.0, 0.0, 1.0), normal));
            Vec3 back = Unit(normal + east * Math.Tan(tilt * Deg));
            Vec3 camera = normal * (mun + 3000.0) + back * 1.0e6;
            Vec3 ray = back * -1.0;
            SurfaceHit hit = SurfacePick.Pick(camera, ray, mun + 7000.0, mun - 1000.0, hills);

            double from;
            SurfacePick.RaySphere(camera, ray, mun + 7000.0, out from);
            double to = from;
            while (Above(camera + ray * to, hills))
            {
                to += 1.0;
            }
            from = to - 1.0;
            for (int i = 0; i < 60; i++)
            {
                double middle = 0.5 * (from + to);
                if (Above(camera + ray * middle, hills))
                {
                    from = middle;
                }
                else
                {
                    to = middle;
                }
            }
            double lat, lon;
            SurfacePick.LatLon(camera + ray * to, out lat, out lon);
            double miss = RoverMath.Distance(lat, lon, hit.Latitude, hit.Longitude, mun);
            True(string.Format("{0}: нашёл и сошёлся за {1} запросов - не больше {2}", title, hit.Steps, steps),
                hit.Found && hit.Settled && hit.Steps <= steps);
            True(string.Format("{0}: от настоящего пересечения {1:0.0} м - ближе {2:0}", title, miss, within), miss < within);
        }

        private static bool Above(Vec3 point, Func<double, double, double> surface)
        {
            double lat, lon;
            SurfacePick.LatLon(point, out lat, out lon);
            return point.Length > surface(lat, lon);
        }

        private static Vec3 Unit(Vec3 v)
        {
            return v / v.Length;
        }

        /// <summary>Выбор на карте: щелчок без протяжки, отмены, замок паузы вокруг Esc.</summary>
        private static void CheckMapInput()
        {
            var pick = new MapPick();
            MapPickFrame f = Frame(0.0, 100.0, 100.0);
            f.EscapeDown = true;
            f.EscapeHeld = true;
            pick.Step(f);
            True("Esc в обычной игре: замка паузы нет", !pick.HoldPause);

            pick.Begin(0.0);
            f = Frame(0.1, 100.0, 100.0);
            f.MapOn = false;
            True("карта ещё открывается: ждём, замок паузы взят", pick.Step(f) == MapPickEnd.None && pick.Active && pick.HoldPause);
            f = Frame(0.2, 100.0, 100.0);
            f.LeftDown = true;
            pick.Step(f);
            f = Frame(0.3, 104.0, 103.0);
            f.LeftUp = true;
            True("щелчок с дрожью руки в 5 пикс.: точка", pick.Step(f) == MapPickEnd.Picked && !pick.Active);
            True("точка - где отпустили", pick.PickX == 104.0 && pick.PickY == 103.0);
            pick.Step(Frame(0.4, 104.0, 103.0));
            True("после выбора замок паузы снят", !pick.HoldPause);

            pick.Begin(1.0);
            f = Frame(1.1, 100.0, 100.0);
            f.LeftDown = true;
            pick.Step(f);
            f = Frame(1.2, 160.0, 100.0);
            f.LeftUp = true;
            True("протяжка левой - не щелчок", pick.Step(f) == MapPickEnd.None && pick.Active);
            f = Frame(1.3, 100.0, 100.0);
            f.LeftDown = true;
            f.OverUi = true;
            pick.Step(f);
            f = Frame(1.4, 100.0, 100.0);
            f.LeftUp = true;
            True("нажали над окном, отпустили над картой - не щелчок", pick.Step(f) == MapPickEnd.None && pick.Active);
            f = Frame(1.5, 100.0, 100.0);
            f.LeftDown = true;
            f.LeftUp = true;
            f.OnBody = false;
            True("щелчок мимо тела - ждём дальше", pick.Step(f) == MapPickEnd.None && pick.Active);
            f = Frame(1.6, 100.0, 100.0);
            f.RightDown = true;
            pick.Step(f);
            f = Frame(1.7, 200.0, 150.0);
            f.RightUp = true;
            True("правой с протяжкой крутят карту - не отмена", pick.Step(f) == MapPickEnd.None && pick.Active);
            f = Frame(1.8, 100.0, 100.0);
            f.RightDown = true;
            pick.Step(f);
            f = Frame(1.9, 102.0, 101.0);
            f.RightUp = true;
            True("щелчок правой - отмена", pick.Step(f) == MapPickEnd.RightClick && !pick.Active);

            pick.Begin(2.0);
            f = Frame(2.1, 300.0, 200.0);
            f.LeftDown = true;
            f.LeftUp = true;
            True("нажатие и отпускание в одном кадре - тоже щелчок", pick.Step(f) == MapPickEnd.Picked);

            pick.Begin(3.0);
            f = Frame(3.1, 100.0, 100.0);
            f.EscapeDown = true;
            f.EscapeHeld = true;
            True("Esc - отмена, замок паузы держится", pick.Step(f) == MapPickEnd.Escape && !pick.Active && pick.HoldPause);
            f = Frame(3.2, 100.0, 100.0);
            f.EscapeHeld = true;
            pick.Step(f);
            True("клавиша ещё нажата - замок держится", pick.HoldPause);
            f = Frame(3.3, 100.0, 100.0);
            f.EscapeUp = true;
            pick.Step(f);
            True("кадр отпускания: пауза открылась бы - замок держится", pick.HoldPause);
            pick.Step(Frame(3.4, 100.0, 100.0));
            True("клавишу отпустили - замок снят", !pick.HoldPause);

            pick.Begin(10.0);
            f = Frame(12.9, 100.0, 100.0);
            f.MapOn = false;
            True("карта не открылась за 2,9 с: ещё ждём", pick.Step(f) == MapPickEnd.None);
            f.Now = 13.1;
            True("не открылась за 3 с - отмена", pick.Step(f) == MapPickEnd.MapRefused && !pick.Active);
            pick.Begin(20.0);
            pick.Step(Frame(20.1, 100.0, 100.0));
            f = Frame(20.2, 100.0, 100.0);
            f.MapOn = false;
            True("карту закрыли - отмена", pick.Step(f) == MapPickEnd.MapClosed);
            pick.Begin(30.0);
            pick.Cancel();
            pick.Step(Frame(30.1, 100.0, 100.0));
            True("кнопка «Отмена»: в следующем кадре замок снят", !pick.Active && !pick.HoldPause);
        }

        private static MapPickFrame Frame(double now, double x, double y)
        {
            return new MapPickFrame { MouseX = x, MouseY = y, MapOn = true, OnBody = true, Now = now };
        }

        private static void CheckLimits()
        {
            var wide = new RoverDriver(new[] { new RoverPoint(0.0, 1.0) }, 15.0, Shape(1.5, 1.0), false);
            var tall = new RoverDriver(new[] { new RoverPoint(0.0, 1.0) }, 15.0, Shape(0.5, 1.5), false);
            Near("широкий на Кербине: предел - сцепление 0,6 g, м/с²", wide.LateralLimit(9.81, 0.0), 0.6 * 9.81, 1e-9);
            Near("высокий: половина опрокидывающего, м/с²", tall.LateralLimit(9.81, 0.0), 9.81 * 0.5 / 3.0, 1e-9);
            True("боковой склон отнимает запас", wide.LateralLimit(9.81, 20.0) < 0.4 * wide.LateralLimit(9.81, 0.0));
            Near("на склоне за пределом - всё равно не ноль, м/с²", wide.LateralLimit(9.81, 80.0), 0.05 * 9.81, 1e-9);
            Near("торможение на Кербине, м/с²", RoverDriver.BrakeAccel(9.81), 2.943, 1e-9);
            Near("торможение на Минмусе - по нижней границе, м/с²", RoverDriver.BrakeAccel(0.491), 0.15, 1e-9);
        }

        private static RoverShape Shape(double halfTrack, double comHeight)
        {
            return new RoverShape { HalfTrack = halfTrack, ComHeight = comHeight, WheelBase = 3.0, TopSpeed = 30.0 };
        }

        private static void CheckDrives()
        {
            const double kerbin = 9.81;
            const double mun = 1.63;
            const double minmus = 0.491;
            Func<double, double, double> flat = (x, y) => 0.0;

            // Ровно: маршрут углом, цель - точка в конце.
            Ride ride = Drive("Кербин, ровно, два колена", kerbin, 600000.0, 15.0, flat, new[] { P(1500.0, 0.0), P(1500.0, 1500.0), P(0.0, 1500.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            Near(ride.Title + ": наибольшая скорость, м/с", ride.TopSpeed, 15.0, 1.0);
            True(string.Format("{0}: у цели {1:0.0} м - ближе {2}", ride.Title, ride.Miss, RoverDriver.ArriveRadius + 2.0), ride.Miss < RoverDriver.ArriveRadius + 2.0);
            True(string.Format("{0}: запас от опрокидывания {1:0.00} - меньше 0,7", ride.Title, ride.Roll), ride.Roll < 0.7);
            True(string.Format("{0}: за {1:0} с - не дольше 500", ride.Title, ride.Time), ride.Time < 500.0);

            // Цель за спиной: развернуться, а не кружить.
            ride = Drive("Кербин, цель за спиной", kerbin, 600000.0, 15.0, flat, new[] { P(-500.0, 0.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived && ride.Miss < RoverDriver.PassRadius);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);

            // Цель сбоку и близко: внутри круга поворота.
            ride = Drive("Кербин, цель рядом сбоку", kerbin, 600000.0, 15.0, flat, new[] { P(0.0, 12.0) }, 0.0, true);
            True(ride.Title + ": не кружит, " + ride.Line, ride.State == RoverState.Arrived && ride.Miss <= RoverDriver.PassRadius && ride.Time < 120.0);

            // Малая тяжесть: та же скорость по настройке, а пределы другие.
            Func<double, double, double> rolling = (x, y) => 25.0 * Math.Sin(x / 120.0) * Math.Cos(y / 170.0);
            ride = Drive("Муна, холмы", mun, 200000.0, 15.0, rolling, new[] { P(3000.0, 1000.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.9);
            True(string.Format("{0}: в воздухе {1:0.0} с из {2:0}, не больше 3 %", ride.Title, ride.Air, ride.Time), ride.Air < 0.03 * ride.Time);

            Func<double, double, double> bumps = (x, y) => 8.0 * Math.Sin(x / 40.0) * Math.Cos(y / 55.0);
            ride = Drive("Минмус, холмы", minmus, 60000.0, 15.0, bumps, new[] { P(1500.0, 300.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.9);
            True(string.Format("{0}: в воздухе {1:0.0} с из {2:0}, не больше 3 %", ride.Title, ride.Air, ride.Time), ride.Air < 0.03 * ride.Time);
            True(string.Format("{0}: быстрее {1:0.0} м/с не едет - заданы 15, а гребни не дают", ride.Title, ride.TopSpeed), ride.TopSpeed < 14.0);

            // Минмус ровно: повороты по малой тяжести.
            ride = Drive("Минмус, ровно, поворот", minmus, 60000.0, 10.0, flat, new[] { P(800.0, 0.0), P(800.0, 800.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived && ride.Miss < RoverDriver.ArriveRadius + 2.0);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);

            // Длинный спуск 18°: скорость меньше заданной, не разгоняется.
            Func<double, double, double> downhill = (x, y) => -Math.Tan(18.0 * Deg) * Math.Max(0.0, x);
            ride = Drive("Кербин, спуск 18°", kerbin, 600000.0, 25.0, downhill, new[] { P(1500.0, 0.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: не быстрее {1:0.0} м/с", ride.Title, ride.TopSpeed), ride.TopSpeed < 23.0);
            True(string.Format("{0}: тормозил {1:0} с", ride.Title, ride.Braking), ride.Braking > 3.0);

            // Гора на прямой: объехать, не лезть на склон.
            Func<double, double, double> hill = (x, y) => 400.0 * Math.Exp(-((x - 1000.0) * (x - 1000.0) + y * y) / (2.0 * 250.0 * 250.0));
            ride = Drive("Кербин, гора на пути, с обходом", kerbin, 600000.0, 15.0, hill, new[] { P(2000.0, 0.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: самый крутой {1:0} ° - не на саму гору", ride.Title, ride.Steepest), ride.Steepest < 40.0);
            True(string.Format("{0}: высота {1:0} м - обошёл, вершина 400", ride.Title, ride.Highest), ride.Highest < 300.0);
            Ride straight = Drive("Кербин, гора на пути, без обхода", kerbin, 600000.0, 15.0, hill, new[] { P(2000.0, 0.0) }, 0.0, false);
            True(straight.Title + ": упирается в склон, " + straight.Line,
                (straight.State == RoverState.Stuck || straight.State == RoverState.Lost) && straight.X < 800.0);

            // Вода поперёк дороги: остановиться перед ней.
            Func<double, double, double> sea = (x, y) => x > 800.0 ? double.NaN : 5.0;
            ride = Drive("Кербин, море поперёк пути", kerbin, 600000.0, 15.0, sea, new[] { P(2000.0, 0.0) }, 0.0, false);
            True(ride.Title + ": остановился, " + ride.Line, ride.State == RoverState.Blocked);
            True(string.Format("{0}: стоит на {1:0} м - до воды 800", ride.Title, ride.X), ride.X < 800.0 && ride.X > 700.0);

            // Завяз: мотор тянет, скорости нет.
            ride = Drive("Кербин, завяз", kerbin, 600000.0, 15.0, flat, new[] { P(1000.0, 0.0) }, 0.0, true, wall: 50.0);
            True(ride.Title + ": остановился, " + ride.Line, ride.State == RoverState.Stuck);
            True(string.Format("{0}: задний ход {1:0} с", ride.Title, ride.Backing), ride.Backing > 3.0);

            // Руль наоборот: сам замечает и меняет знак.
            ride = Drive("Кербин, руль наоборот", kerbin, 600000.0, 10.0, flat, new[] { P(800.0, 300.0) }, 0.0, true, reversed: true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: знак менялся {1} раз", ride.Title, ride.Flips), ride.Flips == 1);

            // И наоборот: обычный руль знак не меняет.
            ride = Drive("Кербин, обычный руль", kerbin, 600000.0, 10.0, rolling, new[] { P(800.0, 300.0) }, 0.0, true);
            True(string.Format("{0}: знак менялся {1} раз", ride.Title, ride.Flips), ride.Flips == 0);

            // Быстро и по прямой: руль не должен раскачиваться.
            ride = Drive("Кербин, 28 м/с", kerbin, 600000.0, 28.0, flat, new[] { P(5000.0, 400.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);
            True(string.Format("{0}: легла на курс и не рыскает: поворот {1:0.00}°/с", ride.Title, ride.LateYaw), ride.LateYaw < 1.0);

            // Острый угол маршрута на скорости: сбросить заранее.
            ride = Drive("Кербин, острый угол", kerbin, 600000.0, 20.0, flat, new[] { P(1000.0, 0.0), P(400.0, 300.0) }, 0.0, true);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);

            // Высокий узкий ровер на Кербине: поворот медленнее, опрокидывания нет.
            ride = Drive("Кербин, высокий ровер", kerbin, 600000.0, 20.0, flat, new[] { P(600.0, 0.0), P(600.0, 600.0) }, 0.0, true, halfTrack: 0.7, comHeight: 1.6);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);

            CheckPowerAndOverturn();
            CheckAir();
        }

        /// <summary>
        /// Препятствия (2026-11-11, просьба автора: объезжать объекты, которые можно сканировать, если они и правда
        /// мешают). Луч и круг по отдельности, потом поездки: валун на пути, низкий камень, камень у самой точки,
        /// точка внутри валуна (подъехать сканировать), россыпь камней, Муна. Зазор - от борта (середина плюс
        /// половина колеи) до края камня; меньше нуля - задел.
        /// </summary>
        private static void CheckObstacles()
        {
            // Круг радиуса 5 в 50 м к северу: по лучу на север вход в 45 м.
            Near("луч прямо в круг: вход, м", RoverMath.RayHit(0.0, 50.0, 5.0, 0.0, 100.0), 45.0, 1e-9);
            True("луч на восток - мимо", double.IsInfinity(RoverMath.RayHit(0.0, 50.0, 5.0, 90.0, 100.0)));
            // 10° в сторону: мимо середины на 50·sin 10° = 8,68 м - больше 5.
            True("луч в 10° от круга - мимо, проходит в 8,7 м", double.IsInfinity(RoverMath.RayHit(0.0, 50.0, 5.0, 10.0, 100.0)));
            // 5°: мимо на 4,36 м, вход в 49,81 − √(25 − 19,0) = 47,36 м.
            Near("луч в 5° - задевает край, вход, м", RoverMath.RayHit(0.0, 50.0, 5.0, 5.0, 100.0),
                50.0 * Math.Cos(5.0 * Deg) - Math.Sqrt(25.0 - Math.Pow(50.0 * Math.Sin(5.0 * Deg), 2.0)), 1e-9);
            True("луч короче, чем до круга, - не мешает", double.IsInfinity(RoverMath.RayHit(0.0, 50.0, 5.0, 0.0, 40.0)));
            True("круг за спиной - не мешает", double.IsInfinity(RoverMath.RayHit(0.0, 50.0, 5.0, 180.0, 100.0)));
            Near("уже в круге и луч к середине - ноль", RoverMath.RayHit(0.0, 3.0, 5.0, 0.0, 100.0), 0.0, 1e-9);
            True("уже в круге, луч наружу - выехать можно", double.IsInfinity(RoverMath.RayHit(0.0, 3.0, 5.0, 180.0, 100.0)));

            var driver = new RoverDriver(new[] { new RoverPoint(0.0, 1.0) }, 15.0,
                new RoverShape { HalfTrack = 1.5, ComHeight = 1.0, WheelBase = 3.0, WheelRadius = 0.5 }, true);
            Near("колесо 0,5 м переедет ступень 0,3 радиуса, м", driver.Clearance, 0.15, 1e-9);
            driver = new RoverDriver(new[] { new RoverPoint(0.0, 1.0) }, 15.0, Shape(1.5, 1.0), true);
            Near("радиус колеса неизвестен - 5 см", driver.Clearance, 0.05, 1e-9);

            const double kerbin = 9.81;
            const double mun = 1.63;
            Func<double, double, double> flat = (x, y) => 0.0;
            Ride ride = Drive("Кербин, валун на пути", kerbin, 600000.0, 15.0, flat, new[] { P(600.0, 0.0) }, 0.0, true,
                rocks: new[] { Rock(300.0, 0.0, 4.0, 3.0) });
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: от борта до камня {1:0.0} м - не задел", ride.Title, ride.Gap), ride.Gap > 0.0);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);
            Ride blind = Drive("Кербин, валун на пути, прежний ровер без препятствий", kerbin, 600000.0, 15.0, flat,
                new[] { P(600.0, 0.0) }, 0.0, true, rocks: new[] { Rock(300.0, 0.0, 4.0, 3.0) }, see: false);
            True(string.Format("{0}: проехал сквозь камень, зазор {1:0.0} м", blind.Title, blind.Gap), blind.Gap < 0.0);

            ride = Drive("Кербин, валун, обход склонов снят", kerbin, 600000.0, 15.0, flat, new[] { P(600.0, 0.0) }, 0.0, false,
                rocks: new[] { Rock(300.0, 0.0, 4.0, 3.0) });
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: зазор {1:0.0} м - камни объезжает всегда", ride.Title, ride.Gap), ride.Gap > 0.0);

            ride = Drive("Кербин, низкий камень 10 см", kerbin, 600000.0, 15.0, flat, new[] { P(600.0, 0.0) }, 0.0, true,
                rocks: new[] { Rock(300.0, 0.0, 4.0, 0.1) });
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: прошёл в {1:0.0} м от середины - переехал, не объезжал", ride.Title, ride.Low), ride.Low < 2.0);

            ride = Drive("Кербин, камень у самой точки", kerbin, 600000.0, 15.0, flat, new[] { P(600.0, 0.0) }, 0.0, true,
                rocks: new[] { Rock(575.0, 0.0, 3.0, 2.0) });
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived && ride.Miss < RoverDriver.ArriveRadius + 2.0);
            True(string.Format("{0}: зазор {1:0.0} м - ближе 40 м к точке теперь тоже объезжает", ride.Title, ride.Gap), ride.Gap > 0.0);

            // Точка внутри валуна: подъехать сканировать. Круг, куда нельзя, - 4 + 1,5 + 1,5 = 7 м; встать у его края.
            ride = Drive("Кербин, точка внутри валуна", kerbin, 600000.0, 15.0, flat, new[] { P(300.0, 0.0) }, 0.0, true,
                rocks: new[] { Rock(300.0, 0.0, 4.0, 3.0) });
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: встал в {1:0.0} м от середины - у края, от 5,5 до 13", ride.Title, ride.Miss),
                ride.Miss > 5.5 && ride.Miss < 13.0);
            True(string.Format("{0}: зазор {1:0.0} м - не въехал", ride.Title, ride.Gap), ride.Gap > 0.0);

            Spot[] field =
            {
                Rock(200.0, 10.0, 3.0, 2.0), Rock(300.0, -15.0, 4.0, 3.0), Rock(420.0, 5.0, 5.0, 4.0), Rock(520.0, -5.0, 3.0, 2.0),
                Rock(700.0, 0.0, 6.0, 5.0), Rock(760.0, 20.0, 3.0, 2.0),
            };
            ride = Drive("Кербин, россыпь валунов", kerbin, 600000.0, 15.0, flat, new[] { P(1000.0, 0.0) }, 0.0, true, rocks: field);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: зазор {1:0.0} м", ride.Title, ride.Gap), ride.Gap > 0.0);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.7);

            ride = Drive("Муна, россыпь валунов", mun, 200000.0, 15.0, flat, new[] { P(1000.0, 0.0) }, 0.0, true, rocks: field);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived);
            True(string.Format("{0}: зазор {1:0.0} м", ride.Title, ride.Gap), ride.Gap > 0.0);
            True(string.Format("{0}: запас {1:0.00}", ride.Title, ride.Roll), ride.Roll < 0.9);
        }

        /// <summary>Камень на модели: середина, м на восток и север, радиус и высота над рельефом, м.</summary>
        /// <summary>
        /// Остановка посреди маршрута и снова «Ехать» (2026-11-13, сообщение автора со снимком): прежде список точек не
        /// менялся, и ровер разворачивался к первой точке, уже проеханной.
        /// </summary>
        private static void CheckRestart()
        {
            // Список страницы - 4 точки и пятая из полей: водитель доходит самое большее до индекса 4.
            var list = new List<RoverPoint> { P(1.0, 0.0), P(2.0, 0.0), P(3.0, 0.0), P(4.0, 0.0) };
            int dropped = 0;
            int removed = RoverRoute.DropPassed(list, 0, ref dropped);
            True("Список: едет к первой - ничего не ушло", removed == 0 && list.Count == 4 && dropped == 0);
            removed = RoverRoute.DropPassed(list, 1, ref dropped);
            True("Список: первая пройдена - ушла она одна", removed == 1 && list.Count == 3 && Same(list[0], P(2.0, 0.0)) && dropped == 1);
            removed = RoverRoute.DropPassed(list, 1, ref dropped);
            True("Список: тот же индекс в следующем кадре - ничего", removed == 0 && list.Count == 3);
            removed = RoverRoute.DropPassed(list, 3, ref dropped);
            True("Список: прошёл две за кадр - ушли две", removed == 2 && list.Count == 1 && Same(list[0], P(4.0, 0.0)));
            removed = RoverRoute.DropPassed(list, 4, ref dropped);
            True("Список: едет к точке из полей - список пуст", removed == 1 && list.Count == 0 && dropped == 4);
            removed = RoverRoute.DropPassed(list, 4, ref dropped);
            True("Список: после поездки - ничего", removed == 0 && list.Count == 0);

            // Без точки из полей последняя точка списка - цель, водитель её не проходит: индекс до 2 из 3.
            list = new List<RoverPoint> { P(1.0, 0.0), P(2.0, 0.0), P(3.0, 0.0) };
            dropped = 0;
            RoverRoute.DropPassed(list, 2, ref dropped);
            True("Список без полей: у цели остаётся она", list.Count == 1 && Same(list[0], P(3.0, 0.0)));

            // Новая поездка: страница обнуляет счёт, а прежний не трогает новый список.
            list = new List<RoverPoint> { P(5.0, 0.0), P(6.0, 0.0) };
            dropped = 4;
            removed = RoverRoute.DropPassed(list, 0, ref dropped);
            True("Список: прежний счёт больше нового индекса - ничего", removed == 0 && list.Count == 2);

            // Поездка: маршрут углом, остановка на полпути ко второй точке - в 700 м от первой.
            const double kerbin = 9.81;
            Func<double, double, double> flat = (x, y) => 0.0;
            Spot[] route = { P(1500.0, 0.0), P(1500.0, 1500.0), P(0.0, 1500.0) };
            Ride ride = Drive("Кербин, стоп на пути ко второй точке и снова «Ехать»", kerbin, 600000.0, 15.0, flat, route, 0.0, true,
                restartAfter: 700.0);
            True(ride.Title + ": остановка была, ушла одна точка", ride.Restarted && ride.Dropped == 1);
            True(string.Format("{0}: к первой точке потом не ближе {1:0} м - не вернулся", ride.Title, ride.Back), ride.Back > 650.0);
            True(ride.Title + ": приехал, " + ride.Line, ride.State == RoverState.Arrived && ride.Miss < RoverDriver.ArriveRadius + 2.0);

            Ride old = Drive("Кербин, то же со всем списком, как до 2026-11-13", kerbin, 600000.0, 15.0, flat, route, 0.0, true,
                restartAfter: 700.0, keepPassed: true);
            True(string.Format("{0}: вернулся к первой точке, ближе {1:0} м", old.Title, old.Back), old.Restarted && old.Back < 100.0);
            True(string.Format("{0}: дольше на {1:0} с", old.Title, old.Time - ride.Time), old.Time > ride.Time + 60.0);
        }

        /// <summary>
        /// Маршрут принадлежит телу (2026-12-03, снимок автора): точка, поставленная ровером на Дюне, после смены аппарата на
        /// корабль у другого тела рисовалась крестиком «1» на его карте, а «Ехать» повёз бы к чужим координатам.
        /// </summary>
        private static void CheckRouteShelf()
        {
            var shelf = new RouteShelf();
            var list = new List<RoverPoint>();
            string latitude = string.Empty, longitude = string.Empty;

            True("Полка: первое тело ничего не меняет", !shelf.Switch("Duna", list, ref latitude, ref longitude));
            list.Add(new RoverPoint(15.763, -77.159));
            latitude = "10";
            longitude = "20";
            True("Полка: то же тело - список и поля на месте",
                !shelf.Switch("Duna", list, ref latitude, ref longitude) && list.Count == 1 && latitude == "10" && longitude == "20");

            True("Полка: другое тело - да", shelf.Switch("Kerbin", list, ref latitude, ref longitude));
            True("Полка: у Кербина список и поля пусты, точек Дюны нет", list.Count == 0 && latitude == string.Empty && longitude == string.Empty);

            list.Add(new RoverPoint(-1.0, 2.0));
            latitude = "3";
            True("Полка: обратно на Дюну - её точка и поля вернулись",
                shelf.Switch("Duna", list, ref latitude, ref longitude) && list.Count == 1 && Same(list[0], new RoverPoint(15.763, -77.159))
                && latitude == "10" && longitude == "20");
            True("Полка: и на Кербин - его точка и поле вернулись",
                shelf.Switch("Kerbin", list, ref latitude, ref longitude) && list.Count == 1 && Same(list[0], new RoverPoint(-1.0, 2.0))
                && latitude == "3" && longitude == string.Empty);
            True("Полка: тела нет - ничего не меняется", !shelf.Switch(null, list, ref latitude, ref longitude) && list.Count == 1);
        }

        private static bool Same(RoverPoint a, RoverPoint b)
        {
            return a.Latitude == b.Latitude && a.Longitude == b.Longitude;
        }

        private static Spot Rock(double x, double y, double radius, double height)
        {
            return new Spot { X = x, Y = y, R = radius, H = height };
        }

        private static void CheckPowerAndOverturn()
        {
            var driver = new RoverDriver(new RoverPoint[] { P(1000.0, 0.0) }, 10.0, Shape(1.5, 1.0), true);
            RoverSensors s = Sensors(0.0, 0.0, 90.0, 0.0, 9.81);
            s.Power = 0.01;
            RoverCommand command = driver.Step(s, 0.02);
            True("заряда нет: стоит на тормозах", driver.State == RoverState.NoPower && command.Brake && command.Throttle == 0.0);
            s.Power = 0.1;
            command = driver.Step(s, 0.02);
            True("заряд мал: ещё ждёт, чтобы не дёргаться", driver.State == RoverState.NoPower && command.Brake);
            s.Power = 0.5;
            command = driver.Step(s, 0.02);
            True("зарядился: едет", driver.State == RoverState.Driving && !command.Brake);

            driver = new RoverDriver(new RoverPoint[] { P(1000.0, 0.0) }, 10.0, Shape(1.5, 1.0), true);
            s = Sensors(0.0, 0.0, 90.0, 0.0, 9.81);
            s.Upright = -0.5;
            for (int i = 0; i < 200; i++)
            {
                driver.Step(s, 0.02);
            }
            True("на крыше 4 с: перевернулся, стоп", driver.State == RoverState.Overturned && driver.Finished);
            True("после конца - только тормоза", driver.Step(s, 0.02).Brake);
        }

        private static void CheckAir()
        {
            var driver = new RoverDriver(new RoverPoint[] { P(1000.0, 0.0) }, 10.0, Shape(1.5, 1.0), true);
            RoverSensors s = Sensors(0.0, 0.0, 90.0, 8.0, 9.81);
            s.Grounded = 0.0;
            RoverCommand command = new RoverCommand();
            for (int i = 0; i < 20; i++)
            {
                command = driver.Step(s, 0.02);
            }
            True("в воздухе: тяги нет, выравнивается", driver.State == RoverState.Airborne && command.Throttle == 0.0 && command.Level && !command.Brake);
            s.Grounded = 1.0;
            command = driver.Step(s, 0.02);
            True("сел на колёса: снова едет", driver.State == RoverState.Driving && !command.Level);

            driver = new RoverDriver(new RoverPoint[] { P(1000.0, 0.0) }, 10.0, Shape(1.0, 1.0), true);
            s = Sensors(0.0, 0.0, 90.0, 8.0, 9.81);
            s.Roll = 35.0;
            command = driver.Step(s, 0.02);
            True(string.Format("крен 35° у ровера с устойчивостью 1: выравнивается, скорость {0:0.0} - вдвое меньше", driver.TargetSpeed), command.Level && driver.TargetSpeed <= 4.0 && driver.Limit == RoverLimit.Tilt);
        }

        private static RoverSensors Sensors(double x, double y, double heading, double speed, double gravity)
        {
            return new RoverSensors
            {
                Latitude = y / 600000.0 / Deg,
                Longitude = x / 600000.0 / Deg,
                Heading = heading,
                Speed = speed,
                Upright = 1.0,
                Grounded = 1.0,
                Gravity = gravity,
                Radius = 600000.0,
                Power = 1.0,
            };
        }

        /// <summary>Точка по метрам на восток и север на теле 600 км; модель пересчитывает на свой радиус.</summary>
        private static Spot P(double x, double y)
        {
            return new Spot { X = x, Y = y };
        }

        private struct Spot
        {
            public double X;
            public double Y;

            /// <summary>Только у камня: радиус и высота над рельефом, м.</summary>
            public double R;
            public double H;

            public static implicit operator RoverPoint(Spot spot)
            {
                return new RoverPoint(spot.Y / 600000.0 / Deg, spot.X / 600000.0 / Deg);
            }
        }

        private sealed class Ride
        {
            public string Title;
            public RoverState State;
            public double Miss;
            public double Time;
            public double TopSpeed;
            public double Roll;
            public double Air;
            public double Braking;
            public double Backing;
            public double Steepest;
            public double Highest;
            public double X;
            public double LateYaw;
            public int Flips;

            /// <summary>От борта до края ближнего высокого камня, м, наименьшее за поездку; меньше нуля - задел.</summary>
            public double Gap = double.PositiveInfinity;

            /// <summary>Ближе всего к середине низкого камня, м: переехал ли.</summary>
            public double Low = double.PositiveInfinity;

            /// <summary>Остановка и снова «Ехать»: была ли, сколько точек ушло из списка.</summary>
            public bool Restarted;
            public int Dropped;

            /// <summary>Остановка и снова «Ехать»: как близко потом подъехал к первой точке, м.</summary>
            public double Back = double.PositiveInfinity;

            public string Line
            {
                get { return string.Format("{0}, у цели {1:0.0} м, за {2:0} с, наибольшая {3:0.0} м/с", State, Miss, Time, TopSpeed); }
            }
        }

        /// <summary>
        /// Поездка на модели. Ось - как у карты: x на восток, y на север, нос на восток в начале. Высота -
        /// функция от x и y, <c>NaN</c> - вода. <paramref name="wall"/> - на этом x ровер упирается и
        /// стоит; <paramref name="reversed"/> - руль действует наоборот. <paramref name="restartAfter"/> - первая точка
        /// пройдена и ровер от неё дальше стольких метров: стоп и снова «Ехать», как у страницы - со списком без
        /// пройденных точек, а при <paramref name="keepPassed"/> - со всем списком, как до 2026-11-13.
        /// </summary>
        private static Ride Drive(string title, double gravity, double radius, double speed, Func<double, double, double> terrain,
            Spot[] route, double startHeading, bool avoid, double wall = double.PositiveInfinity, bool reversed = false,
            double halfTrack = 1.5, double comHeight = 1.0, Spot[] rocks = null, bool see = true,
            double restartAfter = double.NaN, bool keepPassed = false)
        {
            var points = new List<RoverPoint>();
            foreach (Spot spot in route)
            {
                // Те же метры на теле другого радиуса.
                points.Add(new RoverPoint(spot.Y / radius / Deg, spot.X / radius / Deg));
            }
            Spot end = route[route.Length - 1];
            var shape = new RoverShape { HalfTrack = halfTrack, ComHeight = comHeight, WheelBase = 3.0, TopSpeed = 30.0, WheelRadius = 0.5 };
            var driver = new RoverDriver(points, speed, shape, avoid);
            rocks = rocks ?? new Spot[0];
            var obstacles = new List<RoverObstacle>();
            if (see)
            {
                // Мост отдаёт радиус той части, что выше ступени колеса; у модели камень - столб, весь одной высоты.
                foreach (Spot rock in rocks)
                {
                    obstacles.Add(new RoverObstacle
                    {
                        Latitude = rock.Y / radius / Deg, Longitude = rock.X / radius / Deg,
                        Radius = rock.H > driver.Clearance ? rock.R : 0.0, Height = rock.H,
                    });
                }
                driver.SetObstacles(obstacles);
            }

            var ride = new Ride { Title = title };
            const double dt = 0.04;
            const double maxAccel = 4.0;
            const double topSpeed = 30.0;
            const double maxBrake = 8.0;
            const double friction = 1.0;

            double x = 0.0, y = 0.0;
            double heading = startHeading + 90.0;
            double v = 0.0, yaw = 0.0;
            double steer = 0.0, throttle = 0.0;
            double z = terrain(x, y);
            double vz = 0.0;
            bool air = false;
            double scanAt = double.NegativeInfinity;
            double time = 0.0;
            double highest = z;
            double previousSlope = 0.0;
            double seenYaw = 0.0;

            Func<double, double, double> height = (lat, lon) => terrain(lon * Deg * radius, lat * Deg * radius);

            while (time < 1500.0 && !driver.Finished)
            {
                double fromFirst = Math.Sqrt((x - route[0].X) * (x - route[0].X) + (y - route[0].Y) * (y - route[0].Y));
                if (!ride.Restarted && driver.Index >= 1 && fromFirst >= restartAfter)
                {
                    // «Остановить»: ровер встал; «Ехать»: новый водитель по списку страницы.
                    ride.Restarted = true;
                    var list = new List<RoverPoint>(points);
                    int dropped = 0;
                    ride.Dropped = keepPassed ? 0 : RoverRoute.DropPassed(list, driver.Index, ref dropped);
                    driver = new RoverDriver(list, speed, shape, avoid);
                    driver.SetObstacles(obstacles);
                    v = 0.0;
                    yaw = 0.0;
                    seenYaw = 0.0;
                    steer = 0.0;
                    throttle = 0.0;
                    scanAt = double.NegativeInfinity;
                }
                if (ride.Restarted)
                {
                    ride.Back = Math.Min(ride.Back, fromFirst);
                }

                double east = Math.Sin(heading * Deg);
                double north = Math.Cos(heading * Deg);
                const double probe = 2.0;
                double ahead = terrain(x + probe * east, y + probe * north);
                double behind = terrain(x - probe * east, y - probe * north);
                double left = terrain(x - probe * north, y + probe * east);
                double right = terrain(x + probe * north, y - probe * east);
                double slope = double.IsNaN(ahead) || double.IsNaN(behind) ? 0.0 : (ahead - behind) / (2.0 * probe);
                double side = double.IsNaN(left) || double.IsNaN(right) ? 0.0 : (right - left) / (2.0 * probe);
                double pitch = Math.Atan(slope);
                double roll = -Math.Atan(side);

                var s = new RoverSensors
                {
                    Latitude = y / radius / Deg,
                    Longitude = x / radius / Deg,
                    Heading = ((heading % 360.0) + 360.0) % 360.0,
                    YawRate = seenYaw,
                    Speed = v,
                    Pitch = air ? 0.0 : pitch / Deg,
                    Roll = air ? 0.0 : roll / Deg,
                    Upright = 1.0,
                    Grounded = air ? 0.0 : 1.0,
                    Gravity = gravity,
                    Radius = radius,
                    Power = 1.0,
                };
                if (time - scanAt >= 0.5)
                {
                    scanAt = time;
                    driver.Scan(s, height);
                }
                RoverCommand c = driver.Step(s, dt);
                ride.Flips = driver.Flips;
                // Замер скорости поворота - как у моста: разность курсов, сглаженная за 0,15 с.
                seenYaw += (yaw - seenYaw) * Math.Min(1.0, dt / 0.15);
                if (driver.State == RoverState.Backing)
                {
                    ride.Backing += dt;
                }

                // Руль и тяга - с запаздыванием; руль: плюс влево; кривая по скорости - у игры похожая.
                double command = reversed ? c.Steer : -c.Steer;
                steer += (command - steer) * Math.Min(1.0, dt / 0.3);
                throttle += (c.Throttle - throttle) * Math.Min(1.0, dt / 0.2);

                if (air)
                {
                    ride.Air += dt;
                    z += vz * dt;
                    vz -= gravity * dt;
                    x += v * east * dt;
                    y += v * north * dt;
                    double below = terrain(x, y);
                    if (!double.IsNaN(below) && z <= below)
                    {
                        z = below;
                        air = false;
                    }
                }
                else
                {
                    // Сцепление: всё вместе не больше μ·g·cosθ.
                    double normal = gravity * Math.Cos(pitch) * Math.Cos(roll);
                    double grip = friction * normal;
                    double drive = throttle * maxAccel * Math.Max(0.0, 1.0 - Math.Abs(v) / topSpeed);
                    double brake = c.Brake ? maxBrake : 0.0;
                    double wantAccel = drive - Math.Sign(v) * Math.Min(brake, Math.Abs(v) / dt);
                    wantAccel = Math.Max(-grip, Math.Min(grip, wantAccel));
                    double rolling = 0.02 * gravity * Math.Sign(v);
                    double a = wantAccel - gravity * Math.Sin(pitch) - rolling;
                    v += a * dt;
                    if (x >= wall)
                    {
                        v = Math.Min(v, 0.0);
                    }
                    if (Math.Abs(v) < 0.02 && drive == 0.0)
                    {
                        v = 0.0;
                    }

                    double steerAngle = (25.0 - 20.0 * Math.Min(1.0, Math.Abs(v) / 30.0)) * Deg * steer;
                    double wantYaw = v * Math.Tan(steerAngle) / 3.0 / Deg;
                    // Сцепление и в повороте: боковое ускорение не больше.
                    double lateralGrip = Math.Sqrt(Math.Max(0.0, grip * grip - wantAccel * wantAccel));
                    double maxYaw = Math.Abs(v) > 0.1 ? lateralGrip / Math.Abs(v) / Deg : 90.0;
                    wantYaw = Math.Max(-maxYaw, Math.Min(maxYaw, wantYaw));
                    yaw += (wantYaw - yaw) * Math.Min(1.0, dt / 0.15);

                    x += v * Math.Cos(pitch) * east * dt;
                    y += v * Math.Cos(pitch) * north * dt;
                    heading += yaw * dt;

                    double ground = terrain(x, y);
                    if (!double.IsNaN(ground))
                    {
                        // Гребень: поверхность уходит вниз быстрее, чем падает аппарат.
                        double bend = (slope - previousSlope) / Math.Max(0.05, Math.Abs(v) * dt);
                        if (Math.Abs(v) > 1.0 && bend < 0.0 && v * v * -bend > normal)
                        {
                            air = true;
                            vz = v * Math.Sin(pitch);
                        }
                        z = ground;
                    }

                    double lateral = v * yaw * Deg;
                    double tip = (Math.Abs(lateral) * Math.Cos(roll) + gravity * Math.Abs(Math.Sin(roll))) / (normal * shape.Stability);
                    ride.Roll = Math.Max(ride.Roll, tip);
                    ride.Steepest = Math.Max(ride.Steepest, Math.Abs(pitch) / Deg);
                }
                previousSlope = slope;

                if (c.Brake)
                {
                    ride.Braking += dt;
                }
                foreach (Spot rock in rocks)
                {
                    double d = Math.Sqrt((x - rock.X) * (x - rock.X) + (y - rock.Y) * (y - rock.Y));
                    if (rock.H > driver.Clearance)
                    {
                        ride.Gap = Math.Min(ride.Gap, d - rock.R - halfTrack);
                    }
                    else
                    {
                        ride.Low = Math.Min(ride.Low, d);
                    }
                }
                ride.TopSpeed = Math.Max(ride.TopSpeed, Math.Abs(v));
                highest = Math.Max(highest, z);
                if (time > 60.0)
                {
                    ride.LateYaw = Math.Max(ride.LateYaw, Math.Abs(yaw));
                }
                time += dt;
            }
            ride.State = driver.State;
            ride.Time = time;
            ride.Highest = highest;
            ride.X = x;
            ride.Miss = Math.Sqrt((x - end.X) * (x - end.X) + (y - end.Y) * (y - end.Y));
            return ride;
        }

        private static void Near(string title, double actual, double expected, double tolerance)
        {
            True(string.Format("{0}: {1:0.######} (ждали {2:0.######} ± {3:0.######})", title, actual, expected, tolerance),
                Math.Abs(actual - expected) <= tolerance);
        }

        private static void True(string title, bool condition)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine("  ✓ " + title);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + title + ": нет");
            }
        }
    }
}
