using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Оформление окна под стиль штатных окон KSP. Пришло из
    /// KerbSpaceCraftsFinder и служит рамке окна KerbNavigator (заголовок, вкладки,
    /// выбор языка), вкладкам Kerb Spacecrafts Finder, Kerb Atlas и Kerb Window Finder.
    /// У Kerb Path Finder свой набор - <c>KerbNavigator.PathFinder.Ui.WindowStyles</c>:
    /// цвета и размеры те же, а стили таблицы маршрута нужны только ему.
    /// <para>
    /// Скин игры (<c>HighLogic.Skin</c>) берётся за основу - из него шрифт и
    /// рамки. Фон делается сплошным: у скина он полупрозрачный, и сквозь него
    /// видно ангар или карту.
    /// </para>
    /// </summary>
    public sealed class WindowStyles
    {
        /// <summary>
        /// «Закрыть» - одного размера на всех вкладках (2026-12-23, просьба автора): эталон - кнопка Kerb Spacecrafts
        /// Finder, высотой со значки его подвала.
        /// </summary>
        public const float CloseWidth = 110f;
        public const float CloseHeight = 40f;

        // Цвета сняты с игровых окон.
        /// <summary>Заголовок окна и разделов.</summary>
        private static readonly Color Header = new Color(1f, 0.60f, 0.10f, 1f);

        /// <summary>Основной текст.</summary>
        private static readonly Color Body = new Color(0.95f, 0.95f, 0.95f, 1f);

        /// <summary>Подписи второго плана.</summary>
        private static readonly Color Muted = new Color(0.62f, 0.64f, 0.68f, 1f);

        /// <summary>Числа в подсказке - как значения Δv в KerbPathFinder.</summary>
        private static readonly Color Value = new Color(0.55f, 0.85f, 1f, 1f);

        /// <summary>
        /// Пусковое окно открыто - зелёным, как готовность в окнах игры. Им же -
        /// посещённые тела (2026-10-30): значки Kerb Atlas - космонавт, ровер,
        /// зонд (<see cref="VisitIcons"/>, до 2026-11-01 - галочка).
        /// </summary>
        internal static readonly Color Lit = new Color(0.45f, 0.88f, 0.45f, 1f);

        private static readonly Color Background = new Color(0.086f, 0.094f, 0.114f, 1f);
        private static readonly Color PanelBg = new Color(0.055f, 0.063f, 0.078f, 1f);
        private static readonly Color Line = new Color(0.30f, 0.32f, 0.36f, 1f);

        /// <summary>Подложка строки - как плашки в окне контрактов.</summary>
        private static readonly Color RowBg = new Color(0.16f, 0.17f, 0.20f, 1f);
        private static readonly Color RowSelected = new Color(0.22f, 0.34f, 0.46f, 1f);

        /// <summary>Подсказка темнее окна и с рамкой: должна читаться поверх списка.</summary>
        private static readonly Color TipBg = new Color(0.035f, 0.040f, 0.050f, 0.97f);
        private static readonly Color TipBorder = new Color(0.45f, 0.47f, 0.52f, 1f);

        // Размеры - как в KerbPathFinder: умолчания IMGUI мельче штатных окон.
        private const int TitleSize = 21;
        private const int HeaderSize = 19;
        private const int BodySize = 18;
        private const int SmallSize = 16;

        public GUIStyle Window { get; private set; }
        public GUIStyle WindowTitle { get; private set; }
        public GUIStyle Label { get; private set; }
        public GUIStyle MutedLabel { get; private set; }
        public GUIStyle WarningNote { get; private set; }
        public GUIStyle Panel { get; private set; }
        public GUIStyle Separator { get; private set; }
        public GUIStyle CloseButton { get; private set; }
        public GUIStyle CloseGlyph { get; private set; }

        /// <summary>Тело в колонке слева.</summary>
        public GUIStyle BodyItem { get; private set; }
        public GUIStyle BodyItemActive { get; private set; }

        /// <summary>Тело без аппаратов - в полёте, ради прицела (§16): вкладки у него нет.</summary>
        public GUIStyle BodyItemEmpty { get; private set; }

        /// <summary>Строка аппарата и выбранная строка.</summary>
        public GUIStyle Row { get; private set; }
        public GUIStyle RowActive { get; private set; }
        public GUIStyle ListLabel { get; private set; }

        public GUIStyle Button { get; private set; }
        public GUIStyle RowButton { get; private set; }

        /// <summary>Кнопка в ряду с «Закрыть»: той же высоты, иначе низ ряда неровный (2026-12-23, просьба автора).</summary>
        public GUIStyle FooterButton { get; private set; }

        /// <summary>Кнопка "?" вплотную к подписи: без полей, знак по центру.</summary>
        public GUIStyle InfoButton { get; private set; }

        /// <summary>Флажок скина с нашей подписью - как переключатели Kerb Path Finder.</summary>
        public GUIStyle Toggle { get; private set; }

        private GUIStyle _caption;

        /// <summary>
        /// Переключатель с названием, по которому тоже можно щёлкнуть (2026-12-09, автор прислал снимок компактного окна:
        /// «здесь не нажимаются по названию»). У <c>GUILayout.Toggle</c> с текстом место на экране выходит уже подписи:
        /// подпись рисуется за ним, а щелчок ловится только внутри. Ширину обычной надписи IMGUI считает верно, поэтому
        /// место берётся по ней плюс отступы переключателя. Длиннее <paramref name="maxWidth"/> - подпись переносится.
        /// </summary>
        public bool Check(bool on, string text, float maxWidth = float.MaxValue)
        {
            var content = new GUIContent(text);
            float width = Mathf.Ceil(Label.CalcSize(content).x + Toggle.padding.horizontal + Toggle.contentOffset.x);
            width = Mathf.Min(width, maxWidth);
            Rect rect = GUILayoutUtility.GetRect(width, Toggle.CalcHeight(content, width), Toggle,
                GUILayout.ExpandWidth(false));
            return GUI.Toggle(rect, on, content, Toggle);
        }

        /// <summary>
        /// Подпись в одной строке с переключателями: тот же стиль без кружка и то же место по высоте. Обычная надпись
        /// стояла выше их текста, и подгонка одних отступов не помогла (2026-12-10, два снимка автора).
        /// </summary>
        public void Caption(string text)
        {
            var content = new GUIContent(text);
            float width = Mathf.Ceil(Label.CalcSize(content).x + _caption.padding.horizontal);
            Rect rect = GUILayoutUtility.GetRect(width, Toggle.CalcHeight(content, width), _caption,
                GUILayout.ExpandWidth(false));
            GUI.Label(rect, content, _caption);
        }


        /// <summary>
        /// Вертикальная полоса прокрутки - скина, но с отступом слева.
        /// <para>
        /// IMGUI, когда полосе нужно место, сужает содержимое ровно на
        /// <c>fixedWidth + margin.left</c> её стиля. У скина отступ нулевой, и
        /// полоса ложилась вплотную к звёздочкам; свой отступ даёт зазор.
        /// </para>
        /// </summary>
        public GUIStyle VerticalScrollbar { get; private set; }

        /// <summary>
        /// Сколько ширины забирает у содержимого вертикальная полоса прокрутки:
        /// ровно то, на что IMGUI сужает прокручиваемое, - <c>fixedWidth + margin.left</c>.
        /// На столько окно шире и колонки тел шире (решено 2026-10-25): полоса не
        /// отнимает места у названий тел.
        /// </summary>
        public float ScrollbarWidth
        {
            get { return Mathf.Max(0f, VerticalScrollbar.fixedWidth) + VerticalScrollbar.margin.left; }
        }

        public GUIStyle TipBox { get; private set; }
        public GUIStyle TipLabel { get; private set; }
        public GUIStyle TipValue { get; private set; }

        /// <summary>Подсказка кнопки-значка: одна строка обычным цветом.</summary>
        public GUIStyle TipText { get; private set; }

        /// <summary>Подсказка в несколько строк: почему функция закрыта наукой и как её открыть.</summary>
        public GUIStyle TipParagraph { get; private set; }

        /// <summary>Первая строка подсказки аппарата - его название, жирным на всю ширину.</summary>
        public GUIStyle TipTitle { get; private set; }

        /// <summary>Ярлык вкладки под заголовком окна и ярлык открытой вкладки.</summary>
        public GUIStyle Tab { get; private set; }
        public GUIStyle TabActive { get; private set; }

        /// <summary>Пункт списка языков в заголовке.</summary>
        public GUIStyle ListItem { get; private set; }

        /// <summary>Заголовок раздела - оранжевый, как в игровых окнах.</summary>
        public GUIStyle SectionHeader { get; private set; }

        /// <summary>Абзац текста: единственный стиль с переносом строк.</summary>
        public GUIStyle Paragraph { get; private set; }

        /// <summary>Строка параметров тела: название второго плана, значение - цветом чисел.</summary>
        public GUIStyle FactLabel { get; private set; }
        public GUIStyle FactValue { get; private set; }

        /// <summary>Строка вкладки в заголовке окна - таймер пускового окна; открытое - зелёным.</summary>
        public GUIStyle TitleNote { get; private set; }
        public GUIStyle TitleNoteLit { get; private set; }

        /// <summary>Число в строке списка - цветом чисел; открытое окно - зелёным.</summary>
        public GUIStyle ListValue { get; private set; }
        public GUIStyle ListValueLit { get; private set; }

        /// <summary>Значения тарифа, на который запаса хватает.</summary>
        public GUIStyle ListValueStrong { get; private set; }
        public GUIStyle ListValueLitStrong { get; private set; }

        /// <summary>Название такого тарифа.</summary>
        public GUIStyle ListName { get; private set; }

        /// <summary>Подпись столбца таблицы.</summary>
        public GUIStyle ColumnHeader { get; private set; }

        /// <summary>Значение в строке заголовка раздела.</summary>
        public GUIStyle HeaderValue { get; private set; }

        /// <summary>Значение в таблице подробностей, когда окно открыто.</summary>
        public GUIStyle FactValueLit { get; private set; }

        /// <summary>Поле числа - у Kerb Maneuvers (2026-10-29): поле скина, шрифт окна, число справа.</summary>
        public GUIStyle TextField { get; private set; }

        /// <summary>
        /// Рамка поля под фокусом (2026-11-06): в пустом поле курсора ввода не видно до первой цифры,
        /// и щелчок по полю выглядел как ничего - автор решил, что поля «Ровера» не принимают ввод.
        /// Отдельным стилем поверх поля, а не фоном <see cref="TextField"/>: у фона скина свои края.
        /// </summary>
        public GUIStyle FieldFocus { get; private set; }

        public WindowStyles()
        {
            Texture2D solid = Solid(Background);
            Texture2D panel = Solid(PanelBg);
            Texture2D line = Solid(Line);
            Texture2D row = Solid(RowBg);
            Texture2D selected = Solid(RowSelected);

            // Шрифт берём из скина игры - тогда текст выглядит родным.
            Font font = HighLogic.Skin.font;

            Window = new GUIStyle(HighLogic.Skin.window);
            Window.normal.background = solid;
            Window.onNormal.background = solid;
            Window.font = font;
            // Заголовок рисуется вручную первой строкой содержимого, а окну
            // передаётся пустая строка: через стиль его положение управляется
            // плохо, contentOffset и padding взаимодействуют неочевидно.
            Window.padding = new RectOffset(14, 14, 12, 14);

            WindowTitle = new GUIStyle(HighLogic.Skin.label);
            WindowTitle.font = font;
            WindowTitle.fontSize = TitleSize;
            WindowTitle.fontStyle = FontStyle.Bold;
            WindowTitle.normal.textColor = Header;
            WindowTitle.alignment = TextAnchor.MiddleLeft;
            WindowTitle.padding = new RectOffset(2, 2, 0, 6);

            Label = new GUIStyle(HighLogic.Skin.label);
            Label.font = font;
            Label.fontSize = BodySize;
            Label.normal.textColor = Body;
            Label.wordWrap = false;
            // Длинное имя выбранного аппарата в подвале обрезается, а не
            // выталкивает кнопки за край окна.
            Label.clipping = TextClipping.Clip;
            Label.padding = new RectOffset(2, 2, 2, 2);

            MutedLabel = new GUIStyle(Label);
            MutedLabel.fontSize = SmallSize;
            MutedLabel.normal.textColor = Muted;
            MutedLabel.wordWrap = true;

            WarningNote = new GUIStyle(MutedLabel);
            WarningNote.normal.textColor = Header;

            Panel = new GUIStyle(HighLogic.Skin.box);
            Panel.normal.background = panel;
            Panel.padding = new RectOffset(6, 6, 6, 6);

            Separator = new GUIStyle();
            Separator.normal.background = line;
            Separator.margin = new RectOffset(0, 0, 6, 6);

            // Крестик рисуется отдельной надписью поверх пустой кнопки: у
            // кнопки из скина свои отступы, из-за которых глиф уезжал влево
            // вверх и не попадал в центр квадрата.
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

            // Тело в колонке - надпись, а не кнопка скина: у кнопки своя рамка,
            // и колонка превратилась бы в стопку кнопок. Выбранное - подложкой.
            BodyItem = new GUIStyle(HighLogic.Skin.label);
            BodyItem.font = font;
            BodyItem.fontSize = BodySize;
            BodyItem.normal.textColor = Body;
            BodyItem.hover.textColor = Value;
            BodyItem.alignment = TextAnchor.MiddleLeft;
            BodyItem.wordWrap = false;
            BodyItem.clipping = TextClipping.Clip;
            BodyItem.padding = new RectOffset(8, 4, 3, 3);
            BodyItem.margin = new RectOffset(0, 0, 1, 1);

            BodyItemActive = new GUIStyle(BodyItem);
            BodyItemActive.normal.background = selected;
            BodyItemActive.hover.background = selected;
            BodyItemActive.normal.textColor = Body;

            BodyItemEmpty = new GUIStyle(BodyItem);
            BodyItemEmpty.normal.textColor = Muted;
            BodyItemEmpty.hover.textColor = Muted;

            Row = new GUIStyle();
            Row.normal.background = row;
            Row.margin = new RectOffset(0, 0, 2, 0);
            Row.padding = new RectOffset(8, 6, 3, 3);

            RowActive = new GUIStyle(Row);
            RowActive.normal.background = selected;

            ListLabel = new GUIStyle(HighLogic.Skin.label);
            ListLabel.font = font;
            ListLabel.fontSize = BodySize;
            ListLabel.normal.textColor = Body;
            ListLabel.alignment = TextAnchor.MiddleLeft;
            ListLabel.wordWrap = false;
            ListLabel.clipping = TextClipping.Clip;
            ListLabel.padding = new RectOffset(0, 0, 0, 0);
            ListLabel.margin = new RectOffset(0, 0, 0, 0);

            Button = new GUIStyle(HighLogic.Skin.button);
            Button.font = font;
            Button.fontSize = BodySize;
            Button.padding = new RectOffset(12, 12, 5, 5);

            FooterButton = new GUIStyle(Button);
            FooterButton.fixedHeight = CloseHeight;

            // Ряд из пяти кнопок самолёта на всю ширину окна (2026-12-16): шрифт и поля меньше обычных, иначе не помещаются.
            RowButton = new GUIStyle(Button);
            RowButton.fontSize = SmallSize;
            RowButton.stretchWidth = true;
            RowButton.padding = new RectOffset(4, 4, 5, 5);

            InfoButton = new GUIStyle(Button);
            InfoButton.padding = new RectOffset(0, 0, 0, 0);
            InfoButton.alignment = TextAnchor.MiddleCenter;

            // Как у Kerb Path Finder: у скина переключатель узкий, подпись
            // сидит ниже кружка, - отступы и сдвиг подписи оттуда же.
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
            Toggle.contentOffset = new Vector2(7f, 0f);

            // Копия переключателя, а не надписи: высота, выравнивание и прочее от скина должны совпасть. Фоны (кружок)
            // убраны во всех состояниях.
            _caption = new GUIStyle(Toggle);
            var plain = new GUIStyleState { textColor = Body };
            _caption.normal = plain;
            _caption.hover = plain;
            _caption.active = plain;
            _caption.focused = plain;
            _caption.onNormal = plain;
            _caption.onHover = plain;
            _caption.onActive = plain;
            _caption.onFocused = plain;
            _caption.padding = new RectOffset(2, 2, Toggle.padding.top, Toggle.padding.bottom);
            _caption.margin = new RectOffset(0, 6, Toggle.margin.top, Toggle.margin.bottom);
            _caption.contentOffset = Vector2.zero;

            // Копия, а не свой стиль с нуля: имя стиля остаётся прежним, и
            // бегунок полосы IMGUI находит по нему тот же, что у скина.
            VerticalScrollbar = new GUIStyle(HighLogic.Skin.verticalScrollbar);
            RectOffset barMargin = VerticalScrollbar.margin;
            VerticalScrollbar.margin = new RectOffset(6, barMargin.right, barMargin.top, barMargin.bottom);

            TipBox = new GUIStyle();
            TipBox.normal.background = Framed(TipBg, TipBorder);
            // Рамка в один пиксель по краю текстуры 3×3: border растягивает
            // середину, а края оставляет как есть.
            TipBox.border = new RectOffset(1, 1, 1, 1);
            TipBox.padding = new RectOffset(10, 10, 8, 8);

            TipLabel = new GUIStyle(HighLogic.Skin.label);
            TipLabel.font = font;
            TipLabel.fontSize = SmallSize;
            TipLabel.normal.textColor = Muted;
            TipLabel.alignment = TextAnchor.MiddleLeft;
            TipLabel.wordWrap = false;
            TipLabel.padding = new RectOffset(0, 0, 0, 0);
            TipLabel.margin = new RectOffset(0, 0, 0, 0);

            TipValue = new GUIStyle(TipLabel);
            TipValue.normal.textColor = Value;

            TipText = new GUIStyle(TipLabel);
            TipText.normal.textColor = Body;

            TipTitle = new GUIStyle(TipText);
            TipTitle.fontStyle = FontStyle.Bold;

            TipParagraph = new GUIStyle(TipText);
            TipParagraph.alignment = TextAnchor.UpperLeft;
            TipParagraph.wordWrap = true;

            // Ярлыки - плашки, как строки списков, а не кнопки скина: три
            // кнопки со своими рамками под заголовком читались бы как действия,
            // а не как переключатель. Открытая - подложкой выбранной строки.
            Tab = new GUIStyle(HighLogic.Skin.label);
            Tab.font = font;
            Tab.fontSize = SmallSize;
            Tab.normal.background = row;
            Tab.hover.background = row;
            Tab.normal.textColor = Body;
            Tab.hover.textColor = Value;
            Tab.alignment = TextAnchor.MiddleCenter;
            Tab.wordWrap = false;
            Tab.clipping = TextClipping.Clip;
            Tab.padding = new RectOffset(6, 6, 4, 4);
            Tab.margin = new RectOffset(0, 0, 2, 2);

            TabActive = new GUIStyle(Tab);
            TabActive.normal.background = selected;
            TabActive.hover.background = selected;
            TabActive.hover.textColor = Body;
            TabActive.fontStyle = FontStyle.Bold;

            ListItem = new GUIStyle(HighLogic.Skin.label);
            ListItem.font = font;
            ListItem.fontSize = BodySize;
            ListItem.normal.textColor = Body;
            ListItem.alignment = TextAnchor.MiddleLeft;
            ListItem.padding = new RectOffset(10, 6, 0, 0);

            SectionHeader = new GUIStyle(HighLogic.Skin.label);
            SectionHeader.font = font;
            SectionHeader.normal.textColor = Header;
            SectionHeader.fontStyle = FontStyle.Bold;
            SectionHeader.fontSize = HeaderSize;
            SectionHeader.wordWrap = true;
            SectionHeader.padding = new RectOffset(2, 2, 2, 4);

            Paragraph = new GUIStyle(Label);
            Paragraph.wordWrap = true;
            Paragraph.clipping = TextClipping.Overflow;
            Paragraph.padding = new RectOffset(2, 4, 2, 8);

            // Оба столбца переносятся в свою ширину: русские названия вроде
            // «Ускорение свободного падения» длиннее столбца, а список биомов и
            // спутников длиннее строки - обрезанные, они бесполезны.
            FactLabel = new GUIStyle(TipLabel);
            FactLabel.alignment = TextAnchor.UpperLeft;
            FactLabel.wordWrap = true;
            FactLabel.padding = new RectOffset(2, 2, 1, 1);

            FactValue = new GUIStyle(FactLabel);
            FactValue.normal.textColor = Value;

            FactValueLit = new GUIStyle(FactLabel);
            FactValueLit.normal.textColor = Lit;

            // Таймер в заголовке - просто надпись: не нажимается и клик
            // пропускает, за неё окно таскается, как за весь заголовок.
            TitleNote = new GUIStyle(HighLogic.Skin.label);
            TitleNote.font = font;
            TitleNote.fontSize = BodySize;
            TitleNote.normal.textColor = Value;
            TitleNote.hover.textColor = Value;
            TitleNote.alignment = TextAnchor.MiddleCenter;
            TitleNote.wordWrap = false;
            TitleNote.clipping = TextClipping.Clip;
            TitleNote.padding = new RectOffset(0, 0, 0, 0);
            TitleNote.margin = new RectOffset(0, 0, 0, 0);

            TitleNoteLit = new GUIStyle(TitleNote);
            TitleNoteLit.normal.textColor = Lit;
            TitleNoteLit.hover.textColor = Lit;

            ListValue = new GUIStyle(ListLabel);
            ListValue.normal.textColor = Value;

            ListValueLit = new GUIStyle(ListLabel);
            ListValueLit.normal.textColor = Lit;

            // 2026-12-24, снимки автора: строки, куда запаса хватает, терялись среди блёклых, а подписи столбцов
            // мелким серым не читались.
            ListValueStrong = new GUIStyle(ListValue);
            ListValueStrong.fontStyle = FontStyle.Bold;

            ListValueLitStrong = new GUIStyle(ListValueLit);
            ListValueLitStrong.fontStyle = FontStyle.Bold;

            ListName = new GUIStyle(TipText);

            ColumnHeader = new GUIStyle(ListLabel);
            ColumnHeader.fontStyle = FontStyle.Bold;

            // Число в одной строке с заголовком раздела: шрифт и отступы заголовка, иначе оно стоит выше него.
            HeaderValue = new GUIStyle(SectionHeader);
            HeaderValue.normal.textColor = Value;
            HeaderValue.fontStyle = FontStyle.Normal;
            HeaderValue.wordWrap = false;
            HeaderValue.margin = new RectOffset(0, 0, SectionHeader.margin.top, SectionHeader.margin.bottom);
            HeaderValue.padding = new RectOffset(0, 0, SectionHeader.padding.top, SectionHeader.padding.bottom);

            TextField = new GUIStyle(HighLogic.Skin.textField);
            TextField.font = font;
            TextField.fontSize = BodySize;
            TextField.alignment = TextAnchor.MiddleRight;
            TextField.padding = new RectOffset(6, 6, 3, 3);

            // Цвет заголовков разделов: на тёмном поле заметна сразу.
            FieldFocus = new GUIStyle();
            FieldFocus.normal.background = Framed(Color.clear, Header);
            FieldFocus.border = new RectOffset(1, 1, 1, 1);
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

        /// <summary>Текстура 3×3: середина - заливка, край - рамка в пиксель.</summary>
        private static Texture2D Framed(Color fill, Color border)
        {
            var tex = new Texture2D(3, 3, TextureFormat.ARGB32, false);
            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    tex.SetPixel(x, y, x == 1 && y == 1 ? fill : border);
                }
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Texture2D Solid(Color color)
        {
            var tex = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;

            // БЕЗ ЭТОГО текстура уничтожается при смене сцены, и стили
            // остаются с пустыми фонами: окно становится прозрачным. Сам
            // плагин переживает переход через DontDestroyOnLoad, но созданные
            // им объекты Unity - нет. Проверено на KerbPathFinder.
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }
    }
}
