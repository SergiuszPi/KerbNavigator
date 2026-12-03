using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KSP.UI.Screens.Flight;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Навбол - по исполнителю (2026-10-30, просьба автора: «чтобы навбол
    /// показывал то же, что и плагин, когда выполнение манёвра запущено в
    /// плагине»). Пока «Выполнить манёвр» исполняет узел, метка узла на
    /// навболе стоит там, куда исполнитель ведёт нос, а остаток, время и
    /// начало разгона - его. У обычного разгона это почти то же, что у игры
    /// (у исполнителя ещё секунда на набор тяги), у долгого - другое: нос идёт
    /// по орбите, а не на неподвижную метку, остаток считается по энергии
    /// орбиты, начало - по модели (<see cref="ManeuverExecutor"/>). Прежде
    /// навбол показывал своё, и со стороны это было похоже на поломку.
    /// <para>
    /// Метку и надписи рисует <c>NavBallBurnVector.LateUpdate</c> по узлу
    /// <c>maneuverNodes[0]</c>: направление и остаток - из <c>GetBurnVector</c>
    /// (поля <c>direction</c>, <c>dVremaining</c>, шкала <c>deltaVGauge</c>),
    /// время разгона - <c>CalculateBurnTime</c> по <c>dVremaining</c>, метку
    /// ставит <c>UpdateNavballBurnVectors</c> по <c>direction</c>, надписи -
    /// <c>UpdateBurnUIText</c>; начало разгона там - узел минус
    /// <c>startBurnTime</c>, если доля разгона до узла (<c>burnBeforePercent</c>)
    /// не 0 и не 100 %. Правки подменяют поля перед этими методами.
    /// </para>
    /// <para>Без Harmony (<see cref="HarmonyCheck"/>) правки нет: навбол показывает узел как есть.</para>
    /// </summary>
    internal static class NavballPatch
    {
        private const string Tag = "[KerbNavigator]";
        private const string HarmonyId = "KerbNavigator.Navball";

        /// <summary>Правка стоит: при исполнении навбол показывает то же, что исполнитель.</summary>
        public static bool Active { get; private set; }

        /// <summary>Один раз, из Awake хозяина окна.</summary>
        public static void Apply()
        {
            if (Active)
            {
                return;
            }

            if (!HarmonyCheck.Loaded())
            {
                Debug.Log(Tag + " Harmony не найден: навбол при исполнении манёвра показывает узел как есть");
                return;
            }

            try
            {
                Patch();
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + " правка навбола не встала: " + e);
            }
        }

        /// <summary>Без встраивания - как у <see cref="Tours.TourPatch"/>: типы Harmony только здесь.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Patch()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            Type type = typeof(NavBallBurnVector);
            MethodInfo burnTime = type.GetMethod("CalculateBurnTime", flags);
            MethodInfo vectors = type.GetMethod("UpdateNavballBurnVectors", flags);
            MethodInfo text = type.GetMethod("UpdateBurnUIText", flags);
            if (burnTime == null || vectors == null || text == null)
            {
                // Другая сборка игры: навбол остаётся как есть.
                Debug.LogError(Tag + " в NavBallBurnVector нет нужных методов: навбол при исполнении показывает узел как есть");
                return;
            }

            var harmony = new Harmony(HarmonyId);
            harmony.Patch(burnTime, prefix: new HarmonyMethod(typeof(NavballPatch), nameof(BeforeBurnTime)));
            harmony.Patch(vectors, prefix: new HarmonyMethod(typeof(NavballPatch), nameof(BeforeVectors)));
            harmony.Patch(text, prefix: new HarmonyMethod(typeof(NavballPatch), nameof(BeforeText)),
                postfix: new HarmonyMethod(typeof(NavballPatch), nameof(AfterText)));
            Active = true;
            Debug.Log(Tag + " навбол поправлен: пока идёт «Выполнить манёвр», метка узла, остаток и время разгона - по исполнителю");
        }

        /// <summary>
        /// Исполнитель, если навбол показывает узел, который тот исполняет; иначе
        /// <c>null</c>. Остатка нет (не число) - тоже <c>null</c>: метку в NaN
        /// Unity не поставит, а ругаться будет каждый кадр.
        /// </summary>
        private static ManeuverExecutor Executing(PatchedConicSolver solver)
        {
            ManeuverExecutor executor = ManeuverExecutor.Active;
            if (executor == null || double.IsNaN(executor.Remaining) || double.IsInfinity(executor.Remaining)
                || solver == null || solver.maneuverNodes == null || solver.maneuverNodes.Count == 0)
            {
                return null;
            }
            return executor.Shows(solver.maneuverNodes[0]) ? executor : null;
        }

        /// <summary>Время разгона игра считает по <c>dVremaining</c> - пусть по остатку исполнителя.</summary>
        private static void BeforeBurnTime(NavBallBurnVector __instance, PatchedConicSolver ___solver)
        {
            ManeuverExecutor executor = Executing(___solver);
            if (executor != null)
            {
                __instance.dVremaining = executor.Remaining;
            }
        }

        /// <summary>
        /// Метка - по направлению исполнителя, остаток и шкала - его (по шкале
        /// игра ещё решает, показать ли кнопку «узел выполнен»). До разгона -
        /// и время с началом: игра считала бы их по половине Δv, а у
        /// исполнителя к ним добавлен набор тяги, у долгого разгона - модель.
        /// </summary>
        private static void BeforeVectors(NavBallBurnVector __instance, PatchedConicSolver ___solver,
            ref Vector3 ___direction)
        {
            ManeuverExecutor executor = Executing(___solver);
            if (executor == null)
            {
                return;
            }
            ___direction = executor.NavballDirection();
            __instance.dVremaining = executor.Remaining;
            if (__instance.deltaVGauge != null)
            {
                __instance.deltaVGauge.currentValue = (float)executor.Remaining;
            }
            if (executor.Current != ManeuverExecutor.Phase.Burn && !double.IsNaN(executor.Duration))
            {
                __instance.estimatedBurnTime = executor.Duration;
                __instance.startBurnTime = ___solver.maneuverNodes[0].UT - executor.BurnStart;
            }
        }

        /// <summary>
        /// До разгона начало на навболе - начало исполнителя: при доле 0 или
        /// 100 % игра взяла бы узел или полный разгон, мимо <c>startBurnTime</c>.
        /// Долю игрока <see cref="AfterText"/> возвращает сразу после.
        /// </summary>
        private static void BeforeText(PatchedConicSolver ___solver, ref int ___burnBeforePercent, out int __state)
        {
            __state = ___burnBeforePercent;
            ManeuverExecutor executor = Executing(___solver);
            if (executor != null && executor.Current != ManeuverExecutor.Phase.Burn)
            {
                ___burnBeforePercent = 50;
            }
        }

        private static void AfterText(ref int ___burnBeforePercent, int __state)
        {
            ___burnBeforePercent = __state;
        }
    }
}
