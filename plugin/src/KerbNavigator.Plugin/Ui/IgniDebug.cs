using System;
using System.Reflection;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Переключатели отладочных панелей мода «Игни» под «Включить отладку» (просьба автора, 2026-12-16). Ссылки на
    /// его сборку нет: класс <c>KerbIgni.IgniSettings</c> ищется по имени, без Игни строк в настройках нет. Строки
    /// показываются только при планете Игни в системе (<c>FlightGlobals.Bodies</c>, 2026-12-17).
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
        private static readonly Toggle[] None = new Toggle[0];

        public static Toggle[] Toggles
        {
            // Строки показываются, только когда планета Игни есть в системе: сборка без планеты (сломан Kopernicus
            // или конфиг) никому ничего не включает (2026-12-17). Тела появляются после загрузки сохранения, поэтому
            // список не запоминается пустым: в главном меню строк нет, в игре они есть.
            get { return IgniBodyExists() ? All : None; }
        }

        /// <summary>Отладку выключили: панели Игни гаснут вместе с ней.</summary>
        public static void TurnOff()
        {
            foreach (Toggle toggle in All)
            {
                toggle.On = false;
            }
        }

        /// <summary>Кнопка «телепортироваться к звездолёту» (2026-12-17): метод у Игни ищется по имени, активна в полёте на Игни.</summary>
        public static bool TeleportAvailable
        {
            get
            {
                MethodInfo method;
                PropertyInfo ready;
                return Teleport(out method, out ready) && (bool)ready.GetValue(null, null);
            }
        }

        public static void TeleportToRuins()
        {
            MethodInfo method;
            PropertyInfo ready;
            if (Teleport(out method, out ready))
            {
                method.Invoke(null, null);
            }
        }

        private static bool Teleport(out MethodInfo method, out PropertyInfo ready)
        {
            method = null;
            ready = null;
            if (!IgniBodyExists())
            {
                return false;
            }
            foreach (AssemblyLoader.LoadedAssembly loaded in AssemblyLoader.loadedAssemblies)
            {
                Type type = loaded.assembly.GetType("KerbIgni.RuinsTeleport");
                if (type == null)
                {
                    continue;
                }
                method = type.GetMethod("Teleport", BindingFlags.Public | BindingFlags.Static);
                ready = type.GetProperty("Available", BindingFlags.Public | BindingFlags.Static);
                return method != null && ready != null;
            }
            return false;
        }

        private static Toggle[] All
        {
            get { return _toggles ?? (_toggles = Find()); }
        }

        private static bool IgniBodyExists()
        {
            if (All.Length == 0)
            {
                return false;
            }
            // В цехе FlightGlobals может не быть, а панель деталей Игни нужна именно там (2026-12-22): тогда тела
            // берутся у PSystemManager, он живёт во всех сценах.
            var bodies = FlightGlobals.fetch != null ? FlightGlobals.Bodies
                : PSystemManager.Instance != null ? PSystemManager.Instance.localBodies : null;
            if (bodies == null)
            {
                return false;
            }
            foreach (CelestialBody body in bodies)
            {
                if (body != null && body.bodyName == "Igni")
                {
                    return true;
                }
            }
            return false;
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
                Add(found, settings, "CrystalPanel", "igniCrystal");
                Add(found, settings, "FountainPanel", "igniFountain");
                Add(found, settings, "PartsPanel", "igniParts");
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
