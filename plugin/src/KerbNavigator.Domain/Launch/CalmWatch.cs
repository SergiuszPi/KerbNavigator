using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Можно ли ускорять время: не слишком ли качается аппарат (2026-10-30). Большая
    /// станция дважды развалилась сразу после выхода из ускорения: в F3 -
    /// «нарушено соединение» между ЯРД «Нерв» и двутавровыми балками, затем
    /// «Нервы» бьются друг о друга, а перед этим станция раскачивалась и
    /// гнулась. Упаковка на ускорение замораживает аппарат как есть - и
    /// изогнутым, если он ещё качался после разворота; после распаковки
    /// изгиб распрямляется рывком.
    /// <para>
    /// До 2026-11-04 условие было «вращение и изгиб меньше 0,29°/с 5 с подряд». Это скорость, и мелкая дрожь держала
    /// её без конца: аппарат 2 минуты ждал покоя, хотя качался на доли градуса. Автор: «не надо ждать пока аппарат
    /// успокоится перед ускорением времени. Если колебания меньше 1 градуса - ускоряй». Теперь мерится размах
    /// (<see cref="SwingMeter"/>): <see cref="Hold"/> с ось и детали не выходят за рамку в <see cref="Limit"/>° - можно.
    /// </para>
    /// <para>
    /// Короткое окно может попасть на край медленного качания: связка там почти стоит и изогнута сильнее всего, а
    /// после конца разворота она чаще всего на краю и есть. Поэтому изгиб смотрят дольше, чем ось: шевельнулся больше
    /// <see cref="Stir"/>° - <see cref="FlexHold"/> с, вышел за предел - ещё и дольше, чем самая долгая рамка до выхода
    /// (<see cref="Stretch"/>). Период знать не нужно: рамка живёт дольше всего на краю качания, значит, рамка, что
    /// пережила край, уже не на краю. Ось так не ждёт: её шаг за предел - чаще всего конец разворота, а целый
    /// аппарат упаковка не изгибает, нос же и на краю остаётся в воротах 2° перед ускорением.
    /// </para>
    /// </summary>
    public sealed class CalmWatch
    {
        /// <summary>Размах меньше стольких градусов - можно ускорять.</summary>
        public const double Limit = 1.0;

        /// <summary>
        /// Столько секунд смотреть на размах, если изгиб почти не шевелится. Меньше нельзя: качание видно только за
        /// половину периода. Столько же автор выбрал для второго ускорения 2026-11-03.
        /// </summary>
        public const double Hold = 3.0;

        /// <summary>
        /// Изгиб шевельнулся больше стольких градусов - это может быть не дрожь, а кусок медленного качания, и
        /// <see cref="Hold"/> мало. За 3 с у края качания с периодом 10 с деталь уходит на 0,4 амплитуды: при размахе от
        /// 1,2° это уже больше порога.
        /// </summary>
        public const double Stir = 0.25;

        /// <summary>
        /// Столько секунд смотреть на изгиб, который шевелится, - как прежде ждали покоя. Здесь ошибка стоит дорого:
        /// связка замёрзнет изогнутой.
        /// </summary>
        public const double FlexHold = 5.0;

        /// <summary>
        /// Изгиб выходил за предел: смотреть во столько раз дольше, чем прожила самая долгая рамка. С запасом, потому
        /// что рамка до следующего края может прожить и чуть дольше прежней: у затухающего качания края всё ближе.
        /// </summary>
        public const double Stretch = 1.5;

        /// <summary>
        /// Столько секунд ждать, не успокоится ли, - дальше ускорять как есть:
        /// аппарат, который качается без конца, иначе ждал бы разгона часами
        /// при обычном ходе времени.
        /// </summary>
        public const double MaxWait = 120.0;

        /// <summary>
        /// За столько секунд показывать настоящий размах (<see cref="Swing"/>): рамка решения сбрасывается у предела и
        /// больше него не покажет, а автору и журналу нужно, сколько на самом деле.
        /// </summary>
        public const double ShowSpan = 10.0;

        /// <summary>Рамка решения: сбрасывается, когда вышла за предел.</summary>
        private readonly SwingMeter _box = new SwingMeter();

        /// <summary>Рамка показа: сбрасывается раз в <see cref="ShowSpan"/> с.</summary>
        private readonly SwingMeter _shown = new SwingMeter();

        private double _shownAge;
        private double _shownBefore;
        private double _axisQuiet;
        private double _bendQuiet;
        private double _bendLongest;
        private bool _stirred;
        private double _waited;

        /// <summary>Изгиб выходил за предел: аппарат и правда гнётся.</summary>
        public bool Flexed { get; private set; }

        /// <summary>Сколько секунд сейчас смотреть на изгиб.</summary>
        public double BendHold
        {
            get { return _stirred ? Math.Max(FlexHold, Stretch * _bendLongest) : Hold; }
        }

        /// <summary>Сколько секунд уже ждём.</summary>
        public double Waited
        {
            get { return _waited; }
        }

        /// <summary>Размах оси в рамке решения, °: с её последнего сброса.</summary>
        public double QuietAxis
        {
            get { return _box.Axis; }
        }

        /// <summary>Изгиб в рамке решения, °.</summary>
        public double QuietBend
        {
            get { return _box.Bend; }
        }

        /// <summary>
        /// Настоящий размах, °: что больше, ось или изгиб, за последние <see cref="ShowSpan"/>–2·<see cref="ShowSpan"/> с.
        /// Для окна и журнала, решает не он.
        /// </summary>
        public double Swing
        {
            get { return Math.Max(_shown.Range, _shownBefore); }
        }

        /// <summary>Размах в пределах нужное число секунд подряд.</summary>
        public bool Calm
        {
            get { return _axisQuiet >= Hold && _bendQuiet >= BendHold; }
        }

        /// <summary>Ждали дольше <see cref="MaxWait"/> и так и не дождались.</summary>
        public bool GaveUp
        {
            get { return !Calm && _waited >= MaxWait; }
        }

        /// <summary>Отсчёт оси до <see cref="Step"/> этого кадра (<see cref="SwingMeter.AddAxis"/>).</summary>
        public void AddAxis(Vec3 axis)
        {
            _box.AddAxis(axis);
            _shown.AddAxis(axis);
        }

        /// <summary>Отсчёт детали до <see cref="Step"/> этого кадра (<see cref="SwingMeter.AddPart"/>).</summary>
        public void AddPart(int index, double x, double y, double z, double w)
        {
            _box.AddPart(index, x, y, z, w);
            _shown.AddPart(index, x, y, z, w);
        }

        /// <summary>
        /// Шаг после отсчётов кадра, его длина, с. <c>true</c> - можно ускорять: размах в пределах или ждать дальше нет
        /// смысла. Рамка, вышедшая за предел, начинается заново: значит, ускорять можно через <see cref="Hold"/> с после
        /// того, как качание стихло, а не на следующей границе окна.
        /// </summary>
        public bool Step(double dt)
        {
            _waited += dt;

            _shownAge += dt;
            if (_shownAge >= ShowSpan)
            {
                _shownBefore = _shown.Range;
                _shown.Restart();
                _shownAge = 0.0;
            }

            if (_box.Axis < Limit)
            {
                _axisQuiet += dt;
            }
            else
            {
                _box.RestartAxis();
                _axisQuiet = 0.0;
            }

            _stirred = _stirred || _box.Bend >= Stir;
            if (_box.Bend < Limit)
            {
                _bendQuiet += dt;
            }
            else
            {
                _bendLongest = Math.Max(_bendLongest, _bendQuiet);
                _box.RestartBend();
                _bendQuiet = 0.0;
                Flexed = true;
            }
            return Calm || _waited >= MaxWait;
        }

        /// <summary>
        /// Аппарат ушёл с цели: окно считать заново, а прожданное время
        /// не сбрасывать - иначе раскачка, что сбивает его с цели, ждала бы без
        /// конца.
        /// </summary>
        public void Disturb()
        {
            _box.Restart();
            _axisQuiet = 0.0;
            _bendQuiet = 0.0;
        }

        /// <summary>Начать заново: аппарат снова развернулся к другой цели.</summary>
        public void Reset()
        {
            Disturb();
            _shown.Restart();
            _shownAge = 0.0;
            _shownBefore = 0.0;
            _bendLongest = 0.0;
            _stirred = false;
            _waited = 0.0;
            Flexed = false;
        }
    }
}
