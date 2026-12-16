namespace KerbNavigator.Ui
{
    /// <summary>
    /// Настройка «Включить отладку» панели настроек (2026-11-02): подробные
    /// строки в журнал игры: посекундная запись автопилотов и, с 2026-11-04, замер
    /// дрожания картинки в любом полёте (<see cref="Maneuvers.JitterProbe"/>). Общая для
    /// всех сохранений, поэтому в своём файле PluginData (<see cref="LocalSettings"/>), а не в сценарии
    /// сохранения, как ближние туры: отлаживать приходится и новый старт, и чужое сохранение.
    /// </summary>
    internal static class DebugMode
    {
        private const string Key = "debug";

        public static bool On
        {
            get { return LocalSettings.Get(Key); }
            set
            {
                LocalSettings.Set(Key, value);
                if (!value)
                {
                    IgniDebug.TurnOff();
                }
            }
        }
    }
}
