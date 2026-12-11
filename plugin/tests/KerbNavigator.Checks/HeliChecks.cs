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
            CheckProbe(0.1, false);
            CheckProbe(-0.1, true);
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
            True(name + "угол для рулей - половина веса", Math.Abs(stickAngle * perDegree - 0.5) < 1e-9);
            True(name + "12 команд рулей: три оси, две стороны, два захода", commands == 12);
            True(name + "боковые винты ходят, только когда они есть",
                seen.Contains(HeliProbeStage.Side) == side && (sideHigh == (side ? 15.0 : 0.0)) && (sideLow == (side ? -15.0 : 0.0)));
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
