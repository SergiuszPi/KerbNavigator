using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using KerbNavigator.Domain.Diagnostics;
using KerbNavigator.PathFinder.Export;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Кнопка «Скачать логи» меню под шестерёнкой (2026-11-02): журналы одним архивом -
    /// чтобы прислать их автору плагина, не ища по папкам. В архиве <c>KSP.log</c>,
    /// <c>Player.log</c> со стеками исключений, <c>Player-prev.log</c> - прошлый запуск,
    /// единственный след после падения игры, - и журнал полётов плагина.
    /// <para>
    /// Архив собирается в фоне, игра не замирает: журналы бывают по сотне мегабайт. Готово
    /// - следующий кадр спрашивает, куда сохранить (<see cref="SaveDialog"/>); нельзя -
    /// открывает папку архива. Отказались от сохранения - архив удаляется: он никому
    /// не нужен, а копились бы.
    /// </para>
    /// </summary>
    internal sealed class LogDownload
    {
        private const string FolderName = "logs";

        private enum Stage
        {
            Idle,
            Packing,
            Packed,
        }

        private volatile Stage _stage = Stage.Idle;
        private volatile string _failure;
        private string _archive;

        /// <summary>Что написать под кнопкой; <c>null</c> - ничего.</summary>
        public string Status { get; private set; }

        /// <summary>Архив собирается: кнопка бледная.</summary>
        public bool Busy
        {
            get { return _stage != Stage.Idle; }
        }

        /// <summary>Нажата кнопка: начать сборку. Пути читает здесь - API игры из фонового потока звать нельзя.</summary>
        public void Start()
        {
            if (Busy)
            {
                return;
            }
            string folder = Path.GetFullPath(Path.Combine(BodyExport.Folder, FolderName));
            _archive = Path.Combine(folder, "KerbNavigator-logs-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".zip");
            List<KeyValuePair<string, string>> sources = Sources();
            string archive = _archive;

            _failure = null;
            _stage = Stage.Packing;
            Status = SettingsStrings.T("logsWorking");
            Debug.Log("[KerbNavigator] логи: собираю " + archive);
            var worker = new Thread(() => Pack(sources, folder, archive)) { IsBackground = true };
            worker.Start();
        }

        /// <summary>Каждый кадр: архив готов - отдать его. В главном потоке: и диалог, и открытие папки - отсюда.</summary>
        public void Update()
        {
            if (_stage != Stage.Packed)
            {
                return;
            }
            _stage = Stage.Idle;
            if (_failure != null)
            {
                Debug.LogError("[KerbNavigator] логи: " + _failure);
                Status = string.Format(SettingsStrings.T("logsFailed"), _failure);
                return;
            }

            try
            {
                Deliver();
            }
            catch (Exception e)
            {
                Debug.LogError("[KerbNavigator] логи: " + e);
                Status = string.Format(SettingsStrings.T("logsFailed"), e.Message);
            }
        }

        private void Deliver()
        {
            string chosen;
            string name = Path.GetFileName(_archive);
            switch (SaveDialog.Ask(SettingsStrings.T("logsDownload"), name, out chosen))
            {
                case SaveDialog.Answer.Chosen:
                    File.Copy(_archive, chosen, true);
                    File.Delete(_archive);
                    Status = string.Format(SettingsStrings.T("logsSaved"), chosen);
                    Debug.Log("[KerbNavigator] логи: сохранены в " + chosen);
                    break;

                case SaveDialog.Answer.Cancelled:
                    File.Delete(_archive);
                    Status = SettingsStrings.T("logsCancelled");
                    break;

                default:
                    Application.OpenURL("file:///" + Path.GetDirectoryName(_archive).Replace('\\', '/'));
                    Status = string.Format(SettingsStrings.T("logsFolder"), name);
                    Debug.Log("[KerbNavigator] логи: диалога нет, открыта папка " + _archive);
                    break;
            }
        }

        /// <summary>Что положить в архив: имя в нём и путь. Нет файла - пропустит сборка.</summary>
        private static List<KeyValuePair<string, string>> Sources()
        {
            var sources = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("KSP.log", Path.Combine(KSPUtil.ApplicationRootPath, "KSP.log")),
                new KeyValuePair<string, string>(MissionLog.FileName, MissionLog.Path),
            };
            string player = Application.consoleLogPath;
            if (!string.IsNullOrEmpty(player))
            {
                sources.Add(new KeyValuePair<string, string>("Player.log", player));
                string folder = Path.GetDirectoryName(player);
                if (folder != null)
                {
                    sources.Add(new KeyValuePair<string, string>("Player-prev.log", Path.Combine(folder, "Player-prev.log")));
                }
            }
            return sources;
        }

        /// <summary>Фоновый поток: только файлы, без API игры. Игра пишет в свои журналы и сейчас: их можно только читать вместе с ней.</summary>
        private void Pack(List<KeyValuePair<string, string>> sources, string folder, string archive)
        {
            try
            {
                Directory.CreateDirectory(folder);
                using (var output = new FileStream(archive, FileMode.Create, FileAccess.Write))
                {
                    var zip = new ZipWriter(output);
                    foreach (KeyValuePair<string, string> source in sources)
                    {
                        if (!File.Exists(source.Value))
                        {
                            continue;
                        }
                        using (var input = new FileStream(source.Value, FileMode.Open, FileAccess.Read,
                            FileShare.ReadWrite | FileShare.Delete))
                        {
                            zip.Add(source.Key, input, File.GetLastWriteTime(source.Value));
                        }
                    }
                    zip.Finish();
                }
            }
            catch (Exception e)
            {
                _failure = e.Message;
            }
            _stage = Stage.Packed;
        }
    }
}
