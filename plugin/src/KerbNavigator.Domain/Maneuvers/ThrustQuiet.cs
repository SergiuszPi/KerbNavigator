namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Можно ли мерить сопротивление по ускорению игры (2026-12-08). Дюна, 20 т, тяга 125 кН: после каждой поправки
    /// тягой «замер к расчёту» прыгал - 0,968 → 1,101, 1,002 → 1,050, 1,007 → 1,060, - и следующая поправка через
    /// полсекунды гнала аппарат назад: пять разворотов за полторы минуты. Замер шёл, как только ручка тяги стала нулём,
    /// а двигатель ещё тянул, и <c>Vessel.perturbation</c> игры - среднее за несколько кадров - ещё помнил тягу: 6 м/с²
    /// против потока при сопротивлении 0,2. Теперь замер ждёт <see cref="Quiet"/> после последней тяги, а окно «устоялся»
    /// после неё начинается заново.
    /// </summary>
    public sealed class ThrustQuiet
    {
        /// <summary>Мерить не раньше стольких секунд после последней тяги.</summary>
        public const double Quiet = 1.0;

        /// <summary>Тяга меньше стольких кН - не тяга: 10 Н на 20 т - 0,0005 м/с², в сотни раз слабее сопротивления у замера.</summary>
        public const double Floor = 0.01;

        private double _since = double.PositiveInfinity;

        /// <summary>Тяга была в этом шаге или недавно - замер испорчен: окно «устоялся» начать заново.</summary>
        public bool Disturbed { get; private set; }

        /// <summary>
        /// Шаг физики: <paramref name="throttle"/> - своя ручка тяги, <paramref name="thrust"/> - тяга двигателей по игре (<c>finalThrust</c>, кН).
        /// <c>true</c> - мерить можно.
        /// </summary>
        public bool Step(double dt, double throttle, double thrust)
        {
            if (throttle > 0.01 || thrust > Floor)
            {
                _since = 0.0;
            }
            else
            {
                _since += dt;
            }
            Disturbed = _since < Quiet;
            return !Disturbed;
        }
    }
}
