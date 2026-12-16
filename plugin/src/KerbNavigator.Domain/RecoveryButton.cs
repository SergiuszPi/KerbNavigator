namespace KerbNavigator.Domain
{
    /// <summary>
    /// Когда кнопка «Вернуть аппарат» у высотомера застряла закрытой (2026-12-16, замечание автора: вертолёт только
    /// выкатили на полосу, а кнопки нет). Игра открывает её сопрограммой панели, которая кончается, едва флаг «на земле»
    /// пропал хоть на кадр, а заново её запускает только смена положения аппарата. Мигнул флаг без смены положения -
    /// кнопка закрыта, пока не уберёшь опоры или не загрузишь сохранение.
    /// </summary>
    public sealed class RecoveryButtonWatch
    {
        /// <summary>Сколько ждём, прежде чем вмешаться, с: своей проверке игры хватает двух кадров.</summary>
        public const double Patience = 1.0;

        /// <summary>Быстрее этого по горизонтали игра кнопку не открывает сама, м/с.</summary>
        public const double Still = 0.3;

        /// <summary>Значение <c>state</c> панели высотомера, при котором возврат открыт.</summary>
        public const int Open = 2;

        private double _since = -1.0;

        /// <summary>Должна ли кнопка быть открыта по правилам самой игры, а она закрыта.</summary>
        public static bool Stuck(bool landedAtHome, bool paused, double horizontalSpeed, bool allowed, int state)
        {
            return landedAtHome && !paused && horizontalSpeed < Still && allowed && state != Open;
        }

        /// <summary>
        /// Пора ли запустить проверку игры заново: <paramref name="stuck"/> держится <see cref="Patience"/> секунд.
        /// Не помогло - следующая попытка не раньше чем ещё через столько же.
        /// </summary>
        public bool Step(double time, bool stuck)
        {
            if (!stuck)
            {
                _since = -1.0;
                return false;
            }
            if (_since < 0.0)
            {
                _since = time;
                return false;
            }
            if (time - _since < Patience)
            {
                return false;
            }
            _since = time;
            return true;
        }
    }
}
