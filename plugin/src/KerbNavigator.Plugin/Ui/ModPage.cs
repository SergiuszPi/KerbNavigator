using System;
using System.Reflection;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Страница настроек чужого мода в нашем окне: рисует её он сам, класс и методы ищутся по именам. Выделено из
    /// <see cref="IgniLink"/> 2026-12-23, когда «Детали» переехали из Игни в мод KerbRelic (<see cref="RelicLink"/>).
    /// </summary>
    internal sealed class ModPage
    {
        internal const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        internal const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private const string Tag = "[KerbNavigator]";

        /// <param name="note">Ключ надписи, когда страницы в этой сцене нет.</param>
        public ModPage(string type, string draw, string buttons, string note)
        {
            _type = type;
            _drawName = draw;
            _buttonsName = buttons;
            Note = note;
        }

        private readonly string _type;
        private readonly string _drawName;
        private readonly string _buttonsName;
        private PropertyInfo _instance;
        private PropertyInfo _ready;
        private MethodInfo _draw;
        private MonoBehaviour _drawFor;
        private Action _drawCall;
        private MethodInfo _buttons;
        private Action _buttonsCall;

        public readonly string Note;

        /// <summary>Страница упала и больше не рисуется до перезапуска игры.</summary>
        public bool Failed { get; private set; }

        public bool Bind(Assembly assembly)
        {
            Type type = assembly.GetType(_type);
            if (type == null)
            {
                return false;
            }
            _instance = type.GetProperty("Instance", Statics);
            _ready = type.GetProperty("Ready", Members);
            _draw = type.GetMethod(_drawName, Members, null, Type.EmptyTypes, null);
            // Необязательный: у прежней версии Игни кнопки рисует сама страница.
            _buttons = _buttonsName == null ? null : type.GetMethod(_buttonsName, Members, null, Type.EmptyTypes, null);
            return _instance != null && _ready != null && _draw != null;
        }

        /// <summary>Объект этой сцены; <c>null</c> - его нет или он ещё не готов.</summary>
        public MonoBehaviour Current()
        {
            var current = _instance.GetValue(null, null) as MonoBehaviour;
            return current != null && (bool)_ready.GetValue(current, null) ? current : null;
        }

        /// <summary>Рисует страницу скином её мода. <c>false</c> - в этой сцене её нет: на её месте нужна надпись.</summary>
        public bool Draw(ModSkin skin)
        {
            return Guarded(skin, false);
        }

        /// <summary>Есть ли у страницы кнопки для нижнего ряда.</summary>
        public bool HasButtons
        {
            get { return !Failed && _buttons != null; }
        }

        /// <summary>
        /// Кнопки страницы («Записать» и другие) в нижний ряд окна (2026-12-23). Звать внутри открытого горизонтального
        /// ряда.
        /// </summary>
        public void DrawButtons(ModSkin skin)
        {
            if (!Failed)
            {
                Guarded(skin, true);
            }
        }

        private bool Guarded(ModSkin skin, bool buttons)
        {
            GUISkin was = GUI.skin;
            try
            {
                MonoBehaviour current = Current();
                if (current == null)
                {
                    return false;
                }
                // Стиль мода создаётся до смены GUI.skin: его основа - обычный скин Unity.
                GUI.skin = skin.Get();
                Attach(current);
                Action call = buttons ? _buttonsCall : _drawCall;
                if (call != null)
                {
                    call();
                }
                return true;
            }
            catch (ExitGUIException)
            {
                throw;
            }
            catch (Exception e)
            {
                // Чужая страница не должна ронять окно: дальше на её месте надпись.
                Failed = true;
                Debug.LogError(Tag + " страница " + _type + "." + _drawName + " отключена: " + e);
                return true;
            }
            finally
            {
                GUI.skin = was;
            }
        }

        private void Attach(MonoBehaviour current)
        {
            // Делегат, а не Invoke: исключение приходит как есть, без обёртки. У каждой сцены объект свой.
            if (_drawFor != current)
            {
                _drawFor = current;
                _drawCall = (Action)Delegate.CreateDelegate(typeof(Action), current, _draw);
                _buttonsCall = _buttons != null ? (Action)Delegate.CreateDelegate(typeof(Action), current, _buttons) : null;
            }
        }
    }

    /// <summary>Стиль окна чужого мода: класс с полем <c>Skin</c> и свойством <c>Stale</c>.</summary>
    internal sealed class ModSkin
    {
        private Type _type;
        private FieldInfo _field;
        private PropertyInfo _stale;
        private object _skin;

        public bool Bind(Assembly assembly, string name)
        {
            _type = assembly.GetType(name);
            if (_type != null)
            {
                _field = _type.GetField("Skin", ModPage.Members);
                _stale = _type.GetProperty("Stale", ModPage.Members);
            }
            return _field != null && _stale != null;
        }

        /// <summary>Unity могла выгрузить текстуры при смене сцены - тогда стиль создаётся заново.</summary>
        public GUISkin Get()
        {
            if (_skin == null || (bool)_stale.GetValue(_skin, null))
            {
                _skin = Activator.CreateInstance(_type, true);
            }
            return (GUISkin)_field.GetValue(_skin);
        }
    }
}
