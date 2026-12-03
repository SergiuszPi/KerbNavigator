namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Кого останавливает «Остановить».</summary>
    public enum StopTarget
    {
        /// <summary>Манёвра нет: останавливать некого.</summary>
        None,

        /// <summary>Автопилот подвкладки.</summary>
        Pilot,

        /// <summary>Исполнитель узла: автопилот уже передал ему манёвр, как взлёт - скругление орбиты.</summary>
        Executor,
    }

    /// <summary>
    /// Кнопки подвкладки автопилота (2026-11-03, просьба автора: «надо добавить кнопку Остановить»): запуск и
    /// «Остановить» - две кнопки и два намерения. Прежде кнопка была одна и меняла подпись, а намерение у неё
    /// было одно, «нажата», и разбиралось в следующем кадре. Манёвр к тому времени мог кончиться сам - и
    /// «Остановить» начинала новый; а когда манёвр вёл уже не автопилот (скругление после взлёта), на кнопке
    /// снова был запуск, и остановить с подвкладки было нечем.
    /// <para>
    /// Нажатие живёт один разбор: иначе забытая «Остановить» остановила бы следующий манёвр, а забытый запуск
    /// начал бы новый, как только кончится этот.
    /// </para>
    /// </summary>
    public sealed class PilotButtons
    {
        private bool _start;
        private bool _stop;

        /// <summary>Нажата кнопка запуска. Зовёт отрисовка.</summary>
        public void PressStart()
        {
            _start = true;
        }

        /// <summary>Нажата «Остановить». Зовёт отрисовка.</summary>
        public void PressStop()
        {
            _stop = true;
        }

        /// <summary>
        /// Каждый кадр, раньше автопилота и при любом состоянии окна, как «Остановить» компактного окна: пора ли
        /// останавливать. Манёвр уже кончился - некого. Запуск, нажатый раньше и ещё не разобранный, отменяется:
        /// последней просили остановку.
        /// </summary>
        /// <param name="underway">Манёвр подвкладки идёт.</param>
        public bool TakeStop(bool underway)
        {
            bool pressed = _stop;
            _stop = false;
            if (pressed)
            {
                _start = false;
            }
            return pressed && underway;
        }

        /// <summary>Update вкладки, пока окно на экране: пора ли начинать. Манёвр уже идёт - не начинать.</summary>
        /// <param name="underway">Манёвр подвкладки идёт.</param>
        public bool TakeStart(bool underway)
        {
            bool pressed = _start;
            _start = false;
            return pressed && !underway;
        }

        /// <summary>Смена сцены: нажатия были про прежний аппарат.</summary>
        public void Forget()
        {
            _start = false;
            _stop = false;
        }

        /// <summary>
        /// Можно ли нажать запуск: манёвр не идёт и нет причины, почему нельзя. На ходу запуск бледный, но на месте:
        /// «Остановить» стоит рядом, а не на его месте, и поздний щелчок по ней не начнёт новый манёвр.
        /// </summary>
        /// <param name="underway">Манёвр подвкладки идёт.</param>
        /// <param name="hint">Почему кнопка бледна; <c>null</c> - причины нет.</param>
        public static bool CanStart(bool underway, string hint)
        {
            return !underway && hint == null;
        }

        /// <summary>
        /// Кого останавливать: автопилот работает - его; он передал манёвр исполнителю и тот ещё работает - исполнителя;
        /// иначе никого: узел, запущенный кнопкой на «Построить манёвр», - не манёвр этой подвкладки.
        /// </summary>
        /// <param name="pilot">Автопилот работает.</param>
        /// <param name="handed">Исполнитель работает над манёвром, который передал ему автопилот.</param>
        public static StopTarget Target(bool pilot, bool handed)
        {
            return pilot ? StopTarget.Pilot : handed ? StopTarget.Executor : StopTarget.None;
        }
    }
}
