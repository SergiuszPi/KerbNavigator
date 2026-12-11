using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что делает винт: решает только его ось и плечо от центра масс.</summary>
    public enum RotorRole
    {
        /// <summary>Ось вверх: несущий.</summary>
        Lift,

        /// <summary>Ось горизонтальна и даёт момент по курсу: хвостовой.</summary>
        Tail,

        /// <summary>Ось горизонтальна, плеча по курсу нет: толкающий или тянущий.</summary>
        Pusher,

        /// <summary>Ни вверх, ни вбок.</summary>
        Tilted,

        /// <summary>Лопастей на роторе нет.</summary>
        Bare,
    }

    public enum HeliScheme
    {
        NoLift,

        /// <summary>Один несущий и хвостовой.</summary>
        TailRotor,

        /// <summary>Два несущих на одной оси.</summary>
        Coaxial,

        /// <summary>Два несущих на разных осях: тандем и поперечная.</summary>
        Twin,

        /// <summary>Три несущих и больше.</summary>
        Multi,

        /// <summary>Один несущий без хвостового: курс держать нечем, кроме гироскопов.</summary>
        SingleNoTail,
    }

    /// <summary>
    /// Винт в местных осях: Y - вверх от тела, X и Z - горизонтальные, любые взаимно перпендикулярные.
    /// <see cref="Offset"/> - от центра масс аппарата, м.
    /// </summary>
    public struct RotorGeometry
    {
        public Vec3 Axis;
        public Vec3 Offset;
        public int Blades;
    }

    /// <summary>
    /// Распознавание схемы вертолёта (2026-12-11). Нос аппарата не спрашивается: у вертолёта из VAB «вперёд»
    /// управляющей детали смотрит не туда, куда у собранного в SPH. Поэтому винты различаются только по оси
    /// относительно вертикали и по плечу вокруг неё.
    /// </summary>
    public static class HeliLayout
    {
        /// <summary>Ось ближе этого к вертикали (косинус) - несущий.</summary>
        private const double LiftAxis = 0.8;

        /// <summary>Ось дальше этого от вертикали - боковой.</summary>
        private const double SideAxis = 0.5;

        /// <summary>Плечо по курсу, м, с которого боковой винт - хвостовой.</summary>
        private const double TailLever = 0.5;

        /// <summary>Несущие винты, чьи оси ближе этого по горизонтали, м, - соосные.</summary>
        private const double CoaxialGap = 0.5;

        public static RotorRole Role(RotorGeometry rotor)
        {
            if (rotor.Blades <= 0)
            {
                return RotorRole.Bare;
            }
            double length = rotor.Axis.Length;
            double up = length > 0.0 ? Math.Abs(rotor.Axis.Y) / length : 0.0;
            if (up >= LiftAxis)
            {
                return RotorRole.Lift;
            }
            if (up > SideAxis)
            {
                return RotorRole.Tilted;
            }
            return YawLever(rotor) >= TailLever ? RotorRole.Tail : RotorRole.Pusher;
        }

        /// <summary>Плечо тяги винта вокруг вертикали, м: вертикальная часть векторного произведения места и оси.</summary>
        public static double YawLever(RotorGeometry rotor)
        {
            double length = rotor.Axis.Length;
            return length > 0.0 ? Math.Abs(Vec3.Cross(rotor.Offset, rotor.Axis).Y) / length : 0.0;
        }

        public static HeliScheme Scheme(IList<RotorGeometry> rotors)
        {
            var lifts = new List<RotorGeometry>();
            bool tail = false;
            foreach (RotorGeometry rotor in rotors)
            {
                RotorRole role = Role(rotor);
                if (role == RotorRole.Lift)
                {
                    lifts.Add(rotor);
                }
                tail |= role == RotorRole.Tail;
            }
            if (lifts.Count == 0)
            {
                return HeliScheme.NoLift;
            }
            if (lifts.Count == 1)
            {
                return tail ? HeliScheme.TailRotor : HeliScheme.SingleNoTail;
            }
            if (lifts.Count == 2)
            {
                Vec3 gap = lifts[0].Offset - lifts[1].Offset;
                return Math.Sqrt(gap.X * gap.X + gap.Z * gap.Z) < CoaxialGap ? HeliScheme.Coaxial : HeliScheme.Twin;
            }
            return HeliScheme.Multi;
        }
    }
}
