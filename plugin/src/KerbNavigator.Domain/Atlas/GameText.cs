namespace KerbNavigator.Domain.Atlas
{
    /// <summary>
    /// Текст из словаря игры - как его показывать.
    /// <para>
    /// Игра хранит в переводах грамматические пометки для своих склоняющих
    /// шаблонов: «Солнце^N», «северный полюс^m», «западные низины^pf» - род и
    /// число после «^». Свои окна игра пропускает через <c>Localizer.Format</c>,
    /// который пометку срезает; списки вроде
    /// <c>GetBiomeTagsLocalized</c> отдают её как есть, и в справочнике она
    /// стояла после каждого биома (замечено 2026-10-25).
    /// </para>
    /// </summary>
    public static class GameText
    {
        /// <summary>Без грамматической пометки: всё с первого «^», если перед ним есть текст.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            int marker = text.IndexOf('^');
            return marker > 0 ? text.Substring(0, marker).TrimEnd() : text;
        }
    }
}
