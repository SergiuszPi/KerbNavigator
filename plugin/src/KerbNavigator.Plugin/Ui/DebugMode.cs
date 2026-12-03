using System;
using System.IO;
using KerbNavigator.PathFinder.Export;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Настройка «Включить отладку» меню под шестерёнкой (2026-11-02): подробные
    /// строки в журнал игры: посекундная запись автопилотов и, с 2026-11-04, замер
    /// дрожания картинки в любом полёте (<see cref="Maneuvers.JitterProbe"/>). Общая для
    /// всех сохранений, поэтому в своём файле PluginData, а не в сценарии сохранения,
    /// как ближние туры: отлаживать приходится и новый старт, и чужое сохранение.
    /// </summary>
    internal static class DebugMode
    {
        private const string FileName = "settings.cfg";
        private const string Key = "debug";

        private static bool _loaded;
        private static bool _on;

        public static bool On
        {
            get
            {
                if (!_loaded)
                {
                    Load();
                }
                return _on;
            }
            set
            {
                _loaded = true;
                _on = value;
                Save();
            }
        }

        private static string SettingsPath
        {
            get { return Path.Combine(BodyExport.Folder, FileName); }
        }

        private static void Load()
        {
            _loaded = true;
            try
            {
                ConfigNode node = File.Exists(SettingsPath) ? ConfigNode.Load(SettingsPath) : null;
                bool value;
                _on = node != null && bool.TryParse(node.GetValue(Key), out value) && value;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] настройки не прочитаны: " + e.Message);
            }
        }

        private static void Save()
        {
            try
            {
                Directory.CreateDirectory(BodyExport.Folder);
                var node = new ConfigNode();
                node.AddValue(Key, _on);
                node.Save(SettingsPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] настройки не записаны: " + e.Message);
            }
        }
    }
}
