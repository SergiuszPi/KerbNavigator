using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Размах колебаний аппарата в градусах (2026-11-04, просьба автора: «если колебания меньше 1 градуса -
    /// ускоряй»). Размах - наибольший угол между крайними положениями с последнего сброса, отдельно у двух вещей:
    /// <list type="bullet">
    /// <item><see cref="Axis"/> - ось аппарата: так качается нос, это видно глазом.</item>
    /// <item><see cref="Bend"/> - наибольший у деталей поворот относительно корневой: так гнётся связка. Аппарат
    /// может стоять, а его концы - ходить.</item>
    /// </list>
    /// Прежде мерили скорость (<c>Rigidbody.angularVelocity</c>, порог 0,29°/с), а скорость размаха не говорит:
    /// 0,3°/с при периоде 2 с - это 0,2°, при периоде 20 с - 1,9°. Дрожание мелкой детали держало порог без конца, и
    /// аппарат ждал все 2 минуты (<c>KSP.log</c> 2026-11-04 18:28:58, «раскачка 0.25°/с»).
    /// <para>
    /// Считается по рамке: у каждого канала самые малые и самые большие составляющие, размах - её диагональ. Хранить
    /// отсчёты не нужно, а замер идёт на каждую деталь в каждом кадре. Качание вдоль одной линии рамка мерит точно,
    /// конус завышает, самое большее в √2 раза - ошибка в сторону ожидания.
    /// </para>
    /// </summary>
    public sealed class SwingMeter
    {
        private const double Degrees = 180.0 / Math.PI;

        /// <summary>Составляющих в канале: кватернион детали; у оси четвёртая - ноль.</summary>
        private const int Size = 4;

        private double[] _low = new double[Size * 32];
        private double[] _high = new double[Size * 32];
        private bool[] _has = new bool[32];
        private bool _hasParts;

        /// <summary>Размах оси аппарата, °.</summary>
        public double Axis { get; private set; }

        /// <summary>Наибольший размах детали относительно корневой, °.</summary>
        public double Bend { get; private set; }

        /// <summary>Что больше: ось или изгиб, °.</summary>
        public double Range
        {
            get { return Math.Max(Axis, Bend); }
        }

        /// <summary>Отсчёт оси - единичный вектор, оси координат любые, лишь бы те же от кадра к кадру.</summary>
        public void AddAxis(Vec3 axis)
        {
            // Хорда между близкими единичными векторами равна углу в радианах.
            Axis = Math.Max(Axis, Widen(0, axis.X, axis.Y, axis.Z, 0.0) * Degrees);
        }

        /// <summary>
        /// Отсчёт детали - её поворот относительно корневой, единичный кватернион. Деталь стоит на аппарате под любым
        /// углом, поэтому сравниваются сами кватернионы, а не углы: рамка видит и поворот вокруг оси самой детали.
        /// </summary>
        /// <param name="index">Номер детали на аппарате; от кадра к кадру тот же, иначе скачок сбросит окно.</param>
        public void AddPart(int index, double x, double y, double z, double w)
        {
            int channel = index + 1;
            Grow(channel);
            int at = channel * Size;
            // q и −q - один поворот, а игра может отдать любой из них: без этого рамка раздулась бы на весь круг.
            if (_has[channel] && x * _low[at] + y * _low[at + 1] + z * _low[at + 2] + w * _low[at + 3] < 0.0)
            {
                x = -x;
                y = -y;
                z = -z;
                w = -w;
            }
            // Хорда между близкими кватернионами - половина угла поворота.
            Bend = Math.Max(Bend, 2.0 * Widen(channel, x, y, z, w) * Degrees);
            _hasParts = true;
        }

        /// <summary>Забыть положения оси: дальше размах оси считается заново.</summary>
        public void RestartAxis()
        {
            _has[0] = false;
            Axis = 0.0;
        }

        /// <summary>Забыть положения деталей: дальше изгиб считается заново.</summary>
        public void RestartBend()
        {
            if (_hasParts)
            {
                Array.Clear(_has, 1, _has.Length - 1);
                _hasParts = false;
            }
            Bend = 0.0;
        }

        /// <summary>Забыть всё.</summary>
        public void Restart()
        {
            RestartAxis();
            RestartBend();
        }

        /// <summary>Раздвинуть рамку канала до отсчёта; вернуть её диагональ.</summary>
        private double Widen(int channel, double x, double y, double z, double w)
        {
            int at = channel * Size;
            if (!_has[channel])
            {
                _has[channel] = true;
                _low[at] = _high[at] = x;
                _low[at + 1] = _high[at + 1] = y;
                _low[at + 2] = _high[at + 2] = z;
                _low[at + 3] = _high[at + 3] = w;
                return 0.0;
            }
            double sum = Side(at, x) + Side(at + 1, y) + Side(at + 2, z) + Side(at + 3, w);
            return Math.Sqrt(sum);
        }

        /// <summary>Раздвинуть рамку по одной составляющей; вернуть квадрат стороны.</summary>
        private double Side(int at, double value)
        {
            if (value < _low[at])
            {
                _low[at] = value;
            }
            if (value > _high[at])
            {
                _high[at] = value;
            }
            double side = _high[at] - _low[at];
            return side * side;
        }

        private void Grow(int channel)
        {
            if (channel < _has.Length)
            {
                return;
            }
            int length = Math.Max(_has.Length * 2, channel + 1);
            Array.Resize(ref _has, length);
            Array.Resize(ref _low, length * Size);
            Array.Resize(ref _high, length * Size);
        }
    }
}
