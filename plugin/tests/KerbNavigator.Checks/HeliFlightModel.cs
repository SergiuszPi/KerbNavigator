using System;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Модель соосного вертолёта для проверок (2026-12-11), по пробе автора: 1,393 т, два винта, тяга винта
    /// 5,3·10⁻⁵ кН на (об/мин)² и градус, лопасть на 2,2 м от оси. Угол атаки уменьшает набор высоты
    /// (atan(v / скорость лопасти)) сразу, а угол лопасти доходит до заданного не сразу: так в игре, силу она считает
    /// каждый шаг по тому, что есть. Наклон тоже запаздывает, земля держит снизу.
    /// </summary>
    internal sealed class HeliFlightModel
    {
        private const double Dt = 0.02;
        private const double Gravity = 9.81;

        public double Mass = 1.393;
        public double Rpm = 460.0;
        public double Slope = 5.3e-5;
        public double LiftLag = 0.25;
        public double TiltLag = 0.5;
        public double Radius = 2.2;

        /// <summary>Во сколько раз набор высоты сказывается на тяге сильнее расчётного; 0 - никак.</summary>
        public double Inflow = 1.0;

        /// <summary>Знак тяги винтов: -1 - собраны наоборот.</summary>
        public double Sign = 1.0;

        /// <summary>Угол, при котором винт не тянет, градусы.</summary>
        public double Offset;

        /// <summary>Постоянный перекос тяги по X, касательная: гироскопы держат не ту ось.</summary>
        public double Bias;

        public double Height, Speed, X, VelocityX, TiltX;
        public double MaxHeight, MaxDrift, CalibrationHeight, TouchSpeed;
        public bool Failed;

        private double _blade;

        public bool Landed
        {
            get { return Height <= 0.0; }
        }

        public HeliStage Run(HeliFlight flight, double seconds, double landAt)
        {
            var rotors = new HeliRotorState[2];
            double time = 0.0;
            // Как у автора: сохранённые -2° прижимают к земле.
            _blade = -2.0 * Sign;
            while (time < seconds && flight.Stage != HeliStage.Done && flight.Stage != HeliStage.Failed)
            {
                if (time >= landAt && flight.Stage == HeliStage.Fly)
                {
                    flight.Land();
                }
                for (int i = 0; i < 2; i++)
                {
                    rotors[i] = new HeliRotorState
                    {
                        Lift = Lift(_blade) / 2.0,
                        Rpm = Rpm,
                    };
                }
                var state = new HeliState
                {
                    Height = Math.Max(0.0, Height),
                    VerticalSpeed = Speed,
                    Weight = Mass * Gravity,
                    TiltCos = 1.0 / Math.Sqrt(1.0 + TiltX * TiltX),
                    Landed = Landed,
                    X = X,
                    VelocityX = VelocityX,
                };
                HeliOutput output = flight.Step(Dt, state, rotors);

                double angle = (flight.Angle(0) + flight.Angle(1)) / 2.0;
                _blade += (angle - _blade) * Dt / LiftLag;
                TiltX += (output.TiltX - TiltX) * Dt / TiltLag;

                double accel = Lift(_blade) / Mass - Gravity;
                Speed += accel * Dt;
                Height += Speed * Dt;
                if (Height <= 0.0)
                {
                    if (Speed < 0.0)
                    {
                        TouchSpeed = flight.Airborne ? Math.Max(TouchSpeed, -Speed) : TouchSpeed;
                    }
                    Height = 0.0;
                    Speed = Math.Max(0.0, Speed);
                    VelocityX = 0.0;
                }
                else
                {
                    VelocityX += (Gravity * (TiltX + Bias) - 0.05 * VelocityX) * Dt;
                    X += VelocityX * Dt;
                }
                MaxHeight = Math.Max(MaxHeight, Height);
                MaxDrift = Math.Max(MaxDrift, Math.Abs(X));
                if (flight.Stage == HeliStage.CalibrateZero || flight.Stage == HeliStage.CalibrateStep)
                {
                    CalibrationHeight = Math.Max(CalibrationHeight, Height);
                }
                time += Dt;
            }
            Failed = flight.Stage == HeliStage.Failed;
            return flight.Stage;
        }

        private double Lift(double angle)
        {
            double inflow = Inflow * Math.Atan(Speed / (Rpm * 2.0 * Math.PI / 60.0 * Radius)) * 180.0 / Math.PI;
            return 2.0 * Slope * Rpm * Rpm * (Sign * (angle - Offset) - inflow);
        }
    }
}
