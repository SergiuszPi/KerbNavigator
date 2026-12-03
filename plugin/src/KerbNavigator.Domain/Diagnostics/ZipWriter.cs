using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace KerbNavigator.Domain.Diagnostics
{
    /// <summary>
    /// Zip-архив в поток - для кнопки «Скачать логи» (2026-11-02). Свой: <c>ZipArchive</c>
    /// в Managed игры нет, а <c>Ionic.Zip</c>, что лежит там для её миссий, отсюда не
    /// проверить, и об ошибке кнопка узнала бы только в игре. <c>DeflateStream</c> - из
    /// <c>System.dll</c>, в Mono игры он есть: на него ссылается и Kopernicus, который
    /// пишет <c>Logs-Kopernicus.zip</c>. Остальное - заголовки формата и CRC. Больше
    /// 4 ГБ журналов не бывает: Zip64 не нужен.
    /// </summary>
    public sealed class ZipWriter
    {
        private const int VersionNeeded = 20;

        /// <summary>Имена - в UTF-8: бит 11 флагов формата.</summary>
        private const int FlagUtf8 = 0x0800;

        private const int MethodStored = 0;
        private const int MethodDeflated = 8;

        private static readonly uint[] CrcTable = BuildCrcTable();

        private readonly Stream _output;
        private readonly List<Entry> _entries = new List<Entry>();
        private long _written;

        private sealed class Entry
        {
            public byte[] Name;
            public int Method;
            public int Time;
            public int Date;
            public uint Crc;
            public uint PackedSize;
            public uint Size;
            public uint Offset;
        }

        public ZipWriter(Stream output)
        {
            _output = output;
        }

        /// <summary>Добавить файл: читает <paramref name="content"/> до конца. Сжатое держит в памяти, пока пишет.</summary>
        public void Add(string name, Stream content, DateTime modified)
        {
            uint crc = 0xFFFFFFFF;
            long size = 0;
            var packed = new MemoryStream();
            var buffer = new byte[81920];
            using (var deflate = new DeflateStream(packed, CompressionMode.Compress, true))
            {
                int read;
                while ((read = content.Read(buffer, 0, buffer.Length)) > 0)
                {
                    crc = UpdateCrc(crc, buffer, read);
                    size += read;
                    deflate.Write(buffer, 0, read);
                }
            }

            // Пустой файл - без сжатия: нулевой поток сжатого не всякий распаковщик примет.
            var entry = new Entry
            {
                Name = Encoding.UTF8.GetBytes(name),
                Method = size > 0 ? MethodDeflated : MethodStored,
                Time = DosTime(modified),
                Date = DosDate(modified),
                Crc = ~crc,
                PackedSize = size > 0 ? (uint)packed.Length : 0u,
                Size = (uint)size,
                Offset = (uint)_written,
            };
            _entries.Add(entry);

            var header = new MemoryStream();
            using (var writer = new BinaryWriter(header, Encoding.UTF8, true))
            {
                writer.Write(0x04034B50u);
                writer.Write((ushort)VersionNeeded);
                WriteCommon(writer, entry);
                writer.Write((ushort)entry.Name.Length);
                writer.Write((ushort)0);
                writer.Write(entry.Name);
            }
            Emit(header);
            if (size > 0)
            {
                Emit(packed);
            }
        }

        /// <summary>Каталог архива и его конец. Без этого архив не откроется.</summary>
        public void Finish()
        {
            uint start = (uint)_written;
            var directory = new MemoryStream();
            using (var writer = new BinaryWriter(directory, Encoding.UTF8, true))
            {
                foreach (Entry entry in _entries)
                {
                    writer.Write(0x02014B50u);
                    writer.Write((ushort)VersionNeeded);
                    writer.Write((ushort)VersionNeeded);
                    WriteCommon(writer, entry);
                    writer.Write((ushort)entry.Name.Length);
                    writer.Write((ushort)0);
                    writer.Write((ushort)0);
                    writer.Write((ushort)0);
                    writer.Write((ushort)0);
                    writer.Write(0u);
                    writer.Write(entry.Offset);
                    writer.Write(entry.Name);
                }
                uint size = (uint)directory.Length;
                writer.Write(0x06054B50u);
                writer.Write((ushort)0);
                writer.Write((ushort)0);
                writer.Write((ushort)_entries.Count);
                writer.Write((ushort)_entries.Count);
                writer.Write(size);
                writer.Write(start);
                writer.Write((ushort)0);
            }
            Emit(directory);
            _output.Flush();
        }

        /// <summary>CRC-32 формата zip; вынесено ради проверки по известному значению.</summary>
        public static uint Crc(byte[] data)
        {
            return ~UpdateCrc(0xFFFFFFFF, data, data.Length);
        }

        private void Emit(MemoryStream part)
        {
            part.Position = 0;
            part.CopyTo(_output);
            _written += part.Length;
        }

        private static void WriteCommon(BinaryWriter writer, Entry entry)
        {
            writer.Write((ushort)FlagUtf8);
            writer.Write((ushort)entry.Method);
            writer.Write((ushort)entry.Time);
            writer.Write((ushort)entry.Date);
            writer.Write(entry.Crc);
            writer.Write(entry.PackedSize);
            writer.Write(entry.Size);
        }

        private static int DosTime(DateTime t)
        {
            return (t.Hour << 11) | (t.Minute << 5) | (t.Second / 2);
        }

        private static int DosDate(DateTime t)
        {
            return (Math.Max(0, t.Year - 1980) << 9) | (t.Month << 5) | t.Day;
        }

        private static uint UpdateCrc(uint crc, byte[] data, int count)
        {
            for (int i = 0; i < count; i++)
            {
                crc = CrcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            }
            return crc;
        }

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++)
                {
                    c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
                }
                table[n] = c;
            }
            return table;
        }
    }
}
