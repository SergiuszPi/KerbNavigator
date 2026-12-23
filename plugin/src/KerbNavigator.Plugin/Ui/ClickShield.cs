using UnityEngine;
using UnityEngine.UI;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Невидимая панель интерфейса игры ровно под окном (2026-12-23): щелчок по окну попадал в деталь за ним и открывал
    /// её меню. Замок ввода от этого не спасает: <c>Part.OnMouseDown</c> и <c>UIPartActionController</c> его не
    /// спрашивают, они смотрят только <c>EventSystem.IsPointerOverGameObject</c>, а окна IMGUI для неё не существует.
    /// Замок по-прежнему нужен: клавиши, камера и здания слушаются его.
    /// </summary>
    internal sealed class ClickShield : MonoBehaviour
    {
        private Canvas _canvas;
        private RectTransform _panel;
        private int _shownFrame;

        public static ClickShield Create(Transform owner)
        {
            var holder = new GameObject("KerbNavigatorClickShield");
            holder.transform.SetParent(owner, false);
            return holder.AddComponent<ClickShield>();
        }

        private void Awake()
        {
            // Поверх всего интерфейса игры, как и само окно. Обычный GraphicRaycaster, а не игровой: тот молчит, пока
            // стоит замок ввода, то есть именно тогда, когда курсор над окном.
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = short.MaxValue;
            gameObject.AddComponent<GraphicRaycaster>();

            var child = new GameObject("Panel");
            child.transform.SetParent(transform, false);
            child.AddComponent<Image>().color = Color.clear;
            _panel = child.GetComponent<RectTransform>();
            _panel.anchorMin = _panel.anchorMax = _panel.pivot = new Vector2(0f, 1f);
            _canvas.enabled = false;
        }

        /// <summary>Звать из OnGUI, пока окно на экране; <paramref name="window"/> - в координатах IMGUI.</summary>
        public void Cover(Rect window)
        {
            _shownFrame = Time.frameCount;
            _panel.anchoredPosition = new Vector2(window.x, -window.y);
            _panel.sizeDelta = window.size;
            _canvas.enabled = true;
        }

        // Окно прячется многими путями (крестик, F2, смена сцены). Панель гаснет сама, когда его перестали рисовать:
        // забытая, она съедала бы щелчки на пустом месте.
        private void Update()
        {
            if (_canvas.enabled && Time.frameCount - _shownFrame > 1)
            {
                _canvas.enabled = false;
            }
        }
    }
}
