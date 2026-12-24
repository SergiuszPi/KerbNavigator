using System;
using System.Collections.Generic;
using KerbNavigator.Domain;

namespace KerbNavigator.Checks
{
    /// <summary>Проверки окна оценки: когда спрашивать (<see cref="RatingPolicy"/>) и отправка в форму (<see cref="FeedbackPost"/>, <see cref="LogExcerpt"/>).</summary>
    internal static class RatingChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Rating");
            Console.WriteLine(new string('=', 70));

            const int O = RatingPolicy.Open;
            True("новичок на 4-м запуске: рано", !RatingPolicy.ShouldAsk(4, O, 0, 0));
            True("5-й запуск, ещё не спрашивали: спросить", RatingPolicy.ShouldAsk(5, O, 0, 0));
            True("после «Не сейчас» на 5-м: на 6-м не спрашивать", !RatingPolicy.ShouldAsk(6, O, 1, 5));
            True("после «Не сейчас» на 5-м: на 14-м ещё рано", !RatingPolicy.ShouldAsk(14, O, 1, 5));
            True("после «Не сейчас» на 5-м: на 15-м снова", RatingPolicy.ShouldAsk(15, O, 1, 5));
            True("после второго «Не сейчас» на 15-м: на 25-м в третий раз", RatingPolicy.ShouldAsk(25, O, 2, 15));
            True("три раза спрашивали: больше никогда", !RatingPolicy.ShouldAsk(500, O, 3, 50));
            True("оценка поставлена: не спрашивать", !RatingPolicy.ShouldAsk(100, RatingPolicy.Rated, 1, 10));
            True("«Больше не спрашивать»: не спрашивать", !RatingPolicy.ShouldAsk(100, RatingPolicy.Declined, 1, 10));
            True("обновление со старой версии без ключей: 40-й запуск, не спрашивали - спросить", RatingPolicy.ShouldAsk(40, O, 0, 0));

            Feedback();

            Console.WriteLine();
            Console.WriteLine("Зелёных: " + _passed + ", красных: " + _failed);
            return _failed == 0 ? 0 : 1;
        }

        private static void Feedback()
        {
            const string form = "https://docs.google.com/forms/d/e/ABC/viewform";
            const string post = "https://docs.google.com/forms/d/e/ABC/formResponse";
            Same("адрес приёма из адреса формы", FeedbackPost.Endpoint(form), post);
            Same("параметры адреса отбрасываются", FeedbackPost.Endpoint(form + "?usp=pp_url&hl=ru"), post);
            Same("форма не задана: пусто", FeedbackPost.Endpoint(""), "");
            Same("чужой сайт: пусто", FeedbackPost.Endpoint("https://example.com/viewform"), "");

            Same("тело запроса: кодирование, пустые поля пропущены",
                FeedbackPost.Body(new[]
                {
                    Field("entry.1", "a b&c=d+"), Field("entry.2", ""), Field("", "x"), Field("entry.3", "да\n"),
                }),
                "entry.1=a%20b%26c%3Dd%2B&entry.3=%D0%B4%D0%B0%0A");
            // «я» кодируется шестью знаками; 40 000 букв длиннее предела EscapeDataString.
            True("длинный текст не бросает и кодируется целиком",
                FeedbackPost.Body(new[] { Field("e", new string('я', 40000)) }).Length == 2 + 6 * 40000);
            True("эмодзи на границе куска не разрезается",
                FeedbackPost.Body(new[] { Field("e", new string('a', 15999) + "\U0001F680") }).EndsWith("%F0%9F%9A%80"));

            string[] log =
            {
                "[LOG 10:00:00.000] чужая строка",
                "[LOG 10:00:01.000] [KerbNavigator] загружен",
                "[EXC 10:00:02.000] NullReferenceException: boom",
                "\tKerbNavigator.Foo.Bar ()",
                "[LOG 10:00:03.000] снова чужая",
                "  чужое продолжение",
                "[ERR 10:00:04.000] [KerbNavigator] сбой",
                "[ERR 10:00:05.000] [KerbNavigator] сбой",
                "[ERR 10:00:06.000] [KerbNavigator] сбой",
                @"[LOG 10:00:07.000] [KerbNavigator] сохранены в C:\Users\Ivan Petrov\Desktop\a.zip",
            };
            Same("свои строки и исключения со стеком, повторы свёрнуты, имя скрыто",
                LogExcerpt.Build(log, "Ivan Petrov"),
                "[LOG 10:00:01.000] [KerbNavigator] загружен\n"
                + "[EXC 10:00:02.000] NullReferenceException: boom\n"
                + "\tKerbNavigator.Foo.Bar ()\n"
                + "[ERR 10:00:04.000] [KerbNavigator] сбой\n"
                + "(повторов: 2)\n"
                + @"[LOG 10:00:07.000] [KerbNavigator] сохранены в C:\Users\<user>\Desktop\a.zip");
            Same("длиннее предела: остаётся конец целыми строками",
                LogExcerpt.Build(new[] { "[KerbNavigator] первая", "[KerbNavigator] вторая" }, null, 30),
                "[KerbNavigator] вторая");
            Same("путь Linux и имя вне пути",
                LogExcerpt.Anonymize("/home/sergey/ksp; user=Sergey", "Sergey"), "/home/<user>/ksp; user=<user>");
            Same("короткое имя не вырезает куски слов", LogExcerpt.Anonymize("open pc", "pc"), "open pc");
        }

        private static KeyValuePair<string, string> Field(string key, string value)
        {
            return new KeyValuePair<string, string>(key, value);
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
