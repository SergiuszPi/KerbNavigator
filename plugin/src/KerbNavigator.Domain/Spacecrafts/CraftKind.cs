namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Вид аппарата - наш, а не игровой. У игры в <c>VesselType</c> семнадцать
    /// значений, и больше половины в списке не нужны: мусор, флаги, выброшенные
    /// детали, развёрнутая наука.
    /// <para>
    /// Всё ненужное отображается в <see cref="Other"/> ещё в мосте, и фильтр
    /// дальше имеет дело с коротким перечислением. Так решение «что показываем»
    /// принято в одном месте, а не повторяется проверками по коду.
    /// </para>
    /// </summary>
    public enum CraftKind
    {
        Probe,
        Relay,
        Ship,
        Plane,
        Station,
        Base,
        Rover,
        Lander,

        /// <summary>Кербал в открытом космосе или на поверхности.</summary>
        Eva,

        /// <summary>Астероид или комета. В списке только отслеживаемые.</summary>
        SpaceObject,

        /// <summary>Мусор, флаг, деталь, наземная наука - в списке не бывает.</summary>
        Other,
    }

    /// <summary>
    /// Что попадает в список. Два вида показываются по галочке, остальное -
    /// либо всегда, либо никогда.
    /// </summary>
    public sealed class FilterOptions
    {
        /// <summary>Кербалы в открытом космосе. По умолчанию показываются.</summary>
        public bool Eva = true;

        /// <summary>
        /// Астероиды и кометы. По умолчанию показываются, но мост обязан
        /// отдавать только отслеживаемые: подсказывать игроку про тела,
        /// которых он ещё не нашёл, - значит играть за него.
        /// </summary>
        public bool SpaceObjects = true;

        /// <summary>Скрытые игроком аппараты (глаз в строке). <c>null</c> - сохранение не загружено, скрытых нет.</summary>
        public VesselMarks Hidden;

        /// <summary>Переключатель «Показать скрытые аппараты». По умолчанию скрытых не видно.</summary>
        public bool ShowHidden;
    }

    public static class CraftFilter
    {
        /// <summary>
        /// Показывать ли аппарат такого вида. Управляемое и обитаемое - всегда;
        /// мусор, флаги и наземная наука - никогда, они и в <c>Other</c>.
        /// </summary>
        public static bool Shown(CraftKind kind, FilterOptions options)
        {
            switch (kind)
            {
                case CraftKind.Other:
                    return false;
                case CraftKind.Eva:
                    return options == null || options.Eva;
                case CraftKind.SpaceObject:
                    return options == null || options.SpaceObjects;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Показывать ли аппарат: по виду, а скрытый игроком - только при
        /// включённом «Показать скрытые аппараты».
        /// </summary>
        public static bool Shown(VesselRecord vessel, FilterOptions options)
        {
            if (!Shown(vessel.Kind, options))
            {
                return false;
            }
            return options == null || options.ShowHidden || options.Hidden == null
                   || !options.Hidden.Contains(vessel.Id);
        }
    }
}
