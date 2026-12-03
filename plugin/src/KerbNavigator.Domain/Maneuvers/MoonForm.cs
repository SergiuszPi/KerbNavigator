using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что кнопка поставила у спутника: план, для какого аппарата и перелёта и с какого спутника.</summary>
    public sealed class MoonPlacement
    {
        public MoonDeparturePlan Plan;
        public Guid Vessel;
        public string Route;
        public string Moon;
    }

    /// <summary>О чём форма «Переход к другой планете» говорит у спутника (<see cref="MoonForm"/>).</summary>
    public enum MoonFormPhase
    {
        /// <summary>Плана нет: только строки окна.</summary>
        None,

        /// <summary>Узла плана нет: план от настоящей орбиты, то, что поставит кнопка.</summary>
        Fresh,

        /// <summary>Узел плана стоит: числа этого узла, заново не считаются.</summary>
        Placed,

        /// <summary>Первый из двух узлов выполнен, аппарат ещё в сфере спутника.</summary>
        FirstDone,

        /// <summary>Единственный узел выполнен, аппарат ещё в сфере спутника: плана больше нет, нажимать нечего.</summary>
        OneDone,

        /// <summary>Первый из двух выполнен, аппарат вышел из сферы: кнопка ставит разгон в перицентре.</summary>
        Second,
    }

    /// <summary>Что форма знает от игры, простыми типами. Заполняет <c>ManeuversTab.WatchMoon</c>.</summary>
    public sealed class MoonFormFacts
    {
        /// <summary>Ответ <c>ManeuverBuilder.Blocker</c>: ключ строки; <c>null</c> - строить можно.</summary>
        public string Blocker;

        /// <summary>Аппарат вокруг спутника планеты, от которой идёт окно (<see cref="MoonDeparture.Applies"/>).</summary>
        public bool AtMoon;

        /// <summary>Активный аппарат и его тело.</summary>
        public Guid Vessel;
        public string Body;

        /// <summary>Перелёт формы (ключ окна) и планета, от которой он идёт.</summary>
        public string Route;
        public string Planet;

        /// <summary>Окно найдено и ещё действует: без него нового плана нет.</summary>
        public bool WindowReady;

        /// <summary>«Откуда» формы - не планета окна, а её спутник.</summary>
        public bool FromMoon;

        /// <summary>Что поставила кнопка; <c>null</c> - ничего. Чей это план и какого перелёта, решает <see cref="MoonForm"/>.</summary>
        public MoonPlacement Placement;

        /// <summary>Узел этого плана стоит на активном аппарате: тот же момент и импульс.</summary>
        public bool NodeStands;

        public double Now;
    }

    /// <summary>Что показать в форме (<see cref="MoonForm.View"/>).</summary>
    public sealed class MoonFormView
    {
        public MoonFormPhase Phase;

        /// <summary>О каком плане речь; <c>null</c> - ни о каком.</summary>
        public MoonDeparturePlan Plan;

        /// <summary>Показать строки «Со спутника» и «Всего со спутника» этого плана.</summary>
        public bool Lines;

        /// <summary>Показать ещё и «Узел через»: узел впереди.</summary>
        public bool NodeIn;

        /// <summary>Почему «Построить узел» бледна, ключ строки; <c>null</c> - можно нажать.</summary>
        public string Blocker;

        /// <summary>Пометка под подробностями, ключ строки; <c>null</c> - нет.</summary>
        public string Note;

        /// <summary>Поставленный план больше ни о чём: забыть его.</summary>
        public bool Forget;
    }

    /// <summary>
    /// Форма «Переход к другой планете» у спутника: чьи числа и какая пометка (2026-11-04, снимок автора).
    /// Айк → Кербин, узел построен на 459 м/с, а форма показывала окно с низкой орбиты Дюны, «Всего 1 707», и
    /// «старт с тела Айк добавит выход с его орбиты». План считался только там, где можно строить, а с
    /// узлом нельзя, и план пропадал вместе с пометкой о нём. Выписаны все состояния, а не только это:
    /// у каждого свой ответ, какое «Построить узел» и что с планом.
    /// <list type="bullet">
    /// <item><b>Узлов нет, орбита замкнута.</b> План от настоящей орбиты: его поставит кнопка.</item>
    /// <item><b>Узел плана стоит</b>, в том числе в разгоне с уже незамкнутой орбитой. Числа этого узла, заново не
    /// считаются: иначе они разошлись бы с надписью «Узел построен», а момент уехал бы на оборот спутника.</item>
    /// <item><b>Чужой узел</b> (руками, после перезапуска игры; план в памяти не хранится между запусками).
    /// План от настоящей орбиты, узлы на него не влияют: это то, что кнопка поставит, когда их удалят.</item>
    /// <item><b>Первый из двух выполнен, аппарат в сфере спутника.</b> Тот же план без «Узел через»: второй поставит кнопка.</item>
    /// <item><b>Единственный выполнен, аппарат в сфере спутника.</b> Плана больше нет. Прежнее «нажмите ещё раз»
    /// было бы неправдой: выйдя из сферы, аппарат идёт по незамкнутой орбите планеты, и кнопка бледна.</item>
    /// <item><b>Незамкнутая орбита неизвестно отчего</b> (перезапуск, разгон руками). Ничего не обещаем.</item>
    /// <item><b>Вышел из сферы с первым из двух.</b> Разгон в перицентре. Его момент прошёл - кнопка всё равно
    /// от плана (следующий виток), а срок в пометке уже неверен, пометки нет.</item>
    /// <item><b>Узел снят, а аппарат на замкнутой орбите у спутника; другой спутник; вне системы; вышел из сферы
    /// раньше момента плана (улетел без него); прибытие плана прошло.</b> План забыт, иначе второе нажатие
    /// поставило бы узел к чужому прибытию.</item>
    /// </list>
    /// Другой аппарат или другой перелёт - план не их, но и не забыт: вернулись, а узел стоит - снова он.
    /// </summary>
    public static class MoonForm
    {
        public const string BuildNodes = "buildNodes";
        public const string BuildLeaving = "buildLeaving";
        public const string BuildLeavingOne = "buildLeavingOne";
        public const string BuildOrbit = "buildOrbit";
        public const string BuildWait = "buildWait";
        public const string BuildPlane = "buildPlane";
        public const string BuildFailed = "buildFailed";

        public const string NoteOne = "moonNoteOne";
        public const string NoteTwo = "moonNoteTwo";
        public const string NoteSecond = "moonSecondNote";
        public const string NoteEject = "ejectNote";

        /// <summary>
        /// Что сейчас, без расчёта плана: <see cref="MoonFormPhase.Fresh"/> - вкладке пора его посчитать
        /// (<c>RefreshMoon</c>), остальным он не нужен.
        /// </summary>
        public static MoonFormPhase PhaseOf(MoonFormFacts facts)
        {
            MoonFormPhase live = Live(facts);
            if (live != MoonFormPhase.None)
            {
                return live;
            }
            bool closed = facts.Blocker == null || facts.Blocker == BuildNodes;
            return facts.AtMoon && facts.WindowReady && closed ? MoonFormPhase.Fresh : MoonFormPhase.None;
        }

        /// <summary>
        /// Что показать. <paramref name="fresh"/> и <paramref name="trouble"/> - план от настоящей орбиты, важны
        /// только при <see cref="MoonFormPhase.Fresh"/>.
        /// </summary>
        public static MoonFormView View(MoonFormFacts facts, MoonDeparturePlan fresh, EjectionTrouble trouble)
        {
            MoonFormPhase phase = PhaseOf(facts);
            var view = new MoonFormView { Phase = phase };
            string blocker = facts.Blocker;
            switch (phase)
            {
                case MoonFormPhase.Fresh:
                    if (fresh != null)
                    {
                        view.Plan = fresh;
                        view.Lines = true;
                        view.NodeIn = true;
                    }
                    else
                    {
                        // Узлы важнее: пока они стоят, кнопка и так бледна, а измениться может и сам ответ.
                        view.Phase = MoonFormPhase.None;
                        blocker = facts.Blocker ?? (trouble == EjectionTrouble.Plane ? BuildPlane : BuildFailed);
                    }
                    break;
                case MoonFormPhase.Placed:
                    view.Plan = facts.Placement.Plan;
                    view.Lines = true;
                    view.NodeIn = view.Plan.BurnTime > facts.Now;
                    // Узел в разгоне, орбита уже незамкнута: выход из сферы ещё не повод обещать второе нажатие.
                    blocker = facts.Blocker == BuildLeaving ? BuildNodes : facts.Blocker;
                    break;
                case MoonFormPhase.FirstDone:
                    view.Plan = facts.Placement.Plan;
                    view.Lines = true;
                    break;
                case MoonFormPhase.OneDone:
                    blocker = BuildLeavingOne;
                    break;
                case MoonFormPhase.Second:
                    view.Plan = facts.Placement.Plan;
                    break;
                default:
                    blocker = facts.Blocker == BuildLeaving ? BuildOrbit : facts.Blocker;
                    break;
            }

            view.Blocker = facts.WindowReady ? blocker : BuildWait;
            view.Note = NoteFor(view, facts);
            view.Forget = Ours(facts) != null && Live(facts) == MoonFormPhase.None;
            return view;
        }

        private static string NoteFor(MoonFormView view, MoonFormFacts facts)
        {
            switch (view.Phase)
            {
                case MoonFormPhase.None:
                case MoonFormPhase.OneDone:
                    return facts.FromMoon ? NoteEject : null;
                case MoonFormPhase.Second:
                    return view.Blocker == null && view.Plan.SecondTime > facts.Now ? NoteSecond : null;
                default:
                    return view.Plan.TwoNodes ? NoteTwo : NoteOne;
            }
        }

        /// <summary>Поставленный план, если он про этот аппарат и этот перелёт.</summary>
        private static MoonPlacement Ours(MoonFormFacts facts)
        {
            MoonPlacement placed = facts.Placement;
            return placed != null && placed.Vessel == facts.Vessel && placed.Route == facts.Route ? placed : null;
        }

        /// <summary>Что с поставленным планом; <see cref="MoonFormPhase.None"/> - его нет или он больше ни о чём.</summary>
        private static MoonFormPhase Live(MoonFormFacts facts)
        {
            MoonPlacement placed = Ours(facts);
            if (placed == null)
            {
                return MoonFormPhase.None;
            }
            MoonDeparturePlan plan = placed.Plan;
            if (facts.AtMoon)
            {
                if (facts.Body != placed.Moon)
                {
                    return MoonFormPhase.None;
                }
                if (facts.NodeStands)
                {
                    return MoonFormPhase.Placed;
                }
                if (facts.Blocker != BuildLeaving)
                {
                    return MoonFormPhase.None;
                }
                return plan.TwoNodes ? MoonFormPhase.FirstDone : MoonFormPhase.OneDone;
            }
            return plan.TwoNodes && facts.Body == facts.Planet && facts.Now >= plan.BurnTime && facts.Now < plan.Arrival
                ? MoonFormPhase.Second
                : MoonFormPhase.None;
        }
    }
}
