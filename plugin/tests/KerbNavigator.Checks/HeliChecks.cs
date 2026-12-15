using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>Вертолёт (2026-12-11): распознавание схемы и сценарий пробы на линейной модели тяги.</summary>
    internal static class HeliChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            _passed = 0;
            _failed = 0;
            Console.WriteLine("Вертолёт:");
            CheckLayout();
            CheckProbe(1.1, false);
            CheckProbe(-1.1, true);
            CheckFlights();
            CheckTail();
            CheckSlope();
            HeliChecksSteer.Run(True);
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed;
        }

        private static RotorGeometry Rotor(double ax, double ay, double az, double x, double y, double z, int blades = 4)
        {
            return new RotorGeometry { Axis = new Vec3(ax, ay, az), Offset = new Vec3(x, y, z), Blades = blades };
        }

        private static void CheckLayout()
        {
            RotorGeometry top = Rotor(0, 1, 0, 0, 1.5, 0);
            RotorGeometry under = Rotor(0, -1, 0, 0, 1.0, 0);
            RotorGeometry tail = Rotor(1, 0, 0, 0, 0.2, -3);
            True("соосный: два винта на одной оси, встречные", Scheme(top, under) == HeliScheme.Coaxial);
            True("несущий и хвостовой", Scheme(top, tail) == HeliScheme.TailRotor);
            True("хвостовой при любом носе: балка по X", Scheme(top, Rotor(0, 0, 1, -3, 0, 0)) == HeliScheme.TailRotor);
            True("толкающий винт по оси - не хвостовой", HeliLayout.Role(Rotor(0, 0, 1, 0, 0, -3)) == RotorRole.Pusher);
            True("тандем", Scheme(Rotor(0, 1, 0, 0, 1, 3), Rotor(0, 1, 0, 0, 1, -3)) == HeliScheme.Twin);
            True("квадрокоптер", Scheme(top, top, top, top) == HeliScheme.Multi);
            True("один несущий без хвоста", Scheme(top) == HeliScheme.SingleNoTail);
            True("ротор без лопастей не несёт", Scheme(Rotor(0, 1, 0, 0, 1, 0, 0)) == HeliScheme.NoLift);
            True("наклонный винт", HeliLayout.Role(Rotor(1, 1, 0, 0, 0, 0)) == RotorRole.Tilted);
        }

        private static HeliScheme Scheme(params RotorGeometry[] rotors)
        {
            return HeliLayout.Scheme(new List<RotorGeometry>(rotors));
        }

        /// <summary>Модель: подъёмная сила - <paramref name="perDegree"/> веса на градус угла, без задержки.</summary>
        private static void CheckProbe(double perDegree, bool side)
        {
            string name = perDegree > 0 ? "поднимает плюс: " : "поднимает минус, с боковым: ";
            var script = new HeliProbeScript(side);
            var seen = new HashSet<HeliProbeStage>();
            double lift = 0.0, most = 0.0, sideLow = 0.0, sideHigh = 0.0, stickAngle = 0.0, time = 0.0;
            int commands = 0;
            HeliProbeCommand command = new HeliProbeCommand();
            double least = 0.0;
            bool pushed = false;
            while (command.Stage != HeliProbeStage.Done && time < 600.0)
            {
                command = script.Next(time, lift);
                lift = command.LiftAngle * perDegree;
                most = Math.Max(most, lift);
                least = Math.Min(least, lift);
                sideLow = Math.Min(sideLow, command.SideAngle);
                sideHigh = Math.Max(sideHigh, command.SideAngle);
                seen.Add(command.Stage);
                bool pushing = command.Pitch != 0.0 || command.Roll != 0.0 || command.Yaw != 0.0;
                if (pushing && !pushed)
                {
                    commands++;
                    stickAngle = command.LiftAngle;
                }
                pushed = pushing;
                time += 0.02;
            }
            True(name + "сценарий закончен за три минуты", command.Stage == HeliProbeStage.Done && time < 180.0);
            True(name + "вес не взят ни разу", most < 1.0);
            // 2026-12-11: без предела вниз прижало в 4 веса, стойки подбросили, и проба решила, что взлетел.
            True(name + "прижимает не сильнее веса", least > -1.0);
            True(name + "ряд оборван у 0,8 веса", most >= HeliProbeScript.LiftLimit - 1e-9);
            True(name + "угол для рулей - четверть веса (HeliProbeScript.StickLift)", Math.Abs(stickAngle * perDegree - HeliProbeScript.StickLift) < 0.15);
            True(name + "12 команд рулей: три оси, две стороны, два захода", commands == 12);
            True(name + "боковые винты ходят, только когда они есть",
                seen.Contains(HeliProbeStage.Side) == side && (sideHigh == (side ? 15.0 : 0.0)) && (sideLow == (side ? -15.0 : 0.0)));
        }

        /// <summary>Хвостовой винт (2026-12-11): курс против реактивного момента, на месте и в перелёте боком.</summary>
        private static void CheckTail()
        {
            Console.WriteLine("  Хвостовой винт");
            Tail("по пробе", m => { });
            Tail("хвостовой наоборот", m => { m.TailSign = 1.0; m.TailOffset = -0.7; });
            Tail("лопасти хвостового с поворотом 2°", m => m.TailOffset = 2.5);
            Tail("реактивный момент в полтора раза больше", m => { m.Torque = -0.2; m.Drag0 = -1.8; });
            Tail("реактивный момент в другую сторону", m => { m.Torque = 0.13; m.Drag0 = 1.2; });
            Tail("хвостовой вдвое круче", m => m.TailSlope = 7.8e-5);
            Tail("хвостовой вдвое положе", m => m.TailSlope = 2.0e-5);
            Tail("инерция вчетверо меньше, разгонный момент во столько же раз меньше", m => { m.YawInertia = 2.0; m.SpinDrive = 3.2; });
            Tail("лопасть хвостового 1 м, как у соосного", m => m.TailRadius = 1.0);
            Tail("инерция втрое больше", m => m.YawInertia = 24.0);
            Tail("лопасти запаздывают на 0,5 с", m => m.LiftLag = 0.5);
            Sideways("боком на 20 м/с", 0.0, 1500.0, 20.0);
            Sideways("боком в другую сторону", 0.0, -1500.0, 20.0);
            Sideways("наискось на 30 м/с", 1800.0, 1800.0, 30.0);

            Turned("разворот носа на 115° по ходу", 2.0);
            Turned("разворот носа на -170° по ходу", -2.97);

            // 2026-12-11: в первом полёте вертолёт крутился, а ошибка курса перескакивала через 180°.
            var spun = new HeliFlightModel { HasTail = true };
            var arrest = new HeliFlight(2, 10.0, true);
            spun.Run(arrest, 40.0, double.MaxValue);
            spun.YawRate = 2.5;
            spun.Run(arrest, 25.0, double.MaxValue);
            True("раскрученный в воздухе останавливается", Math.Abs(spun.YawRate) < 0.05
                && Math.Abs(spun.Height - 10.0) < 0.5);

            Tail("как в первом полёте: стойки не держат, момент 4,5 кН·м", m => { m.Grip = 0.0; m.Torque = -0.2; });

            var dead = new HeliFlightModel { HasTail = true, TailSlope = 0.0 };
            var none = new HeliFlight(2, 10.0, true);
            True("хвостовой не отвечает - не взлетает", dead.Run(none, 120.0, double.MaxValue) == HeliStage.Failed
                && dead.MaxHeight < 0.01);

            // 2026-12-15: после посадки хвостовой не остановился, и автор нажимал тормоз сам. Причина не найдена (журнала нет);
            // версии: обороты хвостового не измерены и читались как ноль, а тормоз после «Готово» отпускали сразу.
            Console.WriteLine("  хвостовой после посадки");
            var own = new HeliFlightModel { HasTail = true, TailOwn = true };
            var ownFlight = new HeliFlight(2, 10.0, true);
            own.Run(ownFlight, 40.0, double.MaxValue);
            HeliStage ended = own.Run(ownFlight, 200.0, 0.0);
            True("хвостовой сам по себе: к «Готово» стоит", ended == HeliStage.Done && own.TailOwnRpm < 10.0
                && ownFlight.StoppedQuietly);

            var blind = new HeliFlightModel { HasTail = true, TailOwn = true, TailBlind = true };
            var blindFlight = new HeliFlight(2, 10.0, true);
            blind.Run(blindFlight, 40.0, double.MaxValue);
            ended = blind.Run(blindFlight, 200.0, 0.0);
            True("обороты хвостового не измерены: «встал» не засчитан, ждём до таймаута, к «Готово» он стоит",
                ended == HeliStage.Done && !blindFlight.StoppedQuietly && blind.TailOwnRpm < 10.0);

            // Конец SpinDown раньше остановки (таймаут, замер врёт): что делает Park с тормозом.
            var early = new HeliFlightModel { HasTail = true, TailOwn = true, TailOwnRpm = 160.0, TailBrakePercent = 100.0 };
            True("Park сразу отпускает тормоз на 1 %: через 20 с хвостовой ещё крутится (так было)",
                early.ParkTail(false, 20.0) > 100.0);
            var kept = new HeliFlightModel { HasTail = true, TailOwn = true, TailBlind = true, TailOwnRpm = 160.0, TailBrakePercent = 100.0 };
            True("Park держит тормоз, пока не встал, а не измеренное «встал» не считает: через 0 с он стоит",
                kept.ParkTail(true, 0.0) < 10.0);
            True("IsStopped: не измерено - не встал; измерено и мало - встал",
                !HeliFlight.IsStopped(0.0, false) && HeliFlight.IsStopped(9.9, true) && !HeliFlight.IsStopped(10.0, true));

            // 2026-12-15, журнал Bell: на остановке винтов нос ушёл на 114° и потом вернулся на 54°. Хвостовой гасили полным
            // тормозом за секунду (рывок 32°), а тормоз несущего давал реакцию больше, чем держат гироскопы.
            Console.WriteLine("  курс при остановке винтов");
            double degrees = 180.0 / Math.PI;
            var oldStop = new HeliFlightModel { HasTail = true, TailOwn = true, Legacy = true };
            var oldStopFlight = new HeliFlight(2, 10.0, true);
            oldStop.Run(oldStopFlight, 40.0, double.MaxValue);
            oldStop.Run(oldStopFlight, 200.0, 0.0);
            var gentle = new HeliFlightModel { HasTail = true, TailOwn = true };
            var gentleFlight = new HeliFlight(2, 10.0, true);
            gentle.Run(gentleFlight, 40.0, double.MaxValue);
            HeliStage gentleEnded = gentle.Run(gentleFlight, 200.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    нос за остановку винтов: прежний тормоз {0:0}°, нынешний {1:0}°",
                oldStop.SpinHeading * degrees, gentle.SpinHeading * degrees));
            True("прежний полный тормоз уводил нос больше чем на 45° (по журналу Bell 114°)", oldStop.SpinHeading * degrees > 45.0);
            True("нынешний держит нос в пределах 15°", gentle.SpinHeading * degrees < 15.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    остановка несущего {0:0.0} с (цель {1:0} с)", gentle.SpinTime, HeliFlight.StopTime));
            True("несущий встаёт за 12-30 с, а не за 43 (замечание автора 2026-12-15)", gentle.SpinTime > 12.0 && gentle.SpinTime < 30.0);
            True("и винты встают к «Готово»: несущий и хвостовой", gentleEnded == HeliStage.Done && gentleFlight.StoppedQuietly
                && gentle.TailOwnRpm < 10.0);
        }

        /// <summary>В перелёте нос поворачивается за целью (2026-12-11): хвостовой ведёт курс, а не держит взлётный.</summary>
        private static void Turned(string name, double goal)
        {
            var model = new HeliFlightModel { HasTail = true, FaceGoal = goal };
            var flight = new HeliFlight(2, 10.0, true);
            model.Run(flight, 60.0, double.MaxValue);
            double degrees = 180.0 / Math.PI;
            double heading = model.Heading * degrees, height = model.Height, miss = heading - goal * degrees, worst = model.MaxHeading * degrees;
            HeliStage stage = model.Run(flight, 90.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: на 60-й с курс {1:0.0}° при цели {2:0.0}°, высота {3:0.00} м",
                name, heading, goal * degrees, height));
            True(name + ": нос встал на цель, не дальше 3°", Math.Abs(miss) < 3.0);
            True(name + ": на 10 м, сел мягко", Math.Abs(height - 10.0) < 0.5 && stage == HeliStage.Done && model.TouchSpeed < 1.0 && worst < 360.0);
        }

        private static void Tail(string name, Action<HeliFlightModel> change)
        {
            var model = new HeliFlightModel { HasTail = true };
            change(model);
            var flight = new HeliFlight(2, 10.0, true);
            model.Run(flight, 60.0, double.MaxValue);
            double height = model.Height, heading = model.Heading, drift = Math.Sqrt(model.X * model.X + model.Z * model.Z);
            HeliStage stage = model.Run(flight, 90.0, 0.0);
            double degrees = 180.0 / Math.PI;
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: на 60-й с {1:0.00} м, курс {2:0.00}° (дальше всего {3:0.0}°), снос {4:0.00} м",
                name, height, heading * degrees, model.MaxHeading * degrees, drift));
            True(name + ": висит на 10 м и держит курс", Math.Abs(height - 10.0) < 0.5 && Math.Abs(heading * degrees) < 3.0
                && model.MaxHeading * degrees < 45.0 && drift < 2.0);
            True(name + ": сел мягко, винты стоят", stage == HeliStage.Done && model.TouchSpeed < 1.0 && model.RpmNow < 10.0);
        }

        private static void Sideways(string name, double x, double z, double cruise)
        {
            var model = To(x, z, cruise);
            model.HasTail = true;
            var flight = new HeliFlight(2, 10.0, true);
            model.Run(flight, 200.0, double.MaxValue);
            double away = model.Away, height = model.Height;
            HeliStage stage = model.Run(flight, 90.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: до {1:0.0} м/с, курс дальше всего {2:0.0}°, над точкой {3:0.0} м",
                name, model.MaxSpeed, model.MaxHeading * 180.0 / Math.PI, away));
            True(name + ": долетел, курс не дальше 45°", away < 2.0 && Math.Abs(height - 10.0) < 0.5
                && model.MaxHeading < Math.PI / 4.0 && stage == HeliStage.Done && model.TouchSpeed < 1.0);
        }


        /// <summary>Взлёт на 10 м, висение, посадка через 40 с - на модели по пробе и вокруг неё.</summary>
        private static void CheckFlights()
        {
            Flight("по пробе, 460 об/мин", new HeliFlightModel());
            Flight("380 об/мин", new HeliFlightModel { Rpm = 380.0 });
            Flight("тяжелее в 1,3 раза", new HeliFlightModel { Mass = 1.81 });
            Flight("тяга вдвое круче", new HeliFlightModel { Slope = 1.06e-4 });
            Flight("тяга вдвое положе", new HeliFlightModel { Slope = 2.65e-5 });
            Flight("тяга запаздывает на 0,5 с", new HeliFlightModel { LiftLag = 0.5 });
            Flight("винты наоборот", new HeliFlightModel { Sign = -1.0 });
            Flight("лопасти приставлены с поворотом 1°", new HeliFlightModel { Offset = 1.0 });
            Flight("короткая лопасть, 1 м", new HeliFlightModel { Radius = 1.0 });
            Flight("набор высоты не сказывается на тяге", new HeliFlightModel { Inflow = 0.0 });
            Flight("сказывается втрое сильнее", new HeliFlightModel { Inflow = 3.0 });
            Flight("сказывается втрое слабее, и тяга запаздывает на 0,5 с", new HeliFlightModel { Inflow = 0.3, LiftLag = 0.5 });
            Flight("тяга косит на 2°", new HeliFlightModel { Bias = 0.035 });


            // 2026-12-11: в первом полёте вертолёт крутился, а ошибка курса перескакивала через 180°.
            var spun = new HeliFlightModel { HasTail = true };
            var arrest = new HeliFlight(2, 10.0, true);
            spun.Run(arrest, 40.0, double.MaxValue);
            spun.YawRate = 2.5;
            spun.Run(arrest, 25.0, double.MaxValue);
            True("раскрученный в воздухе останавливается", Math.Abs(spun.YawRate) < 0.05
                && Math.Abs(spun.Height - 10.0) < 0.5);

            Tail("как в первом полёте: стойки не держат, момент 4,5 кН·м", m => { m.Grip = 0.0; m.Torque = -0.2; });

            var dead = new HeliFlightModel { Slope = 0.0 };
            dead.Run(new HeliFlight(2, 10.0), 40.0, double.MaxValue);
            True("винты не отвечают - отказ без взлёта", dead.Failed && dead.MaxHeight == 0.0);

            Flight("винты уже раскручены", new HeliFlightModel { Spinning = true });
            Flight("мотор дотягивает до 80% предела", new HeliFlightModel { Reach = 0.8 });

            var stuck = new HeliFlightModel { Accel = 0.0 };
            var noSpin = new HeliFlight(2, 10.0);
            True("винты не крутятся - отказ без взлёта",
                stuck.Run(noSpin, 60.0, double.MaxValue) == HeliStage.Failed && noSpin.NoSpin && stuck.MaxHeight == 0.0);

            var cancel = new HeliFlightModel();
            var early = new HeliFlight(2, 10.0);
            True("«Сесть» на раскрутке - без взлёта, винты остановлены",
                cancel.Run(early, 30.0, 3.0) == HeliStage.Done && cancel.MaxHeight == 0.0 && cancel.RpmNow < 10.0
                && !early.Airborne);

            Console.WriteLine("  Перелёт к точке");
            Trip("300 м на 10 м/с", To(300.0, 0.0, 10.0));
            Trip("наискось, 250 м", To(200.0, 150.0, 10.0));
            Trip("2 км на 30 м/с", To(2000.0, 0.0, 30.0));
            Trip("30 м, скорость не успевает набраться", To(30.0, 0.0, 10.0));
            Trip("сильное сопротивление", With(To(300.0, 0.0, 10.0), m => m.Drag = 0.18));
            Trip("квадратичное сопротивление, 20 м/с", With(To(600.0, 0.0, 20.0), m => m.Drag2 = 0.006));
            Trip("без сопротивления", With(To(300.0, 0.0, 10.0), m => m.Drag = 0.0));
            Trip("тяжелее в 1,3 раза, 380 об/мин", With(To(300.0, 0.0, 10.0), m => { m.Mass = 1.81; m.Rpm = 380.0; }));
            Trip("одиночный несущий: наклон медленный, 0,06 рад/с", With(To(600.0, 0.0, 15.0), m => { m.TiltLag = 1.0; m.TiltLimit = 0.06; }), 6.0);
            Trip("одиночный несущий, наискось", With(To(400.0, 300.0, 10.0), m => { m.TiltLag = 1.0; m.TiltLimit = 0.06; }), 6.0);
            Trip("поток отнимает тягу втрое сильнее", With(To(300.0, 0.0, 10.0), m => m.Inflow = 3.0));
            // Постоянную помеху у точки выбирает медленный накопитель сноса, поэтому заход за неё чуть дальше.
            Trip("тяга косит на 2°", With(To(300.0, 0.0, 10.0), m => m.Bias = 0.035), 4.0);
            Trip("гора 30 м на пути", With(To(400.0, 0.0, 10.0), m => m.Terrain = Hill(150.0, 250.0, 30.0)));
            Trip("здание 60 м у самого старта", With(To(300.0, 0.0, 10.0), m => m.Terrain = Wall(40.0, 60.0, 60.0)));
            Trip("точка на 40 м ниже", With(To(300.0, 0.0, 10.0), m => m.Terrain = x => x > 100.0 ? -40.0 : 0.0));
            Trip("точка на 50 м выше", With(To(300.0, 0.0, 10.0), m => m.Terrain = x => x > 150.0 ? 50.0 : 0.0));

            Console.WriteLine("  Цепочка точек");
            Chain("три точки по прямой", Route(10.0, 200, 0, 400, 0, 600, 0), 8.0);
            Chain("квадрат по 200 м", Route(10.0, 200, 0, 200, 200, 0, 200, 0, 0), 3.0);
            Chain("квадрат на 20 м/с", Route(20.0, 400, 0, 400, 400, 0, 400, 0, 0), 3.0);
            Chain("туда и обратно", Route(10.0, 300, 0, 0, 0), 2.5);
            Chain("точки в 12 м друг от друга", Route(10.0, 12, 0, 24, 0, 36, 5), 0.0);
            Chain("гора 30 м сразу за поворотом", With(Route(10.0, 200, 0, 200, 200),
                m => m.Ground2 = (x, z) => 30.0 * Math.Max(0.0, Math.Min(1.0, Math.Min((z - 20.0) / 40.0, (140.0 - z) / 40.0)))), 0.0);
            Chain("здание 40 м за поворотом, 20 м/с", With(Route(20.0, 300, 0, 300, 300),
                m => m.Ground2 = (x, z) => z > 50.0 && z < 80.0 ? 40.0 : 0.0), 0.0);

            Console.WriteLine("  Негде сесть");
            var wet = To(600.0, 0.0, 10.0);
            var over = new HeliFlight(2, 10.0);
            wet.Run(over, 120.0, double.MaxValue);
            wet.Unfit = true;
            over.Land();
            HeliStage held2 = wet.Run(over, 40.0, double.MaxValue);
            True("над водой и склоном «Сесть» висит на 10 м", held2 == HeliStage.Land && over.Refused
                && Math.Abs(wet.Height - wet.Ground - 10.0) < 0.5);
            wet.Unfit = false;
            wet.Run(over, 3.0, double.MaxValue);
            wet.Unfit = true;
            wet.Run(over, 30.0, double.MaxValue);
            True("место испортилось на спуске: снова набирает 10 м", over.Refused && Math.Abs(wet.Height - wet.Ground - 10.0) < 0.5);
            wet.Unfit = false;
            for (int i = 0; i < 400 && wet.Height - wet.Ground > 0.8; i++)
            {
                wet.Run(over, 0.1, double.MaxValue);
            }
            wet.Unfit = true;
            HeliStage near = wet.Run(over, 60.0, double.MaxValue);
            True("ниже метра уже садится", near == HeliStage.Done && !over.Refused);

            Console.WriteLine("  «Стоп»");
            Stop("10 м/с", To(600.0, 0.0, 10.0), 25.0);
            Stop("20 м/с", To(1500.0, 0.0, 20.0), 70.0);
            Stop("30 м/с", To(2500.0, 0.0, 30.0), 140.0);
            // Гора далеко впереди: вставшему она не помеха, набирать под неё высоту незачем.
            Stop("гора 40 м в полукилометре", With(To(1000.0, 0.0, 10.0),
                m => m.Terrain = x => 40.0 * Math.Max(0.0, Math.Min(1.0, Math.Min((x - 450.0) / 60.0, (700.0 - x) / 60.0)))), 25.0);
            var held = To(1500.0, 0.0, 20.0);
            var pause = new HeliFlight(2, 10.0);
            held.Run(pause, 40.0, double.MaxValue);
            pause.Land();
            held.Run(pause, 8.0, double.MaxValue);
            pause.Stop();
            held.Stopped = true;
            held.Run(pause, 40.0, double.MaxValue);
            double stoppedAt = held.Height;
            held.Run(pause, 10.0, double.MaxValue);
            True("«Стоп» из посадки: висит там, где нажали, вверх не идёт", pause.Stage == HeliStage.Fly && pause.Standing
                && stoppedAt < 8.0 && Math.Abs(held.Height - stoppedAt) < 0.5);
            double stood = held.X;
            pause.Land();
            HeliStage down = held.Run(pause, 60.0, double.MaxValue);
            True("«Сесть» после «Стоп» садит на месте", down == HeliStage.Done && held.TouchSpeed < 1.0
                && Math.Abs(held.X - stood) < 1.5);

            // 2026-12-11: «Сесть», спустился на несколько метров, «Стоп» - вертолёт сначала поднимался на заданную.
            var low = new HeliFlightModel();
            var lowFlight = new HeliFlight(2, 10.0);
            low.Run(lowFlight, 40.0, double.MaxValue);
            low.Run(lowFlight, 4.0, 0.0);
            double pressed = low.Height;
            low.MaxHeight = 0.0;
            lowFlight.Stop();
            low.Run(lowFlight, 20.0, double.MaxValue);
            double kept = low.Height;
            True("«Стоп» на спуске: не поднимается и висит чуть ниже нажатия", pressed > 3.0 && pressed < 8.0
                && low.MaxHeight <= pressed && kept > pressed - 2.0 && Math.Abs(low.Speed) < 0.1);
            lowFlight.Stop();
            low.Run(lowFlight, 10.0, double.MaxValue);
            True("второй «Стоп» высоту не меняет", Math.Abs(low.Height - kept) < 0.3);
            lowFlight.Resume();
            low.Run(lowFlight, 30.0, double.MaxValue);
            True("«Лететь» после этого - снова на заданную высоту", Math.Abs(low.Height - 10.0) < 0.5);

            Console.WriteLine("  «Сесть» на ходу");
            Brake("10 м/с", To(600.0, 0.0, 10.0), 25.0);
            Brake("20 м/с", To(1500.0, 0.0, 20.0), 70.0);
            Brake("30 м/с", To(2500.0, 0.0, 30.0), 140.0);
            Brake("20 м/с, радиус лопасти занижен на треть", With(To(1500.0, 0.0, 20.0), m => m.Seen = 0.67), 70.0);
            Brake("20 м/с, радиус завышен в полтора раза", With(To(1500.0, 0.0, 20.0), m => m.Seen = 1.5), 70.0);
            Brake("20 м/с, радиус неизвестен", With(To(1500.0, 0.0, 20.0), m => m.Seen = 0.0), 70.0);
            Brake("20 м/с, лопасть 1 м", With(To(1500.0, 0.0, 20.0), m => m.Radius = 1.0), 70.0);
            Brake("20 м/с, винты наоборот", With(To(1500.0, 0.0, 20.0), m => m.Sign = -1.0), 70.0);
            Brake("20 м/с, 380 об/мин, тяжелее в 1,3 раза", With(To(1500.0, 0.0, 20.0), m => { m.Mass = 1.81; m.Rpm = 380.0; }), 70.0);
            Brake("20 м/с, лопасти запаздывают на 0,5 с", With(To(1500.0, 0.0, 20.0), m => m.LiftLag = 0.5), 70.0);

            True("угол: прямо - без сброса, под 90° - вдвое, назад - ползком",
                HeliRoute.CornerSpeed(20.0, 0.0) == 20.0 && Math.Abs(HeliRoute.CornerSpeed(20.0, 90.0) - 10.0) < 1e-9
                && HeliRoute.CornerSpeed(20.0, 180.0) == 3.0 && HeliRoute.CornerSpeed(2.0, 180.0) == 2.0);
            True("точка пройдена: на ходу раньше, чем стоя",
                HeliRoute.Reached(9.0, 0.0) && !HeliRoute.Reached(11.0, 0.0) && HeliRoute.Reached(25.0, 20.0));
            const double radius = 600000.0;
            var way = new System.Collections.Generic.List<RoverPoint> { new RoverPoint(0.0, 0.01), new RoverPoint(0.01, 0.01) };
            double leg = RoverMath.Distance(0.0, 0.0, 0.0, 0.01, radius);
            double atLatitude, atLongitude, bearing;
            HeliRoute.At(0.0, 0.0, way, 0, -8.0, radius, out atLatitude, out atLongitude, out bearing);
            True("замер позади: назад по первому отрезку", atLongitude < 0.0 && Math.Abs(atLatitude) < 1e-9);
            HeliRoute.At(0.0, 0.0, way, 0, leg + 50.0, radius, out atLatitude, out atLongitude, out bearing);
            True("замер за поворотом: по второму отрезку на север", Math.Abs(atLongitude - 0.01) < 1e-9
                && Math.Abs(RoverMath.Distance(0.0, 0.01, atLatitude, atLongitude, radius) - 50.0) < 0.1);
            HeliRoute.At(0.0, 0.0, way, 0, 1e6, radius, out atLatitude, out atLongitude, out bearing);
            True("замер дальше конца: последняя точка", Math.Abs(atLatitude - 0.01) < 1e-9);
            True("остаток цепочки после первой точки", Math.Abs(HeliRoute.Rest(way, 0, radius) - leg) < 0.1
                && HeliRoute.Rest(way, 1, radius) == 0.0);

            var back = To(200.0, 0.0, 10.0);
            var round = new HeliFlight(2, 10.0);
            back.Run(round, 60.0, double.MaxValue);
            back.TargetX = 0.0;
            back.Run(round, 60.0, double.MaxValue);
            True("новая точка из висения: вернулся", back.Away < 1.0 && Math.Abs(back.Height - 10.0) < 0.5);

            var again = To(200.0, 0.0, 10.0);
            var resumed = new HeliFlight(2, 10.0);
            again.Run(resumed, 60.0, double.MaxValue);
            again.Run(resumed, 2.0, 0.0);
            again.TargetX = 350.0;
            resumed.Resume();
            again.Run(resumed, 60.0, double.MaxValue);
            True("новая точка во время посадки: летит дальше",
                resumed.Stage == HeliStage.Fly && again.Away < 1.0 && Math.Abs(again.Height - 10.0) < 0.5);

            // 2026-12-15: высоту меняют в полёте (просьба автора): висение вверх и вниз, и на ходу с ходом не сбиваясь.
            var level = new HeliFlightModel();
            var levelFlight = new HeliFlight(2, 10.0);
            level.Run(levelFlight, 40.0, double.MaxValue);
            levelFlight.SetHeight(40.0);
            level.Run(levelFlight, 40.0, double.MaxValue);
            True("новая высота на висении: 10 -> 40 м", levelFlight.TargetHeight == 40.0 && Math.Abs(level.Height - 40.0) < 0.5
                && Math.Abs(level.Speed) < 0.1);
            levelFlight.SetHeight(15.0);
            level.Run(levelFlight, 40.0, double.MaxValue);
            True("и вниз: 40 -> 15 м", Math.Abs(level.Height - 15.0) < 0.5 && Math.Abs(level.Speed) < 0.1);

            var cruise = To(3000.0, 0.0, 30.0);
            var cruiseFlight = new HeliFlight(2, 10.0);
            cruise.Run(cruiseFlight, 60.0, double.MaxValue);
            double beforeX = cruise.X;
            cruiseFlight.SetHeight(30.0);
            cruise.Run(cruiseFlight, 25.0, double.MaxValue);
            True("новая высота на ходу: набрал 30 м и летит дальше", Math.Abs(cruise.Height - 30.0) < 1.0
                && cruise.X > beforeX + 300.0);

            // 2026-12-15: предел скорости поднят с 30 до 50 м/с. Модель без сопротивления воздуха, так что это проверка
            // тормозного пути и подхода к точке, а не наклона в игре.
            var fast = To(5000.0, 0.0, 50.0);
            var fastFlight = new HeliFlight(2, 10.0);
            double top = 0.0;
            for (int i = 0; i < 12; i++)
            {
                fast.Run(fastFlight, 10.0, double.MaxValue);
                top = Math.Max(top, fast.VelocityX);
            }
            Console.WriteLine("    50 м/с: максимум " + top.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " м/с");
            True("50 м/с: разгоняется до 50", top > 48.0 && top < 52.0 && !fast.Crashed);
            fast.Run(fastFlight, 150.0, double.MaxValue);
            True("50 м/с: встаёт в точке и висит на 10 м", fast.Away < 1.0 && !fast.Crashed
                && Math.Abs(fast.Height - 10.0) < 0.5 && Math.Abs(fast.VelocityX) < 0.3);

            levelFlight.Land();
            levelFlight.SetHeight(25.0);
            True("«Сесть» не сбивает смену высоты в посадке: цель обновилась", levelFlight.TargetHeight == 25.0);
        }

        private static HeliFlightModel To(double x, double z, double cruise)
        {
            return new HeliFlightModel { TargetX = x, TargetZ = z, Cruise = cruise };
        }

        private static HeliFlightModel With(HeliFlightModel model, Action<HeliFlightModel> change)
        {
            change(model);
            return model;
        }

        /// <summary>Гора: склоны по 60 м, наверху плоско от <paramref name="from"/> до <paramref name="to"/>.</summary>
        private static Func<double, double> Hill(double from, double to, double height)
        {
            return x => height * Math.Max(0.0, Math.Min(1.0, Math.Min((x - from + 60.0) / 60.0, (to + 60.0 - x) / 60.0)));
        }

        private static Func<double, double> Wall(double from, double to, double height)
        {
            return x => x >= from && x <= to ? height : 0.0;
        }

        private static HeliFlightModel Route(double cruise, params double[] points)
        {
            var model = To(points[0], points[1], cruise);
            for (int i = 2; i < points.Length; i += 2)
            {
                model.Next.Add(new[] { points[i], points[i + 1] });
            }
            return model;
        }

        private static void Chain(string name, HeliFlightModel model, double slowest)
        {
            var flight = new HeliFlight(2, 10.0);
            double lastX = model.Next[model.Next.Count - 1][0], lastZ = model.Next[model.Next.Count - 1][1];
            double seconds = 0.0;
            while (seconds < 300.0 && (model.Next.Count > 0 || model.Away > 1.0 || Math.Abs(model.VelocityX) + Math.Abs(model.VelocityZ) > 0.3))
            {
                model.Run(flight, 1.0, double.MaxValue);
                seconds += 1.0;
            }
            model.Run(flight, 20.0, double.MaxValue);
            double above = model.Height - model.Ground, left = model.Away;
            HeliStage stage = model.Run(flight, 90.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: за {1:0} с, в точках от {2:0.0} м/с, мимо не дальше {3:0.0} м, просвет от {4:0.0} м, над последней {5:0.0} м",
                name, seconds, model.SlowestPass, model.WidestPass, model.LowClearance > 1e9 ? 0.0 : model.LowClearance, above));
            True(name + ": прошёл все точки и не врезался", model.Next.Count == 0 && seconds < 300.0 && !model.Crashed);
            True(name + ": в пути не ниже 4 м над землёй", model.LowClearance > 4.0);
            True(name + ": промежуточные не медленнее " + slowest + " м/с", model.SlowestPass >= slowest);
            True(name + ": висит на 10 м у последней и садится", left < 1.0 && Math.Abs(above - 10.0) < 0.5
                && stage == HeliStage.Done && model.TouchSpeed < 1.0
                && Math.Abs(model.X - lastX) < 1.5 && Math.Abs(model.Z - lastZ) < 1.5);
        }

        /// <summary>«Стоп» посреди пути: встать, висеть, потом «Лететь» дальше или «Сесть».</summary>
        private static void Stop(string name, HeliFlightModel model, double furthest)
        {
            var flight = new HeliFlight(2, 10.0);
            model.Run(flight, 40.0, double.MaxValue);
            double from = model.X, speed = model.VelocityX;
            flight.Stop();
            model.Stopped = true;
            model.Run(flight, 40.0, double.MaxValue);
            double at = model.X;
            model.Run(flight, 20.0, double.MaxValue);
            double above = model.Height - model.Ground, moved = Math.Abs(model.X - at);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: нажали на {1:0.0} м/с, встал в {2:0.0} м дальше, за следующие 20 с сместился на {3:0.00} м, высота {4:0.0} м",
                name, speed, at - from, moved, above));
            True(name + ": встаёт не дальше " + furthest + " м", at - from < furthest);
            True(name + ": висит на месте на 10 м", flight.Standing && flight.Stage == HeliStage.Fly && moved < 1.5
                && Math.Abs(model.VelocityX) < 0.3 && Math.Abs(above - 10.0) < 0.5);
            flight.Resume();
            model.Stopped = false;
            True(name + ": «Лететь» - больше не стоит", !flight.Standing);
            model.Run(flight, 150.0, double.MaxValue);
            True(name + ": долетает до точки", model.Away < 1.0 && !model.Crashed);
        }

        /// <summary>«Сесть» посреди пути: погасить скорость и сесть там, где встал.</summary>
        private static void Brake(string name, HeliFlightModel model, double furthest)
        {
            var flight = new HeliFlight(2, 10.0);
            model.Run(flight, 40.0, double.MaxValue);
            double from = model.X, speed = model.VelocityX, height = model.Height;
            double seconds = 0.0, lowest = height, farthest = from;
            model.MaxHeight = 0.0;
            HeliStage stage = model.Run(flight, 0.02, 0.0);
            while (stage != HeliStage.Done && stage != HeliStage.Failed && seconds < 120.0)
            {
                stage = model.Run(flight, 0.5, double.MaxValue);
                seconds += 0.5;
                farthest = Math.Max(farthest, model.X);
                if (Math.Abs(model.VelocityX) > 5.0)
                {
                    lowest = Math.Min(lowest, model.Height);
                }
            }
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: нажали на {1:0.0} м/с, сел в {2:0.0} м дальше, назад {3:0.0} м, высота {4:0.0}-{5:0.0} м из {6:0.0}, за {7:0} с, касание {8:0.00} м/с",
                name, speed, model.X - from, farthest - model.X, lowest, model.MaxHeight, height, seconds, model.TouchSpeed));
            True(name + ": встаёт не дальше " + furthest + " м", model.X - from < furthest);
            True(name + ": назад не летит", farthest - model.X < 3.0);
            True(name + ": не подскакивает и не проваливается", model.MaxHeight < height + 6.0 && lowest > height - 4.0);
            True(name + ": сел мягко", stage == HeliStage.Done && model.TouchSpeed < 1.0);
        }

        private static void Trip(string name, HeliFlightModel model, double past = 3.0)
        {
            var flight = new HeliFlight(2, 10.0);
            double distance = model.Away, arrived = -1.0;
            for (int second = 1; second <= 200; second++)
            {
                model.Run(flight, 1.0, double.MaxValue);
                if (arrived < 0.0 && model.Away < 3.0 && Math.Abs(model.VelocityX) < 0.5)
                {
                    arrived = second;
                }
            }
            double above = model.Height - model.Ground, left = model.Away, over = model.Overshoot;
            HeliStage stage = model.Run(flight, 90.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: прибыл на {1:0} с, до {2:0.0} м/с, за точку {3:0.0} м, просвет в пути от {4:0.0} м, над точкой {5:0.0} м, сел в {6:0.0} м",
                name, arrived, model.MaxSpeed, over, model.LowClearance > 1e9 ? 0.0 : model.LowClearance, above, model.Away));
            True(name + ": долетел и не врезался", arrived > 0.0 && arrived < distance / 5.0 + 90.0 && !model.Crashed);
            True(name + ": за точку не дальше " + past + " м", over < past);
            True(name + ": в пути не ниже 4 м над землёй", model.LowClearance > 4.0);
            True(name + ": висит в метре от точки на 10 м", left < 1.0 && Math.Abs(above - 10.0) < 0.5);
            True(name + ": сел мягко в точке", stage == HeliStage.Done && model.TouchSpeed < 1.0 && model.Away < 1.5
                && Math.Abs(model.Height - model.Ground) < 0.01);
        }

        private static void Flight(string name, HeliFlightModel model)
        {
            var flight = new HeliFlight(2, 10.0);
            model.Run(flight, 40.0, double.MaxValue);
            double height = model.Height, speed = model.Speed, drift = Math.Abs(model.X);
            double highest = model.MaxHeight;
            HeliStage stage = model.Run(flight, 60.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    {0}: на 40-й с {1:0.00} м, {2:0.00} м/с, снос {3:0.00} м; выше всего {4:0.00} м; касание {5:0.00} м/с, до {6:0.00} м от старта",
                name, height, speed, drift, highest, model.TouchSpeed, Math.Abs(model.X)));
            True(name + ": висит на 10 м", Math.Abs(height - 10.0) < 0.5 && Math.Abs(speed) < 0.3);
            True(name + ": перелёт меньше метра", highest < 11.0);
            True(name + ": не уплывает дальше метра", drift < 1.0);
            True(name + ": при калибровке не взлетает", model.CalibrationHeight == 0.0);
            True(name + ": сел мягче 1 м/с", stage == HeliStage.Done && model.Height == 0.0 && model.TouchSpeed < 1.0);
            True(name + ": после посадки винты остановлены", model.RpmNow < 10.0);
        }

        /// <summary>
        /// Склон под вертолётом (2026-12-15): один выброс в замере не склон, настоящий склон и край крыши - склон.
        /// </summary>
        private static void CheckSlope()
        {
            Console.WriteLine("  склон под вертолётом");
            double angle, range;
            var flat = new double[8];
            True("ровно: не склон", !HeliSlope.Steep(flat, 3.0, out angle, out range) && angle < 0.01);
            var bump = new double[8];
            bump[3] = 0.9;
            bool steep = HeliSlope.Steep(bump, 3.0, out angle, out range);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    выброс 0,9 м в одной точке: наклон {0:0.0}°, разброс {1:0.00} м", angle, range));
            True("выброс 0,9 м в одной точке (прежний порог 0,64 м это склон) - не склон", !steep);
            var slope = new double[8];
            for (int i = 0; i < 8; i++)
            {
                slope[i] = 3.0 * Math.Tan(15.0 * Math.PI / 180.0) * Math.Cos(2.0 * Math.PI * i / 8.0);
            }
            True("плоскость 15°: склон", HeliSlope.Steep(slope, 3.0, out angle, out range) && Math.Abs(angle - 15.0) < 1.0);
            var edge = new double[] { 0.0, 0.0, -60.0, -60.0, -60.0, 0.0, 0.0, 0.0 };
            True("край крыши (три точки на 60 м ниже): склон", HeliSlope.Steep(edge, 3.0, out angle, out range));
        }

        private static void True(string what, bool value)
        {
            if (value)
            {
                _passed++;
            }
            else
            {
                _failed++;
            }
            Console.WriteLine((value ? "  ✓ " : "  ✗ ") + what);
        }
    }
}
