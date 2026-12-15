using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Хвостовой винт (2026-12-11): держит курс, каким был при взлёте. Его крутизну и угол без тяги, как у несущих,
    /// меряем перед взлётом по моменту от сил его лопастей вокруг вертикали - так не важны ни размеры винта, ни плечо, ни
    /// то, какой стороной он поставлен. По пробе: около 1 кН·м на градус, линейно до 5°, после 9° тяга падает. Реактивный
    /// момент несущего не меряется: его выбирает накопитель.
    /// <para>В первом полёте (2026-12-11) вертолёт крутился: на земле его разворачивал привод несущего (21°/с), замер
    /// на вращающемся аппарате принял изменение потока от вращения за отклик на угол и получил крутизну с обратным
    /// знаком. Поэтому на земле курс держат гироскопы (<see cref="Help"/>), замер на вращающемся не засчитывается, а
    /// регулятор ведёт скорость поворота: перескок ошибки через 180° не раскачивает.</para>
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

        /// <summary>Быстрее этого при замере, рад/с, - замер не годится.</summary>
        private const double Still = 0.1;

        /// <summary>За сколько секунд после отрыва гироскопы отдают курс: накопитель успевает набрать момент.</summary>
        private const double HelpFade = 4.0;

        /// <summary>Нос стоит: ошибка, рад, скорость, рад/с, и сколько секунд подряд.</summary>
        private const double QuietHeading = 0.1, QuietRate = 0.03, QuietTime = 1.0;

        /// <summary>Скорость возврата на ошибку курса у гироскопов, 1/с, и ускорение на ошибку скорости, 1/с.</summary>
        private const double GyroHeading = 2.0, GyroRate = 5.0;

        /// <summary>Скорость возврата на ошибку курса, 1/с, и её предел, рад/с; ускорение на ошибку скорости, 1/с, и
        /// накопление, 1/с².</summary>
        private const double HeadingGain = 0.6, MaxRate = 0.5, RateGain = 2.4, Integral = 1.0, IntegralLimit = 3.0;

        private double _zeroMoment, _stepMoment, _zero, _slope;
        private double _integral, _previous = double.NaN, _gyroPrevious = double.NaN;
        private bool _calibrated, _pinned;
        private double _quiet;

        /// <summary>При замере аппарат вращался.</summary>
        public bool Turned { get; private set; }

        /// <summary>Доля помощи гироскопов по курсу.</summary>
        public double Help { get; private set; } = 1.0;

        public double Angle { get; private set; }

        /// <summary>Пробный угол: сначала ноль, потом <see cref="StepAngle"/>; момент усредняется, как тяга несущих.</summary>
        public void Calibrate(double dt, HeliState state, bool step, int samples)
        {
            HeliRotorState rotor = state.Tail;
            Turned |= samples > 0 && Math.Abs(Rate(dt, state.Heading)) > Still;
            _previous = state.Heading;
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
            if (Turned || Math.Abs(step) < Weak || square <= 0.0)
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
            double rate = Rate(dt, state.Heading);
            _previous = state.Heading;

            // Поток вдоль оси хвостового от полёта боком: без поправки на скорости винт перестал бы слушаться.
            double blade = state.Tail.Rpm * 2.0 * Math.PI / 60.0 * state.Tail.Radius;
            double flow = blade > 1.0 ? Math.Sign(slope) * Math.Atan(state.TailThrough / blade) * 180.0 / Math.PI : 0.0;

            double miss = Math.Max(-MaxRate, Math.Min(MaxRate, -HeadingGain * Wrap(state.Heading))) - rate;
            double wanted = RateGain * miss + _integral;
            double angle = _zero + flow;
            if (Math.Abs(slope) > 1e-6)
            {
                angle += wanted * state.YawInertia / slope;
            }
            double allowed = Math.Max(_zero + flow - Range, Math.Min(_zero + flow + Range, angle));
            Turn(allowed, dt);

            // На земле курс держат стойки; упёрлись в предел - в ту же сторону не копим.
            bool pinned = (angle - allowed) * slope * miss > 0.0;
            _pinned = pinned;
            if (!state.Landed && !pinned)
            {
                _integral = Math.Max(-IntegralLimit, Math.Min(IntegralLimit, _integral + Integral * miss * dt));
            }
        }

        /// <summary>Сколько курса ещё держать гироскопам.</summary>
        public void Share(double dt, bool landed)
        {
            // Хвостовой упёрся в предел - гироскопы помогают дальше: иначе нос ушёл бы.
            Help = landed || _pinned ? Math.Min(1.0, Help + dt) : Math.Max(0.0, Help - dt / HelpFade);
        }

        /// <summary>
        /// Команда гироскопам: вернуть курс взлёта. Своя, а не общего регулятора (2026-12-11): тот делит нужный момент на
        /// все возможные, и у крутящихся лопастей несущего он огромен на бумаге - команда пропадала, вертолёт вращался,
        /// хотя по курсу лопасти не дают ничего.
        /// </summary>
        public double Gyro(double dt, HeliState state)
        {
            double heading = Wrap(state.Heading);
            double rate = double.IsNaN(_gyroPrevious) ? 0.0 : Wrap(state.Heading - _gyroPrevious) / dt;
            _gyroPrevious = state.Heading;
            if (state.WheelTorque <= 0.0)
            {
                return 0.0;
            }
            double miss = Math.Max(-MaxRate, Math.Min(MaxRate, -GyroHeading * heading)) - rate;
            return Math.Max(-1.0, Math.Min(1.0, GyroRate * miss * state.YawInertia / state.WheelTorque));
        }

        /// <summary>
        /// Нос стоит: ошибка курса и скорость малы дольше секунды. Пока винт разгоняется, привод держит нос в стороне
        /// (по журналу 2026-12-11 на 20°, 13 кН·м), а когда разгон кончается, нос рывком возвращается - замер в это время
        /// ничего не стоит.
        /// </summary>
        public bool Quiet(double dt, HeliState state)
        {
            double rate = Rate(dt, state.Heading);
            _quiet = Math.Abs(Wrap(state.Heading)) < QuietHeading && Math.Abs(rate) < QuietRate ? _quiet + dt : 0.0;
            _previous = state.Heading;
            return _quiet >= QuietTime;
        }

        private double Rate(double dt, double heading)
        {
            return double.IsNaN(_previous) ? 0.0 : Wrap(heading - _previous) / dt;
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
