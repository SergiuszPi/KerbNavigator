using System;
using System.Reflection;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Переключатели отладочных панелей мода «Игни» под «Включить отладку» (просьба автора, 2026-12-16). Ссылки на
    /// его сборку нет: класс <c>KerbIgni.IgniSettings</c> ищется по имени, без Игни строк в настройках нет.
    /// </summary>
    internal static class IgniDebug
    {
        /// <summary>Свойство у Игни и ключ подписи в <see cref="SettingsStrings"/>.</summary>
        public sealed class Toggle
        {
            public Toggle(PropertyInfo property, string label)
            {
                _property = property;
                Label = label;
            }

            private readonly PropertyInfo _property;

            public string Label { get; private set; }

            public bool On
            {
                get { return (bool)_property.GetValue(null, null); }
                set { _property.SetValue(null, value, null); }
            }
        }

        private static Toggle[] _toggles;

        public static Toggle[] Toggles
        {
            get { return _toggles ?? (_toggles = Find()); }
        }

        /// <summary>Отладку выключили: панели Игни гаснут вместе с ней.</summary>
        public static void TurnOff()
        {
            foreach (Toggle toggle in Toggles)
            {
                toggle.On = false;
            }
        }

        private static Toggle[] Find()
        {
            var found = new System.Collections.Generic.List<Toggle>();
            foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
            {
                Type settings = loaded.assembly.GetType("KerbIgni.IgniSettings");
                if (settings == null)
                {
                    continue;
                }
                Add(found, settings, "AtmoPanel", "igniAtmo");
                Add(found, settings, "SurfacePanel", "igniSurface");
                Add(found, settings, "VolcanoPanel", "igniVolcano");
                break;
            }
            return found.ToArray();
        }

        private static void Add(System.Collections.Generic.List<Toggle> found, Type settings, string name, string label)
        {
            PropertyInfo property = settings.GetProperty(name, BindingFlags.Public | BindingFlags.Static);
            if (property != null && property.PropertyType == typeof(bool) && property.CanWrite)
            {
                found.Add(new Toggle(property, label));
            }
        }
    }
}
