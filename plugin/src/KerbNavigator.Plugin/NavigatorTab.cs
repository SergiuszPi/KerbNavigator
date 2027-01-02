using KerbNavigator.Ui;

namespace KerbNavigator
{
    /// <summary>
    /// Вкладка окна KerbNavigator. Кнопкой на панели, самим окном, его заголовком,
    /// блокировкой ввода и заставкой загрузки ведает
    /// <see cref="KerbNavigatorLauncher"/>; вкладка рисует только своё содержимое.
    /// <para>
    /// Обе первые вкладки были отдельными плагинами со своими кнопками и
    /// окнами. Их код перенесён почти как был: то, что делал их
    /// <c>MonoBehaviour</c>, теперь вызывает хозяин окна - <see cref="Update"/>
    /// и <see cref="FixedUpdate"/> каждый кадр, видна вкладка или нет. Так
    /// фоновая работа не зависит от того, какая вкладка открыта: журнал
    /// посадок Kerb Path Finder ведётся и при открытом списке аппаратов, а
    /// значки центра отслеживания снимаются и при закрытом окне.
    /// </para>
    /// </summary>
    internal abstract class NavigatorTab
    {
        /// <summary>Окно, которому принадлежит вкладка. Ставит хозяин до первого вызова.</summary>
        public virtual KerbNavigatorLauncher Host { get; set; }

        /// <summary>Название на ярлыке. Английское на всех языках - так решено для всех вкладок.</summary>
        public abstract string Title { get; }

        /// <summary>
        /// Высота окна, которую хочет вкладка, - без полосы ярлыков, как была
        /// у её отдельного окна: заголовок, разделитель, содержимое. Полосу
        /// ярлыков и предел по экрану добавляет хозяин.
        /// </summary>
        public abstract float Height { get; }

        /// <summary>
        /// Есть ли ярлык в полосе: «Kerb Моды» появляется только с убранной кнопкой мода (2026-12-28). Меняется в Update.
        /// </summary>
        public virtual bool Listed
        {
            get { return true; }
        }

        /// <summary>Это она сама или та, что сейчас открыта внутри неё (<see cref="TabGroup"/>).</summary>
        public virtual bool Holds(NavigatorTab tab)
        {
            return tab == this;
        }

        /// <summary>Работает ли вкладка в этой сцене. Недоступная - бледный ярлык, открыть её нельзя.</summary>
        public virtual bool AvailableIn(GameScenes scene)
        {
            return true;
        }

        /// <summary>
        /// Открыт диалог игры, вызванный вкладкой. Пока он есть, окна нет
        /// вовсе: IMGUI рисуется поверх всего интерфейса игры и закрыло бы
        /// диалог собой.
        /// </summary>
        public virtual bool HidesWindow
        {
            get { return false; }
        }

        /// <summary>Есть ли у вкладки справка - тогда в заголовке окна кнопка «?».</summary>
        public virtual bool HasHelp
        {
            get { return false; }
        }

        public virtual bool HelpOpen { get; set; }

        /// <summary>
        /// Короткая строка в заголовке окна между названием и кнопками -
        /// видна при любой открытой вкладке. Только надпись: клик по ней
        /// таскает окно, как и по всему заголовку.
        /// <c>null</c> - строки нет. Как и всё остальное, меняется в Update.
        /// </summary>
        public virtual string HeaderNote
        {
            get { return null; }
        }

        /// <summary>
        /// Число принятых контрактов у того, о чём строка заголовка: за ней рисуется значок листа с этим числом
        /// (2027-01-02, просьба автора). <c>null</c> - значка нет.
        /// </summary>
        public virtual string HeaderNoteContracts
        {
            get { return null; }
        }

        /// <summary>Строка заголовка - зелёным: например, пусковое окно уже открыто.</summary>
        public virtual bool HeaderNoteLit
        {
            get { return false; }
        }

        /// <summary>
        /// В поле вкладки вводят число - хозяин отдаёт ей клавиатуру, где бы
        /// ни был курсор (2026-10-29, Kerb Maneuvers). Узнаёт вкладка в своей
        /// отрисовке - по имени поля под фокусом.
        /// </summary>
        public virtual bool Typing
        {
            get { return false; }
        }

        /// <summary>Вкладка на экране: окно открыто, выбрана она и не идёт загрузка.</summary>
        protected bool Shown
        {
            get { return Host != null && Host.IsShown(this); }
        }

        /// <summary>
        /// Запрос смены сцены - от него до конца заставки загрузки окна нет. Загрузка
        /// сохранения - тоже смена сцены, а аппарат в ней тот же по id: всё, что про прошлый
        /// полёт, забывать здесь (2026-11-03).
        /// </summary>
        public virtual void OnSceneChange(GameScenes scene)
        {
        }

        /// <summary>
        /// Вкладка появилась на экране: окно открыли
        /// (<paramref name="windowOpened"/>) или переключились на неё.
        /// </summary>
        public virtual void OnShow(bool windowOpened)
        {
        }

        /// <summary>Вкладка ушла с экрана: окно закрыли или открыли другую.</summary>
        public virtual void OnHide()
        {
        }

        /// <summary>Каждый кадр, при любом состоянии окна. Всё, что влияет на разметку, меняется здесь.</summary>
        public virtual void Update()
        {
        }

        public virtual void FixedUpdate()
        {
        }

        /// <summary>
        /// Содержимое под полосой ярлыков - внутри функции окна
        /// <c>GUILayout.Window</c>. Перетаскивание окна, заголовок и выбор
        /// языка - у хозяина.
        /// </summary>
        public abstract void Draw();

        /// <summary>
        /// Поверх игры, вне окна, - по экранным координатам, до окон: они ложатся сверху (2026-11-06, метки ровера на
        /// карте). Только у открытой вкладки и только пока окно на экране. Только читает состояние.
        /// </summary>
        public virtual void DrawOverlay()
        {
        }

        /// <summary>
        /// Вкладка просит компактное окно вместо основного (2026-11-03, Kerb Maneuvers:
        /// пока автопилот ведёт манёвр). Окно при этом считается открытым: и кнопка на
        /// панели, и всё, что вкладка делает при открытом окне, остаются как были.
        /// </summary>
        public virtual bool Compact
        {
            get { return false; }
        }

        /// <summary>Содержимое компактного окна - внутри функции его окна. Перетаскивание и место - у хозяина.</summary>
        public virtual void DrawCompact(float width, WindowStyles styles)
        {
        }
    }
}
