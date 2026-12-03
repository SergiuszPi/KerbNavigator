using System;
using System.Collections.Generic;
using System.IO;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Очистка сохранений текущей игры - все, кроме автосохранения, быстрого
    /// сохранения по F5 и пяти самых новых, после подтверждения с числом
    /// файлов и размером. Что удаляется, решает домен (<see cref="SaveSweep"/>);
    /// здесь - папка игры, диалог и удаление файлов.
    /// <para>
    /// Только папка текущей игры и только её верхний уровень: <c>Backup</c>
    /// (резервные копии самой игры), <c>Ships</c>, <c>Subassemblies</c> не
    /// трогаются. С сохранением удаляется его <c>.loadmeta</c> - без него оно
    /// бесполезно, а сам он без сохранения игре не нужен.
    /// </para>
    /// <para>
    /// Только в обычной игре - карьера, наука, песочница. Сценарии и обучение
    /// игра держит в общих папках <c>saves/scenarios</c> и <c>saves/training</c>
    /// со своими стоковыми файлами, и «лишними» они не бывают.
    /// </para>
    /// </summary>
    internal static class SaveCleanup
    {
        private const string Tag = "[KerbNavigator]";
        private const string DialogName = "KerbNavigatorSaves";
        private const string SaveExt = ".sfs";
        private const string MetaExt = ".loadmeta";

        /// <summary>Можно ли чистить сохранения этой игры: обычная игра с папкой сохранений.</summary>
        public static bool Available
        {
            get
            {
                Game game = HighLogic.CurrentGame;
                if (game == null || string.IsNullOrEmpty(HighLogic.SaveFolder))
                {
                    return false;
                }
                return game.Mode == Game.Modes.CAREER
                       || game.Mode == Game.Modes.SCIENCE_SANDBOX
                       || game.Mode == Game.Modes.SANDBOX;
            }
        }

        private static string Folder
        {
            get { return Path.Combine(Path.Combine(KSPUtil.ApplicationRootPath, "saves"), HighLogic.SaveFolder); }
        }

        /// <summary>
        /// План очистки по папке игры. Окно зовёт его не чаще раза в несколько
        /// секунд - это чтение каталога - и сразу после очистки.
        /// </summary>
        public static SavePlan Scan()
        {
            if (!Available)
            {
                return new SavePlan();
            }

            var saves = new List<SaveRecord>();
            try
            {
                var dir = new DirectoryInfo(Folder);
                if (dir.Exists)
                {
                    foreach (FileInfo file in dir.GetFiles("*" + SaveExt, SearchOption.TopDirectoryOnly))
                    {
                        string name = Path.GetFileNameWithoutExtension(file.Name);
                        var meta = new FileInfo(Path.Combine(dir.FullName, name + MetaExt));
                        saves.Add(new SaveRecord
                        {
                            Name = name,
                            Created = file.CreationTimeUtc,
                            Modified = file.LastWriteTimeUtc,
                            Bytes = file.Length + (meta.Exists ? meta.Length : 0L),
                        });
                    }
                }
            }
            catch (Exception e)
            {
                // Папку держит антивирус или облачная синхронизация - кнопка
                // просто погаснет, а не уронит окно.
                Debug.LogWarning(Tag + " папка сохранений не прочиталась: " + e.Message);
                saves.Clear();
            }
            return SaveSweep.Plan(saves, SaveSweep.KeepLatest);
        }

        /// <summary>
        /// Спрашивает подтверждение и по «Удалить» удаляет. Удаляются ровно те
        /// сохранения, что посчитаны для диалога. Возвращает диалог: окну он
        /// нужен, чтобы прятаться, пока диалог открыт.
        /// </summary>
        /// <param name="done">Вызывается после удаления: окну пора пересчитать кнопку.</param>
        public static PopupDialog Request(Action done)
        {
            SavePlan plan = Scan();
            if (plan.Delete.Count == 0)
            {
                return null;
            }

            string folder = Folder;
            var kept = new List<string>(plan.Keep.Count);
            foreach (SaveRecord s in plan.Keep)
            {
                kept.Add("«" + s.Name + "»");
            }

            string message = "«" + HighLogic.SaveFolder + "»\n\n"
                             + string.Format(Strings.T("savesText"), plan.Delete.Count, Size(plan.Bytes))
                             + "\n\n" + string.Format(Strings.T("savesKept"), string.Join(", ", kept.ToArray()));

            var dialog = new MultiOptionDialog(
                DialogName,
                message,
                Strings.T("savesTitle"),
                UISkinManager.defaultSkin,
                new DialogGUIButton(Strings.T("savesYes"), delegate
                {
                    Delete(folder, plan.Delete);
                    if (done != null)
                    {
                        done();
                    }
                }),
                new DialogGUIButton(Strings.T("savesNo"), delegate { }));

            return PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }

        /// <summary>«4,9 ГБ», «820 МБ» - в единицах языка окна.</summary>
        public static string Size(long bytes)
        {
            const double mb = 1024.0 * 1024.0;
            double size = bytes / mb;
            return size >= 1024.0
                ? string.Format(Strings.T("gb"), size / 1024.0)
                : string.Format(Strings.T("mb"), size);
        }

        private static void Delete(string folder, List<SaveRecord> saves)
        {
            int deleted = 0;
            foreach (SaveRecord s in saves)
            {
                // Защита ещё раз - на случай, если план когда-нибудь соберут
                // иначе: автосохранение и F5 не удаляются ни при каких условиях.
                if (SaveSweep.IsProtected(s.Name))
                {
                    continue;
                }

                try
                {
                    string save = Path.Combine(folder, s.Name + SaveExt);
                    string meta = Path.Combine(folder, s.Name + MetaExt);
                    if (File.Exists(save))
                    {
                        File.Delete(save);
                    }
                    if (File.Exists(meta))
                    {
                        File.Delete(meta);
                    }
                    deleted++;
                }
                catch (Exception e)
                {
                    // Один занятый файл не должен останавливать остальные.
                    Debug.LogWarning(Tag + " сохранение «" + s.Name + "» не удалилось: " + e.Message);
                }
            }

            Debug.Log(Tag + " очистка сохранений «" + HighLogic.SaveFolder + "»: удалено "
                      + deleted + " из " + saves.Count);
        }
    }
}
