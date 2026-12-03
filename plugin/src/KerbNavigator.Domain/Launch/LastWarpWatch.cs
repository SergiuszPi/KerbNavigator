namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Пора ли второе ускорение времени (2026-11-03, просьба автора). После
    /// первого аппарат ждал начала разгона все 35 с и больше, хотя уже смотрел
    /// на узел и стоял спокойно. Теперь - только пока не убедится в этом: вышел
    /// из ускорения, смотрит на цель и размах в пределах
    /// (<see cref="CalmWatch"/>), - и время ускоряется ещё раз, до
    /// <see cref="Lead"/> с перед началом. В отличие от первого - без «ускорять
    /// как есть»: качается сильнее - ждём начала при обычном ходе времени, чтобы
    /// качающаяся связка не замерла изогнутой за секунды до разгона. Момент
    /// один на исполнение: ускорили, опоздали или ускорять нельзя - больше не
    /// пробует.
    /// </summary>
    public sealed class LastWarpWatch
    {
        /// <summary>За столько секунд до начала разгона второе ускорение кончается.</summary>
        public const double Lead = 5.0;

        /// <summary>
        /// Короче стольких секунд второе ускорение не начинается. Игра
        /// (<c>TimeWarp.getMaxWarpRateForTravel</c>, сверено инспектором) с числами
        /// кнопки навбола, 8 и 2,5, отрезок до 12,5 с вовсе не ускоряет, а 15 с
        /// проходит при 5× примерно за 4 с.
        /// </summary>
        public const double MinRun = 15.0;

        private readonly CalmWatch _calm = new CalmWatch();

        /// <summary>Сюда идут отсчёты оси и деталей до <see cref="Step"/> этого кадра, отсюда - размах для журнала.</summary>
        public CalmWatch Calm
        {
            get { return _calm; }
        }

        /// <summary>Второе ускорение уже начато или его не будет.</summary>
        public bool Over { get; private set; }

        /// <summary>Новое исполнение узла.</summary>
        public void Reset()
        {
            Over = false;
            _calm.Reset();
        }

        /// <summary>
        /// Годится ли момент: до начала <paramref name="left"/> с, первое ускорение
        /// кончалось за <paramref name="lead"/> с. Поздно - отрезок до
        /// <see cref="Lead"/> короче <see cref="MinRun"/>. Рано - до начала больше,
        /// чем бывает после первого ускорения или без него (запас и
        /// <see cref="Burn.WarpMinRun"/>): значит, первое прервали, и дальше ждём
        /// без ускорения.
        /// </summary>
        public static bool Fits(double left, double lead)
        {
            return left >= Lead + MinRun && left <= lead + Burn.WarpMinRun;
        }

        /// <summary>Кадр ожидания; <c>true</c> - один раз, когда пора ускорять.</summary>
        /// <param name="warping">Ускорение ещё не кончилось: упакованный аппарат не вращается и не гнётся, покой считать рано.</param>
        /// <param name="physics">Игра ускорила бы физикой, а не упаковкой (в атмосфере): аппарат не замрёт.</param>
        /// <param name="left">Сколько секунд до начала разгона.</param>
        /// <param name="lead">За сколько секунд до начала кончалось первое ускорение.</param>
        /// <param name="onTarget">Ось смотрит на цель.</param>
        /// <param name="dt">Длина кадра, с.</param>
        public bool Step(bool warping, bool physics, double left, double lead, bool onTarget, double dt)
        {
            if (Over)
            {
                return false;
            }
            if (warping)
            {
                _calm.Disturb();
                return false;
            }
            if (physics || !Fits(left, lead))
            {
                Over = true;
                return false;
            }
            if (!onTarget)
            {
                _calm.Disturb();
                return false;
            }
            _calm.Step(dt);
            Over = _calm.Calm;
            return Over;
        }
    }
}
