using System;

namespace KerbNavigator.Domain.Maneuvers
{
    public enum HeliProbeStage
    {
        /// <summary>Угол лопастей несущих вверх от нуля.</summary>
        LiftUp,

        /// <summary>Угол несущих вниз от нуля: заранее не известно, какой знак поднимает.</summary>
        LiftDown,

        /// <summary>Угол боковых винтов: вверх и вниз.</summary>
        Side,

        /// <summary>Команды тангажа, крена и курса при лопастях, как их настроил игрок.</summary>
        Sticks,

        /// <summary>Те же команды с включёнными каналами лопастей.</summary>
        StickBlades,

        Done,
    }

    /// <summary>Что сейчас выставить на аппарате.</summary>
    public struct HeliProbeCommand
    {
        public HeliProbeStage Stage;
        public double LiftAngle;
        public double SideAngle;
        public double Pitch;
        public double Roll;
        public double Yaw;
    }

    /// <summary>
    /// Сценарий пробы вертолёта (2026-12-11): всё на земле, аппарат не взлетает. Угол лопастей ходит ступенями,
    /// и ряд в эту сторону обрывается, едва подъёмная сила доходит до <see cref="LiftLimit"/> веса. Команды
    /// рулей даются при угле примерно на половину веса: без тяги лопасти не отвечают.
    /// </summary>
    public sealed class HeliProbeScript
    {
        /// <summary>Ступень угла несущих: первая проба 2026-12-11 показала около 1,1 веса на градус, ступень в градус проскочила всё.</summary>
        public const double Step = 0.2;
        public const double SideStep = 1.0;
        public const double MaxAngle = 3.0;
        public const double MaxSideAngle = 15.0;
        public const double Hold = 1.5;
        public const double StickHold = 1.0;

        /// <summary>Доля веса, на которой ряд обрывается.</summary>
        public const double LiftLimit = 0.8;

        /// <summary>Доля веса, при угле на которую дают команды рулей.</summary>
        /// <summary>
        /// 2026-12-15: было 0,5 - при половине веса в подъёме и полном тангаже вертолёт на стойках опрокинулся хвостом вниз
        /// (журнал: высота середины 0,18 до 0,48 м за секунду, хвост задел землю), и проба оборвалась. Опорный момент стоек
        /// около 0,8 м × (вес минус подъём) меньше момента гироскопов 15 кН·м, поэтому подъём меньше.
        /// </summary>
        public const double StickLift = 0.25;

        /// <summary>Тангаж, крен, курс, в обе стороны, с паузой после каждой.</summary>
        private const int Sticks = 6;

        /// <summary>
        /// Величина команды руля, 2026-12-15: было 1,0 - в журнале 22:09 тангаж +1 и -1 по очереди качали вертолёт на стойках, он
        /// стучал то хвостом, то носом, середина «подпрыгивала» на 0,17 м при скорости вверх 0,83 м/с, и проба обрывалась. Момент
        /// от руля линеен, поэтому 0,3 даёт те же передаточные числа, но втрое слабее раскачивает.
        /// </summary>
        public const double StickValue = 0.3;

        private readonly bool _side;
        private HeliProbeStage _stage = HeliProbeStage.LiftUp;
        private double _since = double.NaN;
        private int _step;

        /// <summary>Угол, давший ближнюю к половине веса подъёмную силу.</summary>
        private double _stickAngle;
        private double _stickError = double.MaxValue;

        public HeliProbeScript(bool side)
        {
            _side = side;
        }

        /// <summary>Следующий шаг: <paramref name="liftRatio"/> - подъёмная сила несущих в долях веса сейчас.</summary>
        public HeliProbeCommand Next(double time, double liftRatio)
        {
            if (double.IsNaN(_since))
            {
                _since = time;
            }
            double elapsed = time - _since;
            bool sweep = _stage == HeliProbeStage.LiftUp || _stage == HeliProbeStage.LiftDown;
            // Обрыв не ждёт конца ступени: за полторы секунды лишняя тяга успеет поднять. Прижим обрывает так же
            // (2026-12-11: на вертолёте с хвостовым вниз дошло до 4 весов, и отпущенные стойки подбросили его);
            // на нулевой ступени не смотрим: лопасти ещё идут от сохранённого у игрока угла.
            if (sweep && (liftRatio >= LiftLimit || _step > 0 && liftRatio <= -LiftLimit))
            {
                Enter(_stage == HeliProbeStage.LiftUp ? HeliProbeStage.LiftDown : AfterLift(), time);
            }
            else if (_stage != HeliProbeStage.Done && elapsed >= Length())
            {
                // Только поднимающий угол: на прижимающем рули проверять нечего.
                if (sweep && _step > 0 && liftRatio > 0.0 && Math.Abs(liftRatio - StickLift) < _stickError)
                {
                    _stickError = Math.Abs(liftRatio - StickLift);
                    _stickAngle = Angle(_step);
                }
                _step++;
                _since = time;
                if (_step >= Count())
                {
                    Enter(_stage == HeliProbeStage.LiftUp ? HeliProbeStage.LiftDown
                        : _stage == HeliProbeStage.LiftDown ? AfterLift()
                        : (HeliProbeStage)((int)_stage + 1), time);
                }
            }
            return Command();
        }

        private HeliProbeStage AfterLift()
        {
            return _side ? HeliProbeStage.Side : HeliProbeStage.Sticks;
        }

        private void Enter(HeliProbeStage stage, double time)
        {
            _stage = stage;
            _step = 0;
            _since = time;
        }

        private double Length()
        {
            return _stage == HeliProbeStage.Sticks || _stage == HeliProbeStage.StickBlades ? StickHold : Hold;
        }

        private int Count()
        {
            int sweep = (int)Math.Round(MaxAngle / Step) + 1;
            switch (_stage)
            {
                case HeliProbeStage.LiftUp:
                case HeliProbeStage.LiftDown:
                    return sweep;
                case HeliProbeStage.Side:
                    return 2 * SideCount();
                default:
                    return 2 * Sticks;
            }
        }

        private static int SideCount()
        {
            return (int)Math.Round(MaxSideAngle / SideStep) + 1;
        }

        private double Angle(int step)
        {
            return (_stage == HeliProbeStage.LiftDown ? -step : step) * Step;
        }

        private HeliProbeCommand Command()
        {
            var command = new HeliProbeCommand { Stage = _stage };
            if (_stage == HeliProbeStage.LiftUp || _stage == HeliProbeStage.LiftDown)
            {
                command.LiftAngle = Angle(_step);
            }
            else if (_stage == HeliProbeStage.Side)
            {
                int sweep = SideCount();
                command.SideAngle = _step < sweep ? _step * SideStep : -(_step - sweep) * SideStep;
            }
            else if (_stage != HeliProbeStage.Done)
            {
                command.LiftAngle = _stickAngle;
                // Чётный шаг - команда, нечётный - пауза: видно, что отклик затух.
                if (_step % 2 == 0)
                {
                    int stick = _step / 2;
                    double value = stick % 2 == 0 ? StickValue : -StickValue;
                    if (stick / 2 == 0)
                    {
                        command.Pitch = value;
                    }
                    else if (stick / 2 == 1)
                    {
                        command.Roll = value;
                    }
                    else
                    {
                        command.Yaw = value;
                    }
                }
            }
            return command;
        }
    }
}
