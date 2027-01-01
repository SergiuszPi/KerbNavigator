namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Ускорение к манёвру остановил будильник игры - ускорить ещё раз, когда он отзвонит (2027-01-02, решено автором:
    /// напоминание оставить). Подойдя к своему времени, «Будильник» сам отменяет ускорение, сбавляет кратность и ставит
    /// паузу (<c>AlarmClockScenario.HandleWarpActions</c>, сверено инспектором), а исполнитель прерванное первое
    /// ускорение не повторял (<see cref="LastWarpWatch"/>). Станция у Евы с «Напомнить», поставленной перед уходом на
    /// другой корабль: ускорение встало за 5 минут до разгона, и их пришлось крутить вручную.
    /// <para>
    /// Только будильник самого аппарата с паузой или остановкой ускорения: чужой зовёт к другому делу. Ускорение,
    /// прерванное вдали от будильника, - нажатие игрока, и его не повторяют.
    /// </para>
    /// </summary>
    public sealed class AlarmBreak
    {
        /// <summary>
        /// Ближе стольких секунд до будильника ускорение прерывает он. Кратность до 1× игра доводит за несколько секунд
        /// до него (2027-01-01: аппарат распакован за 3 с до паузы).
        /// </summary>
        public const double Near = 60.0;

        private readonly CalmWatch _calm = new CalmWatch();
        private double _alarm = double.NaN;

        /// <summary>Сюда идут отсчёты оси и деталей до <see cref="Step"/> этого кадра.</summary>
        public CalmWatch Calm
        {
            get { return _calm; }
        }

        /// <summary>Ускорение остановил будильник: ждём, когда он отзвонит и аппарат успокоится.</summary>
        public bool Pending { get; private set; }

        /// <summary>Начато новое ускорение или новое исполнение.</summary>
        public void Reset()
        {
            _alarm = double.NaN;
            Pending = false;
            _calm.Reset();
        }

        /// <summary>
        /// Кадр ускорения: <paramref name="alarmUt"/> - ближайший будильник на его пути, <c>NaN</c> - нет. Запоминается:
        /// отзвонивший будильник игра удаляет, а ускорение кончается для исполнителя и позже.
        /// </summary>
        public void See(double alarmUt)
        {
            if (!double.IsNaN(alarmUt) && (double.IsNaN(_alarm) || alarmUt < _alarm))
            {
                _alarm = alarmUt;
            }
        }

        /// <summary>
        /// Ускорение кончилось; <c>true</c> - не дойдя до цели и у будильника: ускорить ещё раз.
        /// </summary>
        /// <param name="now">UT.</param>
        /// <param name="left">Сколько секунд до начала разгона.</param>
        /// <param name="lead">За сколько секунд до начала кончалось ускорение.</param>
        public bool Ended(double now, double left, double lead)
        {
            Pending = !double.IsNaN(_alarm) && now >= _alarm - Near && left > lead + Burn.WarpMinRun;
            return Pending;
        }

        /// <summary>Кадр ожидания после будильника; <c>true</c> - один раз, когда пора ускорять снова.</summary>
        /// <param name="busy">Ускорять ещё нельзя: пауза, идёт другое ускорение, аппарат не на цели.</param>
        /// <param name="now">UT.</param>
        /// <param name="left">Сколько секунд до начала разгона.</param>
        /// <param name="lead">За сколько секунд до начала кончить.</param>
        /// <param name="dt">Длина кадра, с.</param>
        public bool Step(bool busy, double now, double left, double lead, double dt)
        {
            if (!Pending)
            {
                return false;
            }
            if (left <= lead + Burn.WarpMinRun)
            {
                // Паузу прокрутили вручную или начало подошло: ускорять нечего.
                Pending = false;
                return false;
            }
            // До самого будильника не начинать: он снял бы ускорение снова.
            if (busy || now < _alarm)
            {
                _calm.Disturb();
                return false;
            }
            if (!_calm.Step(dt))
            {
                return false;
            }
            Pending = false;
            return true;
        }
    }
}
