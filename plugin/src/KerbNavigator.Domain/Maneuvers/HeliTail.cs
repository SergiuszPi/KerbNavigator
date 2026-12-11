using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Хвостовой винт (2026-12-11): держит курс, каким был при взлёте. Его крутизну и угол без тяги, как у несущих,
    /// меряем перед взлётом по моменту от сил его лопастей вокруг вертикали - так не важны ни размеры винта, ни плечо, ни
    /// то, какой стороной он поставлен. По пробе: около 1 кН·м на градус, линейно до 5°, после 9° тяга падает. Реактивный
    /// момент несущего не меряется: его выбирает накопитель ошибки курса.
    /// </summary>
    internal sealed class HeliTail
    {
        /// <summary>Пробный угол калибровки, градусы: по пробе это около 1 кН·м, трение стоек держит.</summary>
        public const double StepAngle = 1.0;

        /// <summary>Отклонение от угла без тяги, градусы: дальше по пробе срыв.</summary>
        private const double Range = 7.0;

        private const double AngleRate = 20.0;

        /// <summary>Прирост момента на пробном угле меньше этого, кН·м, - винт не отвечает.</summary>
        private const double Weak = 0.01;

        /// <summary>Ускорение курса на ошибку, 1/с², на скорость поворота, 1/с, и накопление, 1/с³.</summary>
        private const double HeadingGain = 1.5, RateGain = 2.4, Integral = 0.6, IntegralLimit = 1.0;

        private double _zeroMoment, _stepMoment, _zero, _slope;
        private double _integral, _previous = double.NaN;
        private bool _calibrated;

        public double Angle { get; private set; }

        /// <summary>Пробный угол: сначала ноль, потом <see cref="StepAngle"/>; момент усредняется, как тяга несущих.</summary>
        public void Calibrate(double dt, HeliRotorState rotor, bool step, int samples)
        {
            Turn(step ? StepAngle : 0.0, dt);
            if (samples <= 0)
            {
                return;
            }
            if (step)
            {
                _stepMoment += (rotor.Lift - _stepMoment) / samples;
            }
            else
            {
                _zeroMoment += (rotor.Lift - _zeroMoment) / samples;
            }
        }

        /// <summary>Крутизна, кН·м на градус и на (об/мин)². <c>false</c> - винт на угол не отвечает.</summary>
        public bool Solve(HeliRotorState rotor)
        {
            double step = _stepMoment - _zeroMoment;
            double square = rotor.Rpm * rotor.Rpm;
            if (Math.Abs(step) < Weak || square <= 0.0)
            {
                return false;
            }
            _slope = step / StepAngle / square;
            _zero = Math.Max(-3.0, Math.Min(3.0, -_zeroMoment / step * StepAngle));
            _calibrated = true;
            return true;
        }

        /// <summary>Лопасти без тяги.</summary>
        public void Level(double dt)
        {
            Turn(_calibrated ? _zero : 0.0, dt);
        }

        /// <summary>Держать курс: <see cref="HeliState.Heading"/> - в ноль.</summary>
        public void Hold(double dt, HeliState state)
        {
            double slope = _slope * state.Tail.Rpm * state.Tail.Rpm;
            double rate = double.IsNaN(_previous) ? 0.0 : Wrap(state.Heading - _previous) / dt;
            _previous = state.Heading;

            // Поток вдоль оси хвостового от полёта боком: без поправки на скорости винт перестал бы слушаться.
            double blade = state.Tail.Rpm * 2.0 * Math.PI / 60.0 * state.Tail.Radius;
            double flow = blade > 1.0 ? Math.Sign(slope) * Math.Atan(state.TailThrough / blade) * 180.0 / Math.PI : 0.0;

            double wanted = -HeadingGain * state.Heading - RateGain * rate + _integral;
            double angle = _zero + flow;
            if (Math.Abs(slope) > 1e-6)
            {
                angle += wanted * state.YawInertia / slope;
            }
            double allowed = Math.Max(_zero + flow - Range, Math.Min(_zero + flow + Range, angle));
            Turn(allowed, dt);

            // На земле курс держат стойки; упёрлись в предел - в ту же сторону не копим.
            bool pinned = (angle - allowed) * slope * -state.Heading > 0.0;
            if (!state.Landed && !pinned)
            {
                _integral = Math.Max(-IntegralLimit, Math.Min(IntegralLimit, _integral - Integral * state.Heading * dt));
            }
        }

        private void Turn(double angle, double dt)
        {
            Angle += Math.Max(-AngleRate * dt, Math.Min(AngleRate * dt, angle - Angle));
        }

        private static double Wrap(double angle)
        {
            return angle - 2.0 * Math.PI * Math.Round(angle / (2.0 * Math.PI));
        }
    }
}
