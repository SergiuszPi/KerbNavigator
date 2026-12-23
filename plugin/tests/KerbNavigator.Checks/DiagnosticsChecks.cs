using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using KerbNavigator.Domain;
using KerbNavigator.Domain.Diagnostics;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки архива кнопки «Скачать логи»: то, что записал <see cref="ZipWriter"/>,
    /// читает <c>ZipArchive</c> из .NET - чужой распаковщик, а не зеркало записи.
    /// </summary>
    internal static class DiagnosticsChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Diagnostics");
            Console.WriteLine(new string('=', 70));

            // Известное значение CRC-32: «123456789» → CBF43926.
            True("CRC-32 по известному значению", ZipWriter.Crc(Encoding.ASCII.GetBytes("123456789")) == 0xCBF43926);

            // Журнал похож на настоящий: повторяющиеся строки, кириллица, CRLF.
            var log = new StringBuilder();
            for (int i = 0; i < 20000; i++)
            {
                log.Append("[LOG 14:10:31.702] [KerbNavigator] взлёт: t=").Append(i).Append(" h=1234 v=116\r\n");
            }
            byte[] large = Encoding.UTF8.GetBytes(log.ToString());
            byte[] small = Encoding.UTF8.GetBytes("utc;vessel\n");
            var modified = new DateTime(2026, 11, 2, 15, 43, 18);

            var archive = new MemoryStream();
            var zip = new ZipWriter(archive);
            zip.Add("KSP.log", new MemoryStream(large), modified);
            zip.Add("пусто.log", new MemoryStream(new byte[0]), modified);
            zip.Add("flight-log.csv", new MemoryStream(small), modified);
            zip.Finish();
            True(string.Format("журнал сжат: {0} байт вместо {1}", archive.Length, large.Length), archive.Length < large.Length / 5);

            archive.Position = 0;
            using (var read = new ZipArchive(archive, ZipArchiveMode.Read))
            {
                True("в архиве три файла", read.Entries.Count == 3);
                True("журнал распакован без потерь", Unpacked(read, "KSP.log").SequenceEqual(large));
                True("пустой файл распакован, имя в UTF-8", Unpacked(read, "пусто.log").Length == 0);
                True("короткий файл распакован без потерь", Unpacked(read, "flight-log.csv").SequenceEqual(small));
                DateTime stamp = read.GetEntry("KSP.log").LastWriteTime.DateTime;
                True(string.Format("время файла: {0:yyyy-MM-dd HH:mm:ss}", stamp), stamp == modified);
            }

            // Пустой архив - тоже архив.
            var none = new MemoryStream();
            new ZipWriter(none).Finish();
            none.Position = 0;
            using (var read = new ZipArchive(none, ZipArchiveMode.Read))
            {
                True("пустой архив читается", read.Entries.Count == 0);
            }

            Places();
            GameButtons();
            RecoveryButtonStuck();
            Repeats();
            CheatAmounts();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        /// <summary>Ошибка из Update идёт каждый кадр: в журнал - раз в минуту и с числом пропущенных.</summary>
        private static void Repeats()
        {
            var throttle = new LogThrottle();
            int written = 0, skipped, told = 0;
            // Три минуты по 60 кадров в секунду.
            for (int frame = 0; frame < 180 * 60; frame++)
            {
                if (throttle.Allow("вкладка", frame / 60.0, out skipped))
                {
                    written++;
                    told += skipped;
                }
            }
            True(string.Format("за три минуты ошибки каждый кадр - {0} записи", written), written == 3);
            True(string.Format("пропущенные посчитаны: {0}", told), told == 2 * 3599);
            True("другая ошибка пишется сразу", throttle.Allow("настройки", 1.0, out skipped) && skipped == 0);
        }

        /// <summary>Поля науки и денег в отладке (2026-12-23).</summary>
        private static void CheatAmounts()
        {
            double v;
            True("число: целое", CheatAmount.TryParse("250000", out v) && v == 250000);
            True("число: запятая и пробелы", CheatAmount.TryParse("1 234,5", out v) && v == 1234.5);
            True("число: ноль", CheatAmount.TryParse("0", out v) && v == 0);
            True("число: минус не принимается", !CheatAmount.TryParse("-5", out v));
            True("число: пусто и буквы не принимаются",
                !CheatAmount.TryParse("", out v) && !CheatAmount.TryParse("12a", out v) && !CheatAmount.TryParse("1e5", out v));
            True("число: два разделителя не принимаются", !CheatAmount.TryParse("1,234.5", out v));
            True("число: больше предела не принимается", !CheatAmount.TryParse("2000000000000", out v));
            True("число: показ без локали", CheatAmount.Format(1234.5) == "1234.5");
        }

        /// <summary>Место окон из настроек: экран 1920x1080, окно 340x200, поля 12, 68 справа, 54 сверху.</summary>
        private static void Places()
        {
            double x, y;
            Spot(WindowPlace.RightTop, out x, out y);
            True("место: справа сверху - x 1512, y 54", x == 1512.0 && y == 54.0);
            Spot(WindowPlace.RightMiddle, out x, out y);
            True("место: справа по центру - y (1080 - 200) / 2 = 440", x == 1512.0 && y == 440.0);
            Spot(WindowPlace.RightBottom, out x, out y);
            True("место: справа снизу - y 1080 - 200 - 12 = 868", x == 1512.0 && y == 868.0);
            Spot(WindowPlace.LeftTop, out x, out y);
            True("место: слева сверху - x 12", x == 12.0 && y == 54.0);
            Spot(WindowPlace.LeftMiddle, out x, out y);
            True("место: слева по центру", x == 12.0 && y == 440.0);
            Spot(WindowPlace.LeftBottom, out x, out y);
            True("место: слева снизу", x == 12.0 && y == 868.0);
            WindowPlaces.Spot(WindowPlace.RightBottom, 1024, 600, 640, 700, Fixed(), out x, out y);
            True("место: окно выше экрана - заголовок не уходит за верх", y == 0.0);
            True("место: в файле пусто (0) - справа сверху", WindowPlaces.From(0) == WindowPlace.RightTop);
            True("место: незнакомое число - справа сверху", WindowPlaces.From(17) == WindowPlace.RightTop);
        }

        private static ScreenMargins Fixed()
        {
            return new ScreenMargins { Left = 12, Right = 68, TopLeft = 54, TopRight = 54, BottomLeft = 12, BottomRight = 12 };
        }

        /// <summary>
        /// Окна не ложатся на кнопки игры (2026-12-10, снимок автора: справа окно закрывало колонку кнопок). Прямоугольники
        /// игры сняты со снимков всего экрана 1920x1080: x, y, ширина, высота. Масштаб интерфейса 1,2, кнопок - 1,09.
        /// </summary>
        private static void GameButtons()
        {
            var flight = new[]
            {
                new double[] { 1868, 0, 52, 890 },   // колонка кнопок справа
                new double[] { 0, 40, 178, 850 },    // ступени с полосками топлива
                new double[] { 0, 0, 462, 40 },      // часы и связь
                new double[] { 0, 895, 265, 185 },   // окно орбиты слева внизу
                new double[] { 728, 838, 57, 207 },  // кнопки SAS у навбола
                new double[] { 795, 840, 333, 240 }, // навбол
                new double[] { 735, 0, 377, 100 },   // высотомер
                new double[] { 1430, 897, 490, 183 }, // портреты
            };
            var editor = new[]
            {
                new double[] { 0, 0, 318, 1080 },     // список деталей
                new double[] { 0, 0, 1920, 35 },      // верхняя полоса
                new double[] { 1200, 1026, 720, 54 }, // панель кнопок снизу
                new double[] { 1858, 850, 62, 180 },  // ступени справа
            };
            var centre = new[]
            {
                new double[] { 1200, 1026, 720, 54 }, // панель кнопок снизу
                new double[] { 0, 1026, 330, 54 },    // деньги и наука
            };
            Clear("полёт", GameScreen.Flight, true, flight);
            Clear("ангар", GameScreen.Editor, false, editor);
            Clear("центр управления", GameScreen.Other, false, centre);
            ScreenMargins big = WindowPlaces.Margins(GameScreen.Flight, true, 2.0, 1.0, 1.0);
            True("место: отступы растут с масштабом интерфейса", big.Right == 96.0 && big.Left == 308.0);
        }

        private static void Clear(string where, GameScreen screen, bool column, double[][] buttons)
        {
            ScreenMargins margins = WindowPlaces.Margins(screen, column, 1.2, 1.09, 1.0);
            foreach (double[] size in new[] { new double[] { 622, 640 }, new double[] { 340, 200 } })
            {
                foreach (WindowPlace place in (WindowPlace[])Enum.GetValues(typeof(WindowPlace)))
                {
                    double x, y;
                    WindowPlaces.Spot(place, 1920, 1080, size[0], size[1], margins, out x, out y);
                    int covered = -1;
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        double[] b = buttons[i];
                        if (x < b[0] + b[2] && b[0] < x + size[0] && y < b[1] + b[3] && b[1] < y + size[1])
                        {
                            covered = i;
                        }
                    }
                    True(string.Format("место: {0}, {1}, окно {2:0}x{3:0} на ({4:0}, {5:0}) - кнопки свободны{6}", where, place,
                        size[0], size[1], x, y, covered < 0 ? string.Empty : ", закрыт прямоугольник " + covered), covered < 0);
                }
            }
        }

        private static void Spot(WindowPlace place, out double x, out double y)
        {
            WindowPlaces.Spot(place, 1920, 1080, 340, 200, Fixed(), out x, out y);
        }

        private static byte[] Unpacked(ZipArchive archive, string name)
        {
            ZipArchiveEntry entry = archive.GetEntry(name);
            if (entry == null)
            {
                return new byte[] { 0 };
            }
            using (Stream stream = entry.Open())
            {
                var copy = new MemoryStream();
                stream.CopyTo(copy);
                return copy.ToArray();
            }
        }

        /// <summary>Выкатка 2026-12-16 из журнала автора: на полосе, скорости нет, пауза снята, а state панели 0.</summary>
        private static void RecoveryButtonStuck()
        {
            True("кнопка «Вернуть»: на земле, state 0 - застряла", RecoveryButtonWatch.Stuck(true, false, 0.0, true, 0));
            True("кнопка «Вернуть»: открыта игрой - не трогаем", !RecoveryButtonWatch.Stuck(true, false, 0.0, true, 2));
            True("кнопка «Вернуть»: на паузе игра закрывает сама", !RecoveryButtonWatch.Stuck(true, true, 0.0, true, 0));
            True("кнопка «Вернуть»: катится 0,3 м/с - закрыта по делу", !RecoveryButtonWatch.Stuck(true, false, 0.3, true, 0));
            True("кнопка «Вернуть»: в полёте - закрыта по делу", !RecoveryButtonWatch.Stuck(false, false, 0.0, true, 1));
            True("кнопка «Вернуть»: запрещена миссией", !RecoveryButtonWatch.Stuck(true, false, 0.0, false, 0));

            var watch = new RecoveryButtonWatch();
            True("кнопка «Вернуть»: в первый миг ждём", !watch.Step(10.0, true) && !watch.Step(10.9, true));
            True("кнопка «Вернуть»: через 1 с запускаем заново", watch.Step(11.0, true));
            True("кнопка «Вернуть»: следующая попытка не сразу", !watch.Step(11.5, true) && watch.Step(12.0, true));
            True("кнопка «Вернуть»: отпустило - отсчёт сначала", !watch.Step(12.5, false) && !watch.Step(14.0, true));
        }

        private static void True(string title, bool condition)
        {
            if (condition)
            {
                _passed++;
                Console.WriteLine("  ✓ " + title);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + title + ": нет");
            }
        }
    }
}
