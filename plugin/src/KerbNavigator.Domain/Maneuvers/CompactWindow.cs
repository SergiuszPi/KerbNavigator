namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Чей манёвр показывает компактное окно.</summary>
    public enum CompactOwner
    {
        /// <summary>Манёвра нет: на экране основное окно.</summary>
        None,

        /// <summary>Автопилот подвкладки, в том числе когда его узел выполняет исполнитель.</summary>
        Pilot,

        /// <summary>Исполнитель сам по себе: «Выполнить манёвр» на «Построить манёвр» и следующие узлы подряд.</summary>
        Executor,
    }

    /// <summary>
    /// Какое окно на экране, пока автопилот ведёт манёвр (2026-11-03, просьба автора):
    /// нажал «Сесть», «Взлёт» или «Выполнить» - основное окно скрывается, вместо него
    /// компактное, как у других автопилотов; манёвр кончился - компактного нет, основное снова на
    /// экране. Автопилот отказал при старте - манёвр не начался, основное окно остаётся,
    /// в нём причина.
    /// </summary>
    public sealed class CompactWindow
    {
        private bool _underway;

        /// <summary>Компактное окно вместо основного.</summary>
        public bool Shown { get; private set; }

        /// <summary>
        /// Каждый кадр: идёт ли манёвр. Компактным окно становится только в начале
        /// манёвра: развёрнутое на ходу так и остаётся до его конца.
        /// </summary>
        public void Update(bool underway)
        {
            if (!underway)
            {
                Shown = false;
            }
            else if (!_underway)
            {
                Shown = true;
            }
            _underway = underway;
        }

        /// <summary>«Развернуть»: основное окно, манёвр идёт дальше.</summary>
        public void Expand()
        {
            Shown = false;
        }

        /// <summary>«Свернуть»: снова компактное, если манёвр ещё идёт.</summary>
        public void Collapse()
        {
            Shown = _underway;
        }

        /// <summary>
        /// Чей манёвр идёт (2026-11-04, автор: «при выполнении этих маневров тоже надо показывать маленькое окно»).
        /// Прежде окно давал только автопилот, и узел, запущенный кнопкой, шёл при большом окне. Автопилот главнее:
        /// посадка, сближение и скругление после взлёта исполняют свои узлы тем же исполнителем, и их «Остановить»
        /// должна остановить автопилот, а не один узел.
        /// </summary>
        /// <param name="pilot">Идёт манёвр какой-то подвкладки автопилота.</param>
        /// <param name="executing">Исполнитель выполняет узел.</param>
        public static CompactOwner Owner(bool pilot, bool executing)
        {
            return pilot ? CompactOwner.Pilot : executing ? CompactOwner.Executor : CompactOwner.None;
        }

        /// <summary>
        /// Скругляет ли исполнитель орбиту после взлёта: взлёт для автора ещё идёт, хотя
        /// автопилот уже закончил. Начинается только в тот кадр, когда автопилот передал
        /// скругление: итог «передал» остаётся и потом, и узел, запущенный кнопкой уже
        /// после взлёта, иначе сошёл бы за скругление и показал бы компактное окно взлёта.
        /// </summary>
        /// <param name="rounding">Скруглял на прошлом кадре.</param>
        /// <param name="wasFlying">Автопилот взлёта работал на прошлом кадре.</param>
        /// <param name="flying">Автопилот взлёта работает.</param>
        /// <param name="handed">Итог автопилота: скругление передано исполнителю.</param>
        /// <param name="executing">Исполнитель выполняет узел.</param>
        public static bool Rounding(bool rounding, bool wasFlying, bool flying, bool handed, bool executing)
        {
            return !flying && executing && (rounding || (wasFlying && handed));
        }
    }
}
