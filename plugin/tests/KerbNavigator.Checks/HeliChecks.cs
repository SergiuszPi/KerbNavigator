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
