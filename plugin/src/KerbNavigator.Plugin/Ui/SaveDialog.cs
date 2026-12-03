using System;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Диалог «Сохранить как» Windows (<c>comdlg32!GetSaveFileNameW</c>) для кнопки
    /// «Скачать логи» (2026-11-02): своего у Unity нет. Зовётся из главного потока, и
    /// игра на это время стоит - ракета не упадёт, пока выбирают папку. Не Windows, нет
    /// библиотеки или игра во весь экран монопольно, где диалог окажется за ней, а
    /// игра будет ждать, - <see cref="Answer.Unavailable"/>, и зовущий откроет папку.
    /// </summary>
    internal static class SaveDialog
    {
        public enum Answer
        {
            Chosen,
            Cancelled,
            Unavailable,
        }

        private const int PathLength = 4096;

        // Флаги OPENFILENAME. NOCHANGEDIR обязателен: иначе диалог сменит текущую папку
        // процесса, а игра открывает файлы и по относительным путям.
        private const int OverwritePrompt = 0x00000002;
        private const int HideReadOnly = 0x00000004;
        private const int NoChangeDir = 0x00000008;
        private const int PathMustExist = 0x00000800;
        private const int Explorer = 0x00080000;

        [StructLayout(LayoutKind.Sequential)]
        private struct OpenFileName
        {
            public int StructSize;
            public IntPtr Owner;
            public IntPtr Instance;
            public IntPtr Filter;
            public IntPtr CustomFilter;
            public int MaxCustomFilter;
            public int FilterIndex;
            public IntPtr File;
            public int MaxFile;
            public IntPtr FileTitle;
            public int MaxFileTitle;
            public IntPtr InitialDir;
            public IntPtr Title;
            public int Flags;
            public short FileOffset;
            public short FileExtension;
            public IntPtr DefaultExtension;
            public IntPtr CustomData;
            public IntPtr Hook;
            public IntPtr TemplateName;
            public IntPtr Reserved;
            public int ReservedInt;
            public int FlagsEx;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetSaveFileNameW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSaveFileName(ref OpenFileName dialog);

        [DllImport("comdlg32.dll")]
        private static extern uint CommDlgExtendedError();

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        /// <summary>Спросить, куда сохранить: <paramref name="path"/> - выбранный файл, только при <see cref="Answer.Chosen"/>.</summary>
        public static Answer Ask(string title, string fileName, out string path)
        {
            path = null;
            if (Application.platform != RuntimePlatform.WindowsPlayer
                || Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen)
            {
                return Answer.Unavailable;
            }
            try
            {
                return Show(title, fileName, out path);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] диалог сохранения не открылся: " + e.Message);
                return Answer.Unavailable;
            }
        }

        private static Answer Show(string title, string fileName, out string path)
        {
            path = null;
            IntPtr file = Marshal.AllocHGlobal(PathLength * 2);
            IntPtr filter = Marshal.StringToHGlobalUni("ZIP\0*.zip\0\0");
            IntPtr caption = Marshal.StringToHGlobalUni(title);
            IntPtr extension = Marshal.StringToHGlobalUni("zip");
            IntPtr folder = Marshal.StringToHGlobalUni(Downloads());
            try
            {
                char[] name = (fileName + "\0").ToCharArray();
                Marshal.Copy(name, 0, file, name.Length);

                var dialog = new OpenFileName
                {
                    StructSize = Marshal.SizeOf(typeof(OpenFileName)),
                    Owner = GetActiveWindow(),
                    Filter = filter,
                    FilterIndex = 1,
                    File = file,
                    MaxFile = PathLength,
                    InitialDir = folder,
                    Title = caption,
                    DefaultExtension = extension,
                    Flags = OverwritePrompt | HideReadOnly | NoChangeDir | PathMustExist | Explorer,
                };
                if (GetSaveFileName(ref dialog))
                {
                    path = Marshal.PtrToStringUni(file);
                    return Answer.Chosen;
                }

                // Ноль - отказ пользователя, остальное - диалог не смог.
                uint error = CommDlgExtendedError();
                if (error != 0)
                {
                    Debug.LogWarning("[KerbNavigator] диалог сохранения: ошибка " + error);
                    return Answer.Unavailable;
                }
                return Answer.Cancelled;
            }
            finally
            {
                Marshal.FreeHGlobal(file);
                Marshal.FreeHGlobal(filter);
                Marshal.FreeHGlobal(caption);
                Marshal.FreeHGlobal(extension);
                Marshal.FreeHGlobal(folder);
            }
        }

        /// <summary>Папка загрузок пользователя; нет такой - его папка, Windows разберётся.</summary>
        private static string Downloads()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string downloads = Path.Combine(home, "Downloads");
            return Directory.Exists(downloads) ? downloads : home;
        }
    }
}
