using UnityEngine;

namespace KerbNavigator.PathFinder.Ui
{
    /// <summary>
    /// Оформление окна под стиль штатных окон KSP.
    /// <para>
    /// Скин игры (<c>HighLogic.Skin</c>) берётся за основу - из него шрифт и
    /// рамки. Меняются две вещи: фон делается сплошным (у скина он
    /// полупрозрачный, сквозь него виден ангар) и задаются цвета с размерами,
    /// как в игровых окнах: оранжевые заголовки, белый текст.
    /// </para>
    /// </summary>
    public sealed class WindowStyles
    {
        // Цвета сняты с игровых окон.
        /// <summary>Заголовок окна и разделов.</summary>
        private static readonly Color Header = new Color(1f, 0.60f, 0.10f, 1f);

        /// <summary>Основной текст.</summary>
        private static readonly Color Body = new Color(0.95f, 0.95f, 0.95f, 1f);

        /// <summary>Числа и значения Δv.</summary>
        private static readonly Color Value = new Color(0.55f, 0.85f, 1f, 1f);

        /// <summary>Предупреждения и пояснения - жёлтый, как в игре.</summary>
        private static readonly Color Warning = new Color(1f, 0.85f, 0.25f, 1f);

        /// <summary>
        /// Пройденный этап. Зелёный выбран не для красоты: строка остаётся в
        /// таблице, но в «Итого» больше не входит, и цвет - единственное, что
        /// объясняет это расхождение с первого взгляда.
        /// </summary>
        private static readonly Color Passed = new Color(0.42f, 0.82f, 0.42f, 1f);

        private static readonly Color Background = new Color(0.086f, 0.094f, 0.114f, 1f);
        private static readonly Color PanelBg = new Color(0.055f, 0.063f, 0.078f, 1f);
        private static readonly Color Line = new Color(0.30f, 0.32f, 0.36f, 1f);

        /// <summary>Подложка строки списка - как плашки в окне контрактов.</summary>
        private static readonly Color RowBg = new Color(0.16f, 0.17f, 0.20f, 1f);
        private static readonly Color RowSelected = new Color(0.22f, 0.34f, 0.46f, 1f);

        /// <summary>Строка таблицы этапов под курсором - видно, что по ней можно щёлкнуть.</summary>
        private static readonly Color StepHover = new Color(0.12f, 0.13f, 0.16f, 1f);
        private static readonly Color StepPickedHover = new Color(0.26f, 0.39f, 0.52f, 1f);

        // Размеры сняты с окна контрактов: там текст заметно крупнее, чем
        // умолчания IMGUI. Точно совпасть нельзя - штатный UI рисуется на
        // TextMeshPro, а моды через OnGUI получают шрифт из HighLogic.Skin.
        private const int TitleSize = 21;
        private const int HeaderSize = 19;
        private const int BodySize = 18;
        private const int SmallSize = 16;

        public GUIStyle Window { get; private set; }
        public GUIStyle WindowTitle { get; private set; }
        public GUIStyle Row { get; private set; }
        public GUIStyle RowActive { get; private set; }
        public GUIStyle StepRow { get; private set; }
        public GUIStyle StepPicked { get; private set; }
        public GUIStyle SectionHeader { get; private set; }
        public GUIStyle Label { get; private set; }
        public GUIStyle ValueLabel { get; private set; }
        public GUIStyle WarningLabel { get; private set; }
        public GUIStyle PassedLabel { get; private set; }
        public GUIStyle PassedNote { get; private set; }
        public GUIStyle OfferNote { get; private set; }
        public GUIStyle WarningNote { get; private set; }
        public GUIStyle WindowNote { get; private set; }
        public GUIStyle MutedLabel { get; private set; }
        public GUIStyle InfoButton { get; private set; }
        public GUIStyle Toggle { get; private set; }
        public GUIStyle Radio { get; private set; }
        public GUIStyle ListLabel { get; private set; }
        public GUIStyle CloseButton { get; private set; }
        public GUIStyle CloseGlyph { get; private set; }
        public GUIStyle Button { get; private set; }
        public GUIStyle Panel { get; private set; }
        public GUIStyle Separator { get; private set; }
        public GUIStyle Paragraph { get; private set; }
        public GUIStyle HintInline { get; private set; }
        public GUIStyle HintMark { get; private set; }
        public GUIStyle Tooltip { get; private set; }
        public GUIStyle ListItemButton { get; private set; }

