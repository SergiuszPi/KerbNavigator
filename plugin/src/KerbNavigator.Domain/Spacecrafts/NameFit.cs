using System;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>
    /// Название, обрезанное по ширине строки, с многоточием в конце
    /// (2026-10-27): без него обрезанное имя не отличить от короткого. IMGUI
    /// многоточия не ставит, только срезает текст по краю, - поэтому сами.
    /// <para>
    /// Ширину меряет вызывающий (в игре - стилем строки), здесь - только
    /// поиск самого длинного начала, которое с многоточием влезает.
    /// </para>
    /// </summary>
    public static class NameFit
    {
        /// <summary>Многоточие одним знаком: из той же «Общей пунктуации», что и тире, которое шрифт игры показывает.</summary>
        public const string Ellipsis = "…";

        /// <summary>
        /// <paramref name="text"/>, если влезает в <paramref name="width"/>;
        /// иначе самое длинное начало с многоточием. Пробел перед многоточием
        /// срезается, суррогатная пара не рвётся. Не влезает даже многоточие -
        /// оно одно: строка всё равно обрежется по краю.
        /// </summary>
        public static string Fit(string text, float width, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(text) || measure(text) <= width)
            {
                return text;
            }

            // Ширина начала растёт с длиной: ищем делением пополам самую
            // длинную годную длину - log₂ замеров вместо одного на знак.
            int fits = 0;
            int lo = 1;
            int hi = text.Length - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (measure(Cut(text, mid)) <= width)
                {
                    fits = mid;
                    lo = mid + 1;
                }
                else
                {
                    hi = mid - 1;
                }
            }
            return fits > 0 ? Cut(text, fits) : Ellipsis;
        }

        private static string Cut(string text, int length)
        {
            if (char.IsHighSurrogate(text[length - 1]))
            {
                length--;
            }
            return text.Substring(0, length).TrimEnd() + Ellipsis;
        }
    }
}
