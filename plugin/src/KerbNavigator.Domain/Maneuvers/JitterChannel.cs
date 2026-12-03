using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Насколько дрожит величина за окно (2026-11-04, замер дрожания картинки при автопилотах,
    /// <c>JitterProbe</c>). Подаются приращения за кадр или шаг физики; плавное движение дрожью не считается,
    /// иначе разворот или подъём заслонили бы доли пикселя.
    /// <list type="bullet">
    /// <item><see cref="Rms"/> - насколько точка уходит от середины между соседями,
    /// x[i] − (x[i−1] + x[i+1]) / 2, среднеквадратично. Ровное движение - ноль; пила с размахом a - a; кадр без
    /// шага физики при ровном движении - половина шага в этот кадр и следующий.</item>
    /// <item><see cref="Span"/> - размах за окно за вычетом прямой от первой точки к последней. Ловит то, что
    /// медленнее кадра: на 3 Гц при 60 кадрах <see cref="Rms"/> - лишь 0,035 амплитуды.</item>
    /// <item><see cref="Flips"/> - сколько раз движение сменило знак; половина этого в секунду - примерно
    /// частота.</item>
    /// </list>
    /// </summary>
    public sealed class JitterChannel
    {
        /// <summary>Приращение меньше этого направления не задаёт: смена знака у шума округления - не дрожь.</summary>
        private const double Still = 1e-6;

        private readonly List<double> _points = new List<double>();
        private double _position;
        private double _step;
        private bool _hasStep;
        private int _direction;
        private double _sum;
        private int _count;
        private double _peak;

        /// <summary>Среднеквадратичный уход от середины между соседями, в единицах величины.</summary>
        public double Rms
        {
            get { return _count > 0 ? Math.Sqrt(_sum / _count) : 0.0; }
        }

        /// <summary>Наибольший уход от середины между соседями.</summary>
        public double Peak
        {
            get { return _peak; }
        }

        /// <summary>Сколько раз движение сменило знак.</summary>
        public int Flips { get; private set; }

        /// <summary>Размах за окно за вычетом прямой от первой точки к последней.</summary>
        public double Span
        {
            get
            {
                if (_points.Count < 3)
                {
                    return 0.0;
                }
                double first = _points[0];
                double slope = (_points[_points.Count - 1] - first) / (_points.Count - 1);
                double low = 0.0, high = 0.0;
                for (int i = 1; i < _points.Count; i++)
                {
                    double off = _points[i] - first - slope * i;
                    low = Math.Min(low, off);
                    high = Math.Max(high, off);
                }
                return high - low;
            }
        }

        /// <summary>Приращение за кадр или шаг.</summary>
        public void AddStep(double step)
        {
            if (_points.Count == 0)
            {
                _points.Add(_position);
            }
            _position += step;
            _points.Add(_position);

            if (_hasStep)
            {
                double off = (_step - step) / 2.0;
                _sum += off * off;
                _count++;
                _peak = Math.Max(_peak, Math.Abs(off));
            }
            _step = step;
            _hasStep = true;

            if (Math.Abs(step) >= Still)
            {
                int direction = Math.Sign(step);
                if (_direction != 0 && direction != _direction)
                {
                    Flips++;
                }
                _direction = direction;
            }
        }

        /// <summary>Новое окно: счёт заново, а прошлое приращение остаётся, иначе стык окон выпал бы из счёта.</summary>
        public void NextWindow()
        {
            _points.Clear();
            _position = 0.0;
            _sum = 0.0;
            _count = 0;
            _peak = 0.0;
            Flips = 0;
        }

        /// <summary>Разрыв: аппарат сменился, время ускорено. Следующее приращение ни с чем не сравнивать.</summary>
        public void Forget()
        {
            NextWindow();
            _hasStep = false;
            _direction = 0;
        }

        /// <summary>
        /// Сколько пикселей у центра экрана занимает градус поворота камеры: половина высоты, делённая на
        /// тангенс половины угла зрения (по вертикали, как <c>Camera.fieldOfView</c>).
        /// </summary>
        public static double PixelsPerDegree(double screenHeight, double fieldOfView)
        {
            return screenHeight / 2.0 / Math.Tan(fieldOfView / 2.0 * Math.PI / 180.0) * Math.PI / 180.0;
        }
    }
}