        public WindowStyles()
        {
            Texture2D solid = Solid(Background);
            Texture2D panel = Solid(PanelBg);
            Texture2D line = Solid(Line);

            // Шрифт берём из скина игры - тогда текст выглядит родным.
            Font font = HighLogic.Skin.font;

            Window = new GUIStyle(HighLogic.Skin.window);
            Window.normal.background = solid;
            Window.onNormal.background = solid;
            Window.normal.textColor = Header;
            Window.onNormal.textColor = Header;
            Window.font = font;
            Window.fontSize = TitleSize;
            // Заголовок рисуется вручную первой строкой содержимого, а окну
            // передаётся пустая строка. Через стиль его положение управляется
            // плохо: contentOffset и padding взаимодействуют неочевидно, и
            // заголовок наезжал на первую строку.
            Window.padding = new RectOffset(14, 14, 12, 14);

            WindowTitle = new GUIStyle(HighLogic.Skin.label);
            WindowTitle.font = font;
            WindowTitle.fontSize = TitleSize;
            WindowTitle.fontStyle = FontStyle.Bold;
            WindowTitle.normal.textColor = Header;
            // В игровых окнах заголовок прижат влево, а не по центру.
            WindowTitle.alignment = TextAnchor.MiddleLeft;
            WindowTitle.padding = new RectOffset(2, 2, 0, 6);

            Panel = new GUIStyle(HighLogic.Skin.box);
            Panel.normal.background = panel;
            Panel.padding = new RectOffset(6, 6, 6, 6);

            Separator = new GUIStyle();
            Separator.normal.background = line;
            Separator.margin = new RectOffset(0, 0, 6, 6);

            SectionHeader = new GUIStyle(HighLogic.Skin.label);
            SectionHeader.font = font;
            SectionHeader.normal.textColor = Header;
            SectionHeader.fontStyle = FontStyle.Bold;
            SectionHeader.fontSize = HeaderSize;
            SectionHeader.padding = new RectOffset(2, 2, 2, 4);

            Label = new GUIStyle(HighLogic.Skin.label);
            Label.font = font;
            Label.normal.textColor = Body;
            Label.fontSize = BodySize;
            Label.wordWrap = false;
            Label.padding = new RectOffset(2, 2, 2, 2);

            ValueLabel = new GUIStyle(Label);
            ValueLabel.normal.textColor = Value;

            WarningLabel = new GUIStyle(Label);
            WarningLabel.normal.textColor = Warning;
            WarningLabel.fontSize = SmallSize;
            WarningLabel.wordWrap = true;

            PassedLabel = new GUIStyle(Label);
            PassedLabel.normal.textColor = Passed;

            // Время в строке тарифа. 2026-12-25, просьба автора: тарифы были зелёными и читались как пройденные этапы.
            OfferNote = new GUIStyle(Label);
            OfferNote.normal.textColor = new Color(0.62f, 0.64f, 0.68f, 1f);

            // Пометка «пройдено» - мельче строки, чтобы читалась как приписка
            // к манёвру, а не как ещё одна колонка таблицы.
            PassedNote = new GUIStyle(Label);
            PassedNote.normal.textColor = Passed;
            PassedNote.fontSize = SmallSize;

            // Приписка в конце строки этапа - без переноса: перенесённая выше строки таблицы.
            WarningNote = new GUIStyle(PassedNote);
            WarningNote.normal.textColor = Warning;

            // Подпись под таблицей: по какому окну запуска посчитан перелёт.
            // Мельче строк и без жёлтого - это справка, а не предупреждение.
            WindowNote = new GUIStyle(Label);
            WindowNote.fontSize = SmallSize;
            WindowNote.wordWrap = true;

            // Раскрытое по «?» - как в Kerb Maneuvers: мелко и приглушённо.
            MutedLabel = new GUIStyle(WindowNote);
            MutedLabel.normal.textColor = new Color(0.62f, 0.64f, 0.68f, 1f);

            // У скина игры переключатель узкий, и без явных отступов подписи
            // наезжают друг на друга.
            Toggle = new GUIStyle(HighLogic.Skin.toggle);
            Toggle.font = font;
            Toggle.normal.textColor = Body;
            Toggle.onNormal.textColor = Body;
            Toggle.hover.textColor = Value;
            Toggle.onHover.textColor = Value;
            Toggle.focused.textColor = Body;
            Toggle.onFocused.textColor = Value;
            Toggle.fontSize = BodySize;
            Toggle.padding = new RectOffset(26, 4, 3, 3);
            Toggle.margin = new RectOffset(0, 14, 3, 3);
            Toggle.alignment = TextAnchor.MiddleLeft;
            // Подпись у скина сидит ниже центра кружка. Разделять элементы
            // нельзя: у обрезанного стиля пропадает разница между включённым
            // и выключенным состоянием - кружок рисуется одинаково. Поэтому
            // текст поднимается смещением, а сам переключатель остаётся целым.
            Toggle.contentOffset = new Vector2(7f, 0f);

            // ВАЖНО: у стиля toggle поле normal.background - это графика
            // самого флажка, а не фон строки. Подставлять туда заливку нельзя:
            // она растягивается в прямоугольник вместо галочки. Поэтому
            // подложка выносится в обёртку Row, а сам переключатель остаётся
            // штатным.
            //
            // Кружок и подпись рисуются РАЗДЕЛЬНО: если отдать подпись самому
            // переключателю, её вертикаль задаётся его внутренними отступами
            // и не совпадает с центром кружка. Двумя элементами обе части
            // выравниваются по одной высоте строки.
            Radio = new GUIStyle(HighLogic.Skin.toggle);
            Radio.padding = new RectOffset(0, 0, 0, 0);
            Radio.margin = new RectOffset(0, 0, 0, 0);
            Radio.overflow = new RectOffset(0, 0, 0, 0);
            Radio.alignment = TextAnchor.MiddleLeft;
            Radio.fixedWidth = 0f;
            Radio.fixedHeight = 0f;

            ListLabel = new GUIStyle(HighLogic.Skin.label);
            ListLabel.font = font;
            ListLabel.fontSize = BodySize;
            ListLabel.normal.textColor = Body;
            ListLabel.alignment = TextAnchor.MiddleLeft;
            ListLabel.padding = new RectOffset(0, 0, 0, 0);
            ListLabel.margin = new RectOffset(0, 0, 0, 0);
            ListLabel.wordWrap = false;

            // Подложка строки - как плашки в окне контрактов.
            Row = new GUIStyle();
            Row.normal.background = Solid(RowBg);
            Row.margin = new RectOffset(0, 0, 2, 0);
            Row.padding = new RectOffset(6, 6, 4, 4);

            RowActive = new GUIStyle(Row);
            RowActive.normal.background = Solid(RowSelected);

            // Строка таблицы этапов: подсветка под курсором и выделение в
            // сумму. Без отступов и полей, в отличие от Row: высота строки
            // таблицы рассчитана заранее, и лишние пиксели вывели бы её за
            // отведённую область - появилась бы прокрутка.
            StepRow = new GUIStyle();
            StepRow.hover.background = Solid(StepHover);

            StepPicked = new GUIStyle();
            StepPicked.normal.background = Solid(RowSelected);
            StepPicked.hover.background = Solid(StepPickedHover);

            // Абзац справки: единственный стиль с переносом строк - в
            // остальных местах перенос ломает выравнивание колонок.
            Paragraph = new GUIStyle(Label);
            Paragraph.wordWrap = true;
            Paragraph.padding = new RectOffset(4, 4, 2, 8);

            // Подсказка в строку рядом с кнопкой: без переноса и по центру
            // высоты, иначе прижимается к верхнему краю соседнего элемента.
            HintInline = new GUIStyle(WarningLabel);
            HintInline.wordWrap = false;
            HintInline.alignment = TextAnchor.MiddleLeft;

            // Значок «?» у строки. Длинное пояснение под таблицей занимало три
            // строки и оттесняло числа вниз; теперь оно прячется сюда.
            HintMark = new GUIStyle(Label);
            HintMark.normal.textColor = Warning;
            HintMark.alignment = TextAnchor.MiddleCenter;

            // Всплывающая подсказка рисуется по абсолютным координатам поверх
            // всего: через раскладку её добавлять нельзя - GUI.tooltip
            // заполняется только на перерисовке, и проходы кадра разошлись бы.
            Tooltip = new GUIStyle(HighLogic.Skin.box);
            Tooltip.normal.background = panel;
            Tooltip.normal.textColor = Body;
            Tooltip.font = font;
            Tooltip.fontSize = SmallSize;
            Tooltip.wordWrap = true;
            Tooltip.alignment = TextAnchor.UpperLeft;
            Tooltip.padding = new RectOffset(8, 8, 6, 6);

            Button = new GUIStyle(HighLogic.Skin.button);
            Button.font = font;
            Button.fontSize = BodySize;
            Button.padding = new RectOffset(8, 8, 5, 5);

            // Крестик рисуется отдельной надписью поверх пустой кнопки:
            // у кнопки из скина свои отступы, из-за которых глиф уезжал
            // влево вверх и не попадал в центр квадрата.
            // Пункт выпадающего списка: без своей рамки, чтобы подсветка
            // выбранного была видна сквозь него.
            ListItemButton = new GUIStyle(HighLogic.Skin.label);
            ListItemButton.font = font;
            ListItemButton.fontSize = BodySize;
            ListItemButton.normal.textColor = Body;
            ListItemButton.hover.textColor = Value;
            ListItemButton.alignment = TextAnchor.MiddleLeft;
            ListItemButton.padding = new RectOffset(10, 6, 0, 0);

            InfoButton = new GUIStyle(Button);
            InfoButton.padding = new RectOffset(0, 0, 0, 0);
            InfoButton.alignment = TextAnchor.MiddleCenter;

            CloseButton = new GUIStyle(HighLogic.Skin.button);
            CloseButton.padding = new RectOffset(0, 0, 0, 0);
            CloseButton.margin = new RectOffset(0, 0, 0, 0);

            CloseGlyph = new GUIStyle(HighLogic.Skin.label);
            CloseGlyph.font = font;
            CloseGlyph.fontSize = 22;
            CloseGlyph.fontStyle = FontStyle.Bold;
            CloseGlyph.normal.textColor = Body;
            CloseGlyph.alignment = TextAnchor.MiddleCenter;
            CloseGlyph.padding = new RectOffset(0, 0, 0, 0);
            CloseGlyph.margin = new RectOffset(0, 0, 0, 0);
        }

        /// <summary>
        /// Текстуры пропали - стили надо пересобрать. Страховка на случай,
        /// если Unity всё же выгрузит их при переходе между сценами.
        /// </summary>
        public bool IsStale
        {
            get { return Window == null || Window.normal.background == null; }
        }

        /// <summary>Горизонтальная линия-разделитель между блоками.</summary>
        public void DrawSeparator()
        {
            GUILayout.Box(GUIContent.none, Separator,
                GUILayout.ExpandWidth(true), GUILayout.Height(1f));
        }

        private static Texture2D Solid(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;

            // БЕЗ ЭТОГО текстура уничтожается при смене сцены, и стили
            // остаются с пустыми фонами: окно становится прозрачным, подложки
            // строк и выделение пропадают. Сам плагин переживает переход через
            // DontDestroyOnLoad, но созданные им объекты Unity - нет.
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
