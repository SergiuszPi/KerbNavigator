using System;
using KerbNavigator.Domain;

namespace KerbNavigator.Checks
{
    /// <summary>Проверки окна оценки: когда спрашивать (<see cref="RatingPolicy"/>) и адрес формы (<see cref="RatingForm"/>).</summary>
    internal static class RatingChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Rating");
            Console.WriteLine(new string('=', 70));

            const int O = RatingPolicy.Open;
            True("новичок на 9-м запуске: рано", !RatingPolicy.ShouldAsk(9, O, 0, 0));
            True("10-й запуск, ещё не спрашивали: спросить", RatingPolicy.ShouldAsk(10, O, 0, 0));
            True("после «Не сейчас» на 10-м: на 11-м не спрашивать", !RatingPolicy.ShouldAsk(11, O, 1, 10));
            True("после «Не сейчас» на 10-м: на 29-м ещё рано", !RatingPolicy.ShouldAsk(29, O, 1, 10));
            True("после «Не сейчас» на 10-м: на 30-м снова", RatingPolicy.ShouldAsk(30, O, 1, 10));
            True("после второго «Не сейчас» на 30-м: на 50-м в третий раз", RatingPolicy.ShouldAsk(50, O, 2, 30));
            True("три раза спрашивали: больше никогда", !RatingPolicy.ShouldAsk(500, O, 3, 50));
            True("оценка поставлена: не спрашивать", !RatingPolicy.ShouldAsk(100, RatingPolicy.Rated, 1, 10));
            True("«Больше не спрашивать»: не спрашивать", !RatingPolicy.ShouldAsk(100, RatingPolicy.Declined, 1, 10));
            True("обновление со старой версии без ключей: 40-й запуск, не спрашивали - спросить", RatingPolicy.ShouldAsk(40, O, 0, 0));

            const string form = "https://docs.google.com/forms/d/e/ABC/viewform";
            Same("адрес со звёздами и версией",
                RatingForm.Url(form, "entry.111", "entry.222", 4, "0.8.1"),
                form + "?usp=pp_url&entry.111=4&entry.222=0.8.1");
            Same("форма уже с параметрами: через &",
                RatingForm.Url(form + "?hl=ru", "entry.111", "entry.222", 5, "0.8.1"),
                form + "?hl=ru&usp=pp_url&entry.111=5&entry.222=0.8.1");
            Same("без оценки (кнопка в настройках): только версия",
                RatingForm.Url(form, "entry.111", "entry.222", 0, "0.8.1"),
                form + "?usp=pp_url&entry.222=0.8.1");
            Same("оценка выше пяти обрезается",
                RatingForm.Url(form, "entry.111", "entry.222", 9, "0.8.1"),
                form + "?usp=pp_url&entry.111=5&entry.222=0.8.1");
            Same("язык окна идёт в hl",
                RatingForm.Url(form, "entry.111", "entry.222", 4, "0.8.1", "zh-CN"),
                form + "?usp=pp_url&hl=zh-CN&entry.111=4&entry.222=0.8.1");
            Same("в адресе формы уже есть hl: свой не добавляется",
                RatingForm.Url(form + "?hl=de", "entry.111", "entry.222", 4, "0.8.1", "ru"),
                form + "?hl=de&usp=pp_url&entry.111=4&entry.222=0.8.1");
            Same("форма не задана: пустой адрес", RatingForm.Url("", "entry.111", "entry.222", 3, "0.8.1"), "");
            Same("пробел и плюс в версии кодируются",
                RatingForm.Url(form, "entry.111", "entry.222", 3, "0.8.1 +x"),
                form + "?usp=pp_url&entry.111=3&entry.222=0.8.1%20%2Bx");

            Console.WriteLine();
            Console.WriteLine("Зелёных: " + _passed + ", красных: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void True(string name, bool ok)
        {
            if (ok)
            {
                _passed++;
                Console.WriteLine("  ✓ " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + name);
            }
        }

        private static void Same(string name, string got, string expected)
        {
            True(got == expected ? name : name + ": получено «" + got + "»", got == expected);
        }
    }
}
