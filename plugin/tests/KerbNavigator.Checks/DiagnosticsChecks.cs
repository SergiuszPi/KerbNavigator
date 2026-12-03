using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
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

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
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
