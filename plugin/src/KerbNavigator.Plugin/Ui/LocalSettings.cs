using System;
using System.Collections.Generic;
using System.IO;
using KerbNavigator.PathFinder.Export;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Личные настройки игрока, общие для всех сохранений: <c>GameData/KerbNavigator/PluginData/settings.cfg</c>.
    /// Раньше файл вёл один <see cref="DebugMode"/> и писал в него один ключ <c>debug</c>.
    /// 2026-12-04 в него же легла настройка <see cref="SupportLink"/>, и запись стала общей: иначе каждый из
    /// двоих, сохраняя свой ключ, стирал бы чужой. Значения - только «да/нет»; чего в файле нет, то выключено.
    /// </summary>
    internal static class LocalSettings
    {
        private const string FileName = "settings.cfg";

        private static readonly Dictionary<string, bool> Values = new Dictionary<string, bool>();
        private static bool _loaded;

        private static string SettingsPath
        {
            get { return Path.Combine(BodyExport.Folder, FileName); }
        }

        public static bool Get(string key)
        {
            if (!_loaded)
            {
                Load();
            }
            bool value;
            return Values.TryGetValue(key, out value) && value;
        }

        public static void Set(string key, bool value)
        {
            if (!_loaded)
            {
                Load();
            }
            Values[key] = value;
            Save();
        }

        private static void Load()
        {
            _loaded = true;
            try
            {
                ConfigNode node = File.Exists(SettingsPath) ? ConfigNode.Load(SettingsPath) : null;
                if (node == null)
                {
                    return;
                }
                for (int i = 0; i < node.values.Count; i++)
                {
                    bool value;
                    if (bool.TryParse(node.values[i].value, out value))
                    {
                        Values[node.values[i].name] = value;
                    }
                }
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
                foreach (KeyValuePair<string, bool> pair in Values)
                {
                    node.AddValue(pair.Key, pair.Value);
                }
                node.Save(SettingsPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] настройки не записаны: " + e.Message);
            }
        }
    }
}
