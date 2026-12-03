using KerbNavigator.Domain.Atlas;
using KerbNavigator.Spacecrafts.Bridge;

namespace KerbNavigator.Atlas
{
    /// <summary>
    /// Отметки «Посещено» у тел (2026-10-30): Kerb Atlas ставит и снимает их
    /// значками - космонавт, ровер, зонд (с 2026-11-01; до того - одной
    /// галочкой). До 2026-11-02 их показывал и Kerb Window Finder зелёным
    /// названием, автор попросил убрать. Хранит их модуль сохранения
    /// (<see cref="KerbSpaceCraftsFinderScenario.Visited"/>), у каждой игры
    /// свои.
    /// <para>
    /// Модуля нет в ангаре, хотя окно и Kerb Atlas там есть. Там отметки
    /// читаются из записи игры о модуле и пишутся в неё же
    /// (<see cref="KerbSpaceCraftsFinderScenario.Saved"/>). Сначала они в
    /// ангаре только показывались; 2026-11-01 автор попросил: «В ангаре тоже
    /// должно меняться».
    /// </para>
    /// <para>
    /// Правка записи доживает до файла: из ангара игра уходит, сохранив
    /// «persistent», - в космический центр и в главное меню
    /// (<c>EditorLogic.onExitConfirm</c>), на старт
    /// (<c>FlightDriver.StartWithNewLaunch</c>); смена VAB на SPH игру не
    /// перезагружает (<c>EditorDriver.SwitchEditor</c> → <c>initEditor</c>);
    /// меню паузы с загрузкой в ангаре нет - сверено инспектором. Поэтому
    /// игра здесь сама не сохраняется: это запись всего файла (у автора -
    /// около 18 МБ) на каждый клик. Без сохранения из ангара уходят только
    /// сценарии без продолжения (<c>SCENARIO_NON_RESUMABLE</c>), где не
    /// сохраняется ничего, и закрытие игры - а так пропадает несохранённое в
    /// любой сцене: отметка космического центра тоже попадает в файл лишь со
    /// следующим сохранением.
    /// </para>
    /// <para>
    /// Модуль в ангар не добавлен: с ним туда пришли бы избранное с
    /// вычисткой по списку судов и настройка туров, а фильтр туров в ангаре
    /// спит (DEVELOPMENT.md, §1).
    /// </para>
    /// </summary>
    internal static class Visited
    {
        /// <summary>Отметки из записи игры - для ангара - и узел, из которого они прочитаны.</summary>
        private static readonly VisitedBodies FromSave = new VisitedBodies();
        private static ConfigNode _readFrom;

        /// <summary>
        /// Отметку есть куда записать: модуль сохранения на месте - космический
        /// центр, полёт, центр отслеживания, - а в ангаре есть запись игры о нём.
        /// </summary>
        public static bool Editable
        {
            get { return KerbSpaceCraftsFinderScenario.Instance != null || EditorRecord() != null; }
        }

        /// <summary>
        /// Отметки для показа: модуля сцены, а без него - из записи игры. Не
        /// <c>null</c>. Запись перечитывается, только когда сменился её узел:
        /// игра заменяет запись целиком, когда сохраняет живой модуль, а
        /// правку в ангаре мы вносим и сюда, и в узел.
        /// </summary>
        public static VisitedBodies Marks
        {
            get
            {
                KerbSpaceCraftsFinderScenario scenario = KerbSpaceCraftsFinderScenario.Instance;
                if (scenario != null)
                {
                    return scenario.Visited;
                }

                ConfigNode saved = KerbSpaceCraftsFinderScenario.Saved();
                if (saved != _readFrom)
                {
                    KerbSpaceCraftsFinderScenario.ReadVisited(saved, FromSave);
                    _readFrom = saved;
                }
                return FromSave;
            }
        }

        /// <summary>
        /// Поставить или снять отметку одного вида: в модуле сцены, а в
        /// ангаре - в записи игры (2026-11-01). Ни того ни другого - ничего.
        /// </summary>
        public static void Toggle(string bodyId, Visit kind)
        {
            KerbSpaceCraftsFinderScenario scenario = KerbSpaceCraftsFinderScenario.Instance;
            if (scenario != null)
            {
                scenario.Visited.Toggle(bodyId, kind);
                return;
            }

            ConfigNode record = EditorRecord();
            if (record == null)
            {
                return;
            }
            VisitedBodies marks = Marks;
            marks.Toggle(bodyId, kind);
            KerbSpaceCraftsFinderScenario.WriteVisited(record, marks);
        }

        /// <summary>
        /// Значок этого вида у тела есть (<see cref="VisitedBodies.Applies"/>,
        /// 2026-11-02). Светило - тело без родителя, как у справочника;
        /// поверхность - есть рельеф (<c>pqsController</c>), как «поверхности
        /// нет» в его статье. Тела в игре нет - применимо всё: прятать нечего.
        /// </summary>
        public static bool Applies(string bodyId, Visit kind)
        {
            bool star, surface;
            return !Describe(bodyId, out star, out surface) || VisitedBodies.Applies(kind, star, surface);
        }

        private static bool Describe(string bodyId, out bool star, out bool surface)
        {
            star = false;
            surface = true;
            CelestialBody body = AtlasScan.Ready && !string.IsNullOrEmpty(bodyId)
                ? FlightGlobals.GetBodyByName(bodyId)
                : null;
            if (body == null)
            {
                return false;
            }
            CelestialBody parent = body.referenceBody;
            star = parent == null || parent == body;
            surface = body.pqsController != null;
            return true;
        }

        /// <summary>
        /// Запись игры, которую можно править, - только в ангаре. Между сценами
        /// и в главном меню модуля тоже нет, но там в <c>HighLogic.CurrentGame</c>
        /// может быть и уходящая игра: писать в неё незачем.
        /// </summary>
        private static ConfigNode EditorRecord()
        {
            return HighLogic.LoadedSceneIsEditor ? KerbSpaceCraftsFinderScenario.Saved() : null;
        }
    }
}
