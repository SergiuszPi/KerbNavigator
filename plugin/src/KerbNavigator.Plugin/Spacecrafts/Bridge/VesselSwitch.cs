namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Переход к аппарату (DEVELOPMENT.md §7): всегда сразу - и к соседнему, и
    /// к далёкому в полёте, и из центра управления и центра отслеживания.
    /// <para>
    /// Механика снята инспектором с тел методов самой игры, а не угадана по
    /// названиям. По названию напрашивался <c>SpaceTracking.GoToAndFocusVessel</c>,
    /// но он грузит сцену 8 - центр отслеживания - и только выделяет там судно.
    /// Лететь он не сажает.
    /// </para>
    /// <para>
    /// Подтверждения перед перезагрузкой полёта больше нет - убрано по просьбе
    /// 2026-10-22. Переход ничего не уничтожает: игра сохраняется, а текущий
    /// корабль остаётся там, где был, - спрашивать незачем. Подтверждение
    /// осталось только у уничтожения (<see cref="VesselTerminate"/>).
    /// </para>
    /// </summary>
    internal static class VesselSwitch
    {
        public static void Request(Vessel target)
        {
            if (target == null || !VesselScan.CanFly(target))
            {
                return;
            }

            if (!HighLogic.LoadedSceneIsFlight)
            {
                Fly(target);
                return;
            }

            if (target == FlightGlobals.ActiveVessel)
            {
                return;
            }

            // SetActiveVessel разбирает оба случая полёта сам: загруженное
            // судно переключает на месте, далёкое - сохраняет persistent и
            // перезагружает полёт через FlightDriver.StartAndFocusVessel.
            // Он же проверяет ClearToSave и владение и при отказе - в
            // атмосфере, на ходу, с работающим двигателем - пишет на экран
            // причину своими словами.
            FlightGlobals.SetActiveVessel(target);
        }

        /// <summary>
        /// Из центра управления и центра отслеживания - путь кнопки «Полёт»
        /// (<c>SpaceTracking.FlyVessel</c>): сохранить persistent и начать полёт
        /// с этим судном. Индекс - в живом списке судов, в том же порядке их
        /// пишет и сохранение.
        /// </summary>
        private static void Fly(Vessel target)
        {
            if (!VesselScan.Ready)
            {
                return;
            }

            int index = FlightGlobals.Vessels.IndexOf(target);
            if (index < 0)
            {
                return;
            }

            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            FlightDriver.StartAndFocusVessel("persistent", index);
        }
    }
}
