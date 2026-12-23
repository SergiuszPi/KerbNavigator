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
    /// двоих, сохраняя свой ключ, стирал бы чужой. Значения - «да/нет», числа и слова; чего в файле нет, то выключено.
    /// </summary>
    internal static class LocalSettings
    {
        private const string FileName = "settings.cfg";

        private static readonly Dictionary<string, bool> Values = new Dictionary<string, bool>();
        // 2026-12-09: числа (сейчас один счётчик запусков игры для SupportLink). Отдельный словарь, чтобы
        // «да/нет» остались как были; в файле число отличается от bool тем, что не разбирается как true/false.
        private static readonly Dictionary<string, int> Numbers = new Dictionary<string, int>();
        // 2026-12-23: слова (сейчас один язык окна, ModLanguage). Сюда попадает всё, что не «да/нет» и не число.
        private static readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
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

        public static int GetInt(string key)
        {
            if (!_loaded)
            {
                Load();
            }
            int value;
            return Numbers.TryGetValue(key, out value) ? value : 0;
        }

        public static void SetInt(string key, int value)
        {
            if (!_loaded)
            {
                Load();
            }
            Numbers[key] = value;
            Save();
        }

        /// <summary>Слово из файла; <c>null</c> - такого ключа нет.</summary>
        public static string GetText(string key)
        {
            if (!_loaded)
            {
                Load();
            }
            string value;
            return Texts.TryGetValue(key, out value) ? value : null;
        }

        public static void SetText(string key, string value)
        {
            if (!_loaded)
            {
                Load();
            }
            Texts[key] = value;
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
                    int number;
                    if (bool.TryParse(node.values[i].value, out value))
                    {
                        Values[node.values[i].name] = value;
                    }
                    else if (int.TryParse(node.values[i].value, System.Globalization.NumberStyles.Integer,
                                 System.Globalization.CultureInfo.InvariantCulture, out number))
                    {
                        Numbers[node.values[i].name] = number;
                    }
                    else
                    {
                        Texts[node.values[i].name] = node.values[i].value;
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
                foreach (KeyValuePair<string, int> pair in Numbers)
                {
                    node.AddValue(pair.Key, pair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
                foreach (KeyValuePair<string, string> pair in Texts)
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
