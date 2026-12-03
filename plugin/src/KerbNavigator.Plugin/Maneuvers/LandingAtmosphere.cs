using System;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Воздух для посадки в точку (2026-11-03) - данные для <see cref="LandingAir"/>:
    /// скорость звука по таблице тела, тяга по высоте и сопротивление аппарата.
    /// <para>
    /// Сопротивление - как у игры (<c>FlightIntegrator.UpdateAerodynamics</c>): ускорение
    /// K·ρ·v², K = 0,0005·ΣAreaDrag(M)·DragCubeMultiplier·DragMultiplier·Re(ρ·v)/m, где
    /// AreaDrag - из кубов деталей при обтекании «нос против скорости»
    /// (<c>DragCubeList.SetDrag</c>), а Re - поправка на разрежённый воздух
    /// (<c>PhysicsGlobals.DragCurvePseudoReynolds</c>). Игра сама зовёт SetDrag на каждом шаге
    /// в воздухе, прежде чем брать AreaDrag, - поэтому зов отсюда ей не мешает.
    /// Это оценка до входа; в воздухе её поправляет замер (<see cref="Scale"/>).
    /// </para>
    /// </summary>
    internal sealed class LandingAtmosphere
    {
        private const int Samples = 32;

        /// <summary>K·m, м²/кг·т, если кубов нет ни у одной детали: дальше его поправит замер.</summary>
        private const double NoCubes = 4e-4;

        private static readonly double[] Machs =
        {
            0.0, 0.25, 0.5, 0.7, 0.85, 0.95, 1.05, 1.2, 1.5, 2.0, 3.0, 5.0, 8.0, 12.0, 20.0,
        };

        private readonly CelestialBody _body;
        private readonly double[] _factor = new double[Machs.Length];
        private readonly double[] _sound = new double[Samples];
        private readonly double[] _thrust = new double[Samples];

        public LandingAtmosphere(CelestialBody body, Func<double, double> density)
        {
            _body = body;
            for (int i = 0; i < Samples; i++)
            {
                double altitude = body.atmosphereDepth * i / (Samples - 1);
                double pressure = body.GetPressure(altitude);
                double sound = body.GetSpeedOfSound(pressure, body.GetDensity(pressure, body.GetTemperature(altitude)));
                // У самого верха давления и плотности нет - звук как ниже.
                _sound[i] = sound > 0.0 ? sound : (i > 0 ? _sound[i - 1] : 300.0);
            }
            Air = new LandingAir
            {
                Depth = body.atmosphereDepth,
                Density = density,
                Sound = height => Table(_sound, height),
                DragK = (mach, flow) => Scale * Base(mach, flow),
                Thrust = height => Table(_thrust, height),
            };
        }

        /// <summary>Для домена: сопротивление - с <see cref="Scale"/> и нынешней <see cref="Mass"/>.</summary>
        public LandingAir Air { get; private set; }

        /// <summary>Замер к расчёту: во сколько раз сопротивление больше, чем по кубам и таблице плотности.</summary>
        public double Scale { get; set; } = 1.0;

        /// <summary>Масса аппарата сейчас, т.</summary>
        public double Mass { get; set; }

        /// <summary>K при обтекании «нос против скорости», м²/кг, по кубам: до замера. Для журнала.</summary>
        public double AtMach(double mach)
        {
            return Base(mach, 1.0);
        }

        /// <summary>K на этой высоте при этой скорости без поправки замером, м²/кг.</summary>
        public double Unscaled(double height, double speed)
        {
            double sound = Table(_sound, height);
            return Base(sound > 0.0 ? speed / sound : 0.0, Air.Density(height) * speed);
        }

        /// <summary>
        /// Кубы деталей при «нос против скорости»: скорость - против носа, так что в осях
        /// детали направление - <c>InverseTransformDirection(нос)</c> (в игре -
        /// <c>-InverseTransformDirection(скорость)</c>). Закрытые обтекателем детали потока не видят.
        /// </summary>
        public void Measure(Vessel vessel)
        {
            Array.Clear(_factor, 0, _factor.Length);
            Vector3 nose = vessel.ReferenceTransform.up;
            foreach (Part part in vessel.parts)
            {
                if (part == null || part.ShieldedFromAirstream || part.partTransform == null || part.DragCubes == null
                    || part.DragCubes.None)
                {
                    continue;
                }
                Vector3 local = part.partTransform.InverseTransformDirection(nose);
                for (int i = 0; i < Machs.Length; i++)
                {
                    part.DragCubes.SetDrag(local, (float)Machs[i]);
                    _factor[i] += part.DragCubes.AreaDrag;
                }
            }
            double scale = 0.0005 * PhysicsGlobals.DragCubeMultiplier * PhysicsGlobals.DragMultiplier;
            for (int i = 0; i < Machs.Length; i++)
            {
                _factor[i] *= scale;
            }
        }

        /// <summary>Тяга по высоте, кН: <paramref name="byPressure"/> - по давлению в атмосферах.</summary>
        public void Engines(Func<double, double> byPressure)
        {
            for (int i = 0; i < Samples; i++)
            {
                double altitude = _body.atmosphereDepth * i / (Samples - 1);
                _thrust[i] = byPressure(_body.GetPressure(altitude) * LandingPilot.KpaToAtmospheres);
            }
        }

        private double Base(double mach, double flow)
        {
            double factor = Mach(mach);
            if (factor <= 0.0)
            {
                factor = NoCubes;
            }
            return Mass > 0.0
                ? factor * PhysicsGlobals.DragCurvePseudoReynolds.Evaluate((float)flow) / Mass
                : 0.0;
        }

        private double Mach(double mach)
        {
            int last = Machs.Length - 1;
            if (mach >= Machs[last])
            {
                return _factor[last];
            }
            int i = 0;
            while (mach >= Machs[i + 1])
            {
                i++;
            }
            return _factor[i] + (_factor[i + 1] - _factor[i]) * (mach - Machs[i]) / (Machs[i + 1] - Machs[i]);
        }

        private double Table(double[] table, double height)
        {
            double position = Math.Max(0.0, Math.Min(1.0, height / _body.atmosphereDepth)) * (Samples - 1);
            int i = Math.Min(Samples - 2, (int)position);
            return table[i] + (table[i + 1] - table[i]) * (position - i);
        }
    }
}
