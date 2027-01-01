using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// «Напомнить» - пауза игры за 5 минут до начала манёвра (с 2026-11-11, прежде за минуту), в «Будильнике» игры. Ставится только кнопкой
    /// (2026-11-10, просьба автора; когда кнопка есть - <see cref="PauseReminder.Offered"/>): с 2026-11-06 такую паузу
    /// ставил сам исполнитель у каждого узла «Выполнить манёвр» и этапа сближения, а напоминание, прежняя «Напомнить»
    /// (2026-11-01), было без паузы, за 5 минут и только при манёвре дальше суток. Будильник тот же, что ставит кнопка
    /// будильника у узла на карте (<c>AlarmMapNodeButton.OnAddAlarm</c>, сверено инспектором), только без окна правки и с
    /// другими действиями: пауза, сообщение, без сигнала, удалить по закрытии сообщения.
    /// <para>
    /// Игра привязывает будильник к узлу через его значок на карте (<c>InitializeFromMapObject</c>), а после загрузки - по
    /// времени (<c>OnManeuversLoaded</c>: узел, у которого время ровно «время будильника плюс сдвиг»). Значка у узла может
    /// ещё не быть - его заводит отрисовка орбит (<c>PatchedConicRenderer.LateUpdate</c>), - поэтому здесь второй путь:
    /// время - узла, сдвиг - ноль, и равенство точное. Дальше будильник следит за узлом сам (<c>OnScenarioUpdate</c>):
    /// сдвинули узел - сдвинулся и он.
    /// </para>
    /// <para>
    /// Начало манёвра - по оценке игры (<c>useBurnTimeMargin</c>), пока узел не исполняется, и по исполнителю
    /// (<see cref="ManeuverExecutor.BurnStart"/>), пока исполнитель его ждёт: у долгого манёвра начало раньше оценки игры на
    /// минуты, и пауза по ней пришлась бы на сам манёвр. Исполнитель уточняет начало на ходу - будильник за ним
    /// (<see cref="Watch"/>). Снятый узел игра у будильника только отцепляет (<c>AlarmTypeManeuver.UpdateManeuverList</c>),
    /// и тот сработал бы впустую в прежнее время, поэтому несработавший свой будильник без узла снимается здесь же.
    /// </para>
    /// <para>
    /// Между этапами сближения узла нет (2026-11-11, автор: «Напомнить» была во время первого этапа, а после него нет): его
    /// автопилот ставит только по «Выполнить». Тогда будильник - по времени (<see cref="CreateStage"/>, <c>AlarmTypeRaw</c>
    /// с привязкой к аппарату) на плановое начало следующего этапа минус 5 минут (<see cref="PauseReminder.StageStart"/>).
    /// «Выполнить» поставил узел этапа - будильник переходит на узел и дальше идёт за исполнителем (<see cref="Watch"/>).
    /// </para>
    /// </summary>
    internal static class NodeReminder
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Свой будильник: к какому узлу какого аппарата поставлен; узла нет - к этапу сближения по времени.</summary>
        private sealed class Entry
        {
            public AlarmTypeBase Alarm;
            public Vessel Vessel;
            public ManeuverNode Node;

            /// <summary>Будильник взлёта в плоскость цели (2026-12-04): не этап сближения, узел ему не ищем.</summary>
            public bool Ascent;
        }

        /// <summary>Свои будильники этой сцены: за ними следит <see cref="Watch"/>. После загрузки сцены список пуст.</summary>
        private static readonly List<Entry> Watched = new List<Entry>();

        /// <summary>Ближайший узел аппарата - к нему «Напомнить», пока исполнитель стоит. <c>null</c> - узлов нет.</summary>
        public static ManeuverNode FirstNode(Vessel vessel)
        {
            PatchedConicSolver solver = vessel != null ? vessel.patchedConicSolver : null;
            if (solver == null || solver.maneuverNodes == null)
            {
                return null;
            }
            ManeuverNode first = null;
            foreach (ManeuverNode node in solver.maneuverNodes)
            {
                if (node != null && (first == null || node.UT < first.UT))
                {
                    first = node;
                }
            }
            return first;
        }

        /// <summary>
        /// Через сколько начнётся манёвр по оценке игры (<c>startBurnIn</c> - от неё же считает и будильник), а без
        /// оценки - до самого узла.
        /// </summary>
        public static double BurnIn(ManeuverNode node, double now)
        {
            double burnIn = node.startBurnIn;
            return burnIn > 0.0 && !double.IsInfinity(burnIn) ? burnIn : node.UT - now;
        }

        /// <summary>Будильник к этому узлу уже есть - поставленный игрой или плагином. <c>null</c> - нет.</summary>
        public static AlarmTypeManeuver Find(ManeuverNode node)
        {
            AlarmClockScenario scenario = AlarmClockScenario.Instance;
            if (node == null || scenario == null || scenario.alarms == null)
            {
                return null;
            }
            for (int i = 0; i < scenario.alarms.Count; i++)
            {
                var alarm = scenario.alarms.At(i) as AlarmTypeManeuver;
                if (alarm != null && alarm.Maneuver == node)
                {
                    return alarm;
                }
            }
            return null;
        }

        /// <summary>
        /// UT первого будильника аппарата с паузой или остановкой ускорения после <paramref name="from"/> и не позже
        /// <paramref name="to"/> - свой или поставленный игрой; такой снимает ускорение исполнителя. <c>NaN</c> - нет.
        /// </summary>
        public static double FirstStop(Vessel vessel, double from, double to)
        {
            AlarmClockScenario scenario = AlarmClockScenario.Instance;
            double first = double.NaN;
            if (vessel == null || scenario == null || scenario.alarms == null)
            {
                return first;
            }
            for (int i = 0; i < scenario.alarms.Count; i++)
            {
                AlarmTypeBase alarm = scenario.alarms.At(i);
                if (alarm != null && alarm.vesselId == vessel.persistentId && (alarm.PauseGame || alarm.HaltWarp)
                    && alarm.ut > from && alarm.ut <= to && (double.IsNaN(first) || alarm.ut < first))
                {
                    first = alarm.ut;
                }
            }
            return first;
        }

        /// <summary>Свой будильник к узлу, ещё не сработавший. <c>null</c> - нет.</summary>
        public static AlarmTypeManeuver Mine(ManeuverNode node)
        {
            if (node == null)
            {
                return null;
            }
            foreach (Entry own in Watched)
            {
                if (own.Node == node && !own.Alarm.Triggered)
                {
                    return own.Alarm as AlarmTypeManeuver;
                }
            }
            return null;
        }

        /// <summary>
        /// «Напомнить»: за <see cref="PauseReminder.Margin"/> до начала манёвра узла - пауза игры и сообщение, без сигнала;
        /// по закрытии сообщения игра снимает паузу и удаляет будильник сама (<c>AlarmTypeBase.ActionAlarm</c>,
        /// <c>deleteWhenDone</c>). <c>null</c> - не поставлен: манёвр ближе <see cref="PauseReminder.MinLead"/> или
        /// будильник не принял; причина - в журнале.
        /// </summary>
        /// <param name="burnStart">Начало манёвра по исполнителю, UT, если он ждёт этот узел; не число - по оценке игры.</param>
        /// <param name="title">Название в «Будильнике» игры: «аппарат -> что делает манёвр» (2026-11-11, просьба автора).</param>
        public static AlarmTypeManeuver Create(Vessel vessel, ManeuverNode node, double burnStart, string title)
        {
            double now = Planetarium.GetUniversalTime();
            bool byGame = double.IsNaN(burnStart) || double.IsInfinity(burnStart);
            double lead = byGame ? BurnIn(node, now) : burnStart - now;
            if (!PauseReminder.Offered(false, lead))
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "{0} напоминание не нужно: манёвр через {1:0} с", Tag, lead));
                return null;
            }

            AlarmActions actions = PauseActions();
            AlarmTypeManeuver alarm = Attach(vessel, node,
                byGame ? PauseReminder.Margin : PauseReminder.Offset(node.UT, burnStart), byGame, actions, title);
            if (alarm == null)
            {
                return null;
            }
            Watched.Add(new Entry { Alarm = alarm, Vessel = vessel, Node = node });
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} напоминание: манёвр через {1:0} с ({2}), пауза через {3:0} с ({4})",
                Tag, lead, byGame ? "по оценке игры" : "по исполнителю", alarm.ut - now, vessel.vesselName));
            return alarm;
        }

        /// <summary>Свой будильник к этапу сближения без узла у этого аппарата, ещё не сработавший. <c>null</c> - нет.</summary>
        public static AlarmTypeBase MineStage(Vessel vessel)
        {
            if (vessel == null)
            {
                return null;
            }
            foreach (Entry own in Watched)
            {
                if (own.Node == null && !own.Ascent && own.Vessel == vessel && !own.Alarm.Triggered)
                {
                    return own.Alarm;
                }
            }
            return null;
        }

        /// <summary>
        /// «Напомнить» между этапами сближения (2026-11-11): узла этапа ещё нет, и будильник - по времени, за
        /// <see cref="PauseReminder.Margin"/> до планового начала <paramref name="burnStart"/>, с теми же действиями, что
        /// у узла. <c>AlarmTypeRaw</c>: игра ставит его на <c>ut</c> как есть (окно правки берёт его из <c>timeEntry</c>, IL),
        /// с привязкой к аппарату. Название - этап, как в списке этапов. <c>null</c> - не поставлен, причина в журнале.
        /// </summary>
        /// <param name="burnStart">Начало манёвра этапа по плану, UT (<see cref="PauseReminder.StageStart"/>).</param>
        /// <param name="title">Название будильника в «Будильнике» игры.</param>
        public static AlarmTypeBase CreateStage(Vessel vessel, double burnStart, string title)
        {
            return CreateRaw(vessel, burnStart, title, false);
        }

        /// <summary>
        /// «Напомнить» перед взлётом в плоскость цели (2026-12-04, просьба автора: плоскость пройдёт над стартом через
        /// 18 суток, столько ждать у экрана не хочется): тот же будильник по времени, что у этапа, за
        /// <see cref="PauseReminder.Margin"/> до <paramref name="launchAt"/>, но помеченный как взлёт, чтобы сближение не
        /// приняло его за свой этап.
        /// </summary>
        /// <param name="launchAt">Когда плоскость цели пройдёт над стартом, UT.</param>
        public static AlarmTypeBase CreateAscent(Vessel vessel, double launchAt, string title)
        {
            return CreateRaw(vessel, launchAt, title, true);
        }

        /// <summary>Свой будильник взлёта этого аппарата, ещё не сработавший. <c>null</c> - нет.</summary>
        public static AlarmTypeBase MineAscent(Vessel vessel)
        {
            if (vessel == null)
            {
                return null;
            }
            foreach (Entry own in Watched)
            {
                if (own.Ascent && own.Vessel == vessel && !own.Alarm.Triggered)
                {
                    return own.Alarm;
                }
            }
            return null;
        }

        private static AlarmTypeBase CreateRaw(Vessel vessel, double burnStart, string title, bool ascent)
        {
            double now = Planetarium.GetUniversalTime();
            double lead = burnStart - now;
            if (!PauseReminder.Offered(false, lead))
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "{0} напоминание к этапу не нужно: манёвр через {1:0} с", Tag, lead));
                return null;
            }
            if (AlarmClockScenario.Instance == null)
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание к этапу: будильника игры нет");
                return null;
            }
            var alarm = AlarmClockScenario.CreateAlarmByType(typeof(AlarmTypeRaw)) as AlarmTypeRaw;
            if (alarm == null)
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание к этапу: игра не создала его");
                return null;
            }
            alarm.vesselId = vessel.persistentId;
            alarm.vesselName = vessel.vesselName;
            alarm.linkToVessel = true;
            alarm.actions = PauseActions();
            alarm.title = title;
            alarm.ut = burnStart - PauseReminder.Margin;
            alarm.timeEntry = alarm.ut;
            if (!AlarmClockScenario.AddAlarm(alarm))
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание к этапу: будильник его не принял");
                return null;
            }
            Watched.Add(new Entry { Alarm = alarm, Vessel = vessel, Node = null, Ascent = ascent });
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} напоминание к {5} «{1}»: манёвр через {2:0} с (по плану), пауза через {3:0} с ({4})",
                Tag, title, lead, alarm.ut - now, vessel.vesselName, ascent ? "взлёту" : "этапу"));
            return alarm;
        }

        /// <summary>
        /// Каждый кадр, при любом состоянии окна: свои будильники - за исполнителем, пока он ждёт их узел, иначе по оценке
        /// игры. Узел сняли (выполнен, «Удалить узлы», остановлено сближение, снят на карте) - несработавший будильник
        /// снимается: игра его только отцепила бы. Сработавший не трогать: его сообщение ждёт игрока, а по закрытии игра
        /// удалит будильник сама. Узлы видно только у аппарата в фокусе: будильник другого аппарата ждёт, пока его не
        /// выберут. Будильник этапа без узла, пока сближение ждёт узел этапа (<paramref name="stage"/>), переходит на этот
        /// узел (<see cref="ToNode"/>).
        /// </summary>
        /// <param name="stage">Идёт сближение: узел исполнителя - узел его этапа.</param>
        public static void Watch(ManeuverExecutor executor, bool stage)
        {
            if (Watched.Count == 0 || AlarmClockScenario.Instance == null)
            {
                return;
            }
            Vessel active = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            for (int i = Watched.Count - 1; i >= 0; i--)
            {
                Entry own = Watched[i];
                if (own.Alarm.Triggered || !AlarmClockScenario.AlarmExists(own.Alarm.Id))
                {
                    // Сработал или его убрали в «Будильнике» - больше не свой.
                    Watched.RemoveAt(i);
                    continue;
                }
                if (own.Node == null)
                {
                    if (!own.Ascent && stage && own.Vessel == active && active != null)
                    {
                        ToNode(i, executor, active);
                    }
                    continue;
                }
                var alarm = (AlarmTypeManeuver)own.Alarm;
                PatchedConicSolver solver = own.Vessel == active && active != null ? active.patchedConicSolver : null;
                if (solver == null)
                {
                    // Аппарат не в фокусе: его узлов не видно, и игра у такого будильника могла отцепить узел. Ждёт.
                    continue;
                }
                if (!solver.maneuverNodes.Contains(own.Node) && alarm.Maneuver != null
                    && solver.maneuverNodes.Contains(alarm.Maneuver))
                {
                    // Узлы пересозданы, а игра сама привязала будильник к новому (OnManeuversLoaded, по времени).
                    own.Node = alarm.Maneuver;
                }
                if (!solver.maneuverNodes.Contains(own.Node))
                {
                    AlarmClockScenario.DeleteAlarm(alarm.Id);
                    Watched.RemoveAt(i);
                    Debug.Log(Tag + " напоминание снято: узла больше нет");
                    continue;
                }
                if (executor.Node == own.Node)
                {
                    // Во время манёвра будильник не трогать: он уже должен был сработать.
                    if (executor.Current != ManeuverExecutor.Phase.Burn)
                    {
                        Follow(alarm, executor.BurnStart);
                    }
                }
                else
                {
                    ByGame(alarm);
                }
            }
        }

        /// <summary>Смена сцены: будильники записаны в сохранение, а их объекты этой сцены больше не нужны игре.</summary>
        public static void Forget()
        {
            Watched.Clear();
        }

        /// <summary>
        /// Будильник этапа без узла - на узел этапа, как только исполнитель его ждёт и знает начало манёвра: дальше он
        /// идёт за исполнителем, а снятый узел (остановили сближение) снимает и его. До начала манёвра две минуты и меньше -
        /// остаётся по плану: новый не поставить, а старый сработает почти там же.
        /// </summary>
        /// <param name="index">Где он в списке своих: за ним в списке может появиться новый, перед ним - нет.</param>
        private static void ToNode(int index, ManeuverExecutor executor, Vessel vessel)
        {
            ManeuverNode node = executor.Node;
            double now = Planetarium.GetUniversalTime();
            if (node == null || executor.Current == ManeuverExecutor.Phase.Burn || Mine(node) != null
                || !PauseReminder.Offered(false, executor.BurnStart - now))
            {
                return;
            }
            AlarmTypeBase old = Watched[index].Alarm;
            if (Create(vessel, node, executor.BurnStart, old.title) == null)
            {
                return;
            }
            AlarmClockScenario.DeleteAlarm(old.Id);
            Watched.RemoveAt(index);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} напоминание к этапу перенесено на его узел: было через {1:0} с, стало через {2:0} с", Tag,
                old.ut - now, executor.BurnStart - PauseReminder.Margin - now));
        }

        /// <summary>
        /// Пауза, сообщение, без сигнала (просьба автора 2026-11-10; с 2026-11-06 сигнал был), удалить по закрытии
        /// сообщения. У игры по умолчанию - только снять ускорение и сообщение.
        /// </summary>
        private static AlarmActions PauseActions()
        {
            return new AlarmActions(AlarmActions.WarpEnum.PauseGame, AlarmActions.MessageEnum.Yes, false, true);
        }

        /// <summary>За исполнителем: тот уточняет начало манёвра на ходу (ступени, долгий манёвр).</summary>
        private static void Follow(AlarmTypeManeuver alarm, double burnStart)
        {
            if (alarm.Maneuver == null || double.IsNaN(burnStart) || double.IsInfinity(burnStart))
            {
                return;
            }
            double margin = PauseReminder.Offset(alarm.Maneuver.UT, burnStart);
            if (alarm.useBurnTimeMargin || margin != alarm.marginEntry)
            {
                alarm.useBurnTimeMargin = false;
                alarm.marginEntry = margin;
                alarm.OnScenarioUpdate();
            }
        }

        /// <summary>Узел не исполняется - снова по оценке игры: до него манёвр могут и поправить.</summary>
        private static void ByGame(AlarmTypeManeuver alarm)
        {
            if (alarm.Maneuver == null)
            {
                return;
            }
            if (!alarm.useBurnTimeMargin || alarm.marginEntry != PauseReminder.Margin)
            {
                alarm.useBurnTimeMargin = true;
                alarm.marginEntry = PauseReminder.Margin;
                alarm.OnScenarioUpdate();
            }
        }

        /// <summary>
        /// Завести будильник к узлу без окна правки: <paramref name="margin"/> - за сколько до узла или, с
        /// <paramref name="burnTimeMargin"/>, до начала манёвра по оценке игры (<c>UpdateAlarmUT</c>). <c>null</c> - не
        /// вышло, причина в журнале.
        /// </summary>
        private static AlarmTypeManeuver Attach(Vessel vessel, ManeuverNode node, double margin, bool burnTimeMargin,
            AlarmActions actions, string title)
        {
            if (AlarmClockScenario.Instance == null)
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание: будильника игры нет");
                return null;
            }
            var alarm = AlarmClockScenario.CreateAlarmByType(typeof(AlarmTypeManeuver)) as AlarmTypeManeuver;
            if (alarm == null)
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание: игра не создала его");
                return null;
            }

            alarm.vesselId = vessel.persistentId;
            alarm.marginEntry = margin;
            alarm.useBurnTimeMargin = burnTimeMargin;
            alarm.actions = actions;
            // Своё название, а не «Манёвр» игры: его ставит CreateAlarmByType (GetDefaultTitle), AddAlarm не трогает (IL).
            alarm.title = title;
            alarm.ut = node.UT;
            alarm.eventOffset = 0.0;
            alarm.OnManeuversLoaded(vessel, vessel.patchedConicSolver);
            if (alarm.Maneuver != node)
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание: узел не привязался");
                return null;
            }
            alarm.OnScenarioUpdate();
            if (!AlarmClockScenario.AddAlarm(alarm))
            {
                Debug.LogWarning(Tag + " не удалось поставить напоминание: будильник его не принял");
                return null;
            }
            return alarm;
        }
    }
}
