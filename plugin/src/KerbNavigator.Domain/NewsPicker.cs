using System.Collections.Generic;

namespace KerbNavigator.Domain
{
    /// <summary>
    /// Какие версии показать в окне «Что нового» (2026-12-17). Номер версии - 10000*мажорная + 100*минорная + патч
    /// (0.8.1 - 801). Игрок, поставивший версию 1 и обновившийся сразу на 3, видит новости версий 2 и 3: раньше
    /// окно знало текст одной версии, и пропущенная терялась. Живёт в домене, чтобы проверяться без игры.
    /// </summary>
    public static class NewsPicker
    {
        /// <summary>
        /// Версии с новостями из <paramref name="versions"/> (по возрастанию), которые игрок не видел: новее
        /// <paramref name="seen"/> и не новее <paramref name="current"/>; по убыванию, новейшая первой. Без записи
        /// (<paramref name="seen"/> не больше 0: новая установка или ключа ещё не было) - только новейшая:
        /// историю с нуля показывать незачем.
        /// </summary>
        public static List<int> Pending(int[] versions, int seen, int current)
        {
            var found = new List<int>();
            for (int i = versions.Length - 1; i >= 0; i--)
            {
                int v = versions[i];
                if (v > current || v <= seen)
                {
                    continue;
                }
                found.Add(v);
                if (seen <= 0)
                {
                    break;
                }
            }
            return found;
        }
    }
}
