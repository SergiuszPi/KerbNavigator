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
            bool pushed = false;
            while (command.Stage != HeliProbeStage.Done && time < 600.0)
            {
                command = script.Next(time, lift);
                lift = command.LiftAngle * perDegree;
                most = Math.Max(most, lift);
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
            True(name + "ряд оборван у 0,8 веса", most >= HeliProbeScript.LiftLimit - 1e-9);
            True(name + "угол для рулей - половина веса", Math.Abs(stickAngle * perDegree - 0.5) < 0.15);
            True(name + "12 команд рулей: три оси, две стороны, два захода", commands == 12);
            True(name + "боковые винты ходят, только когда они есть",
                seen.Contains(HeliProbeStage.Side) == side && (sideHigh == (side ? 15.0 : 0.0)) && (sideLow == (side ? -15.0 : 0.0)));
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
            Trip("поток отнимает тягу втрое сильнее", With(To(300.0, 0.0, 10.0), m => m.Inflow = 3.0));
            // Постоянную помеху у точки выбирает медленный накопитель сноса, поэтому заход за неё чуть дальше.
            Trip("тяга косит на 2°", With(To(300.0, 0.0, 10.0), m => m.Bias = 0.035), 4.0);
            Trip("гора 30 м на пути", With(To(400.0, 0.0, 10.0), m => m.Terrain = Hill(150.0, 250.0, 30.0)));
            Trip("здание 60 м у самого старта", With(To(300.0, 0.0, 10.0), m => m.Terrain = Wall(40.0, 60.0, 60.0)));
            Trip("точка на 40 м ниже", With(To(300.0, 0.0, 10.0), m => m.Terrain = x => x > 100.0 ? -40.0 : 0.0));
            Trip("точка на 50 м выше", With(To(300.0, 0.0, 10.0), m => m.Terrain = x => x > 150.0 ? 50.0 : 0.0));

            var halfway = To(600.0, 0.0, 10.0);
            var brake = new HeliFlight(2, 10.0);
            halfway.Run(brake, 40.0, double.MaxValue);
            double from = halfway.X, speed = halfway.VelocityX;
            HeliStage ended = halfway.Run(brake, 90.0, 0.0);
            Console.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "    «Сесть» в пути на {0:0} м и {1:0.0} м/с: сел на {2:0} м, касание {3:0.00} м/с",
                from, speed, halfway.X, halfway.TouchSpeed));
            True("«Сесть» в пути: тормозит и садится впереди", ended == HeliStage.Done && speed > 8.0
                && halfway.X > from && halfway.X < from + 150.0 && halfway.TouchSpeed < 1.0 && !halfway.Crashed);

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
