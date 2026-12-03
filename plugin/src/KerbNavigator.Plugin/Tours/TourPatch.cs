using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using FinePrint.Contracts;
using HarmonyLib;
using KerbNavigator.Domain.Tours;
using UnityEngine;

namespace KerbNavigator.Tours
{
    /// <summary>
    /// Ближние туры - у самой игры (2026-10-30, вторая просьба: снятых
    /// дальних туров мало, игра должна сама предлагать короткие любого
    /// престижа). Harmony дописывает условие к фильтру тел, из которых игра
    /// составляет тур.
    /// <para>
    /// Цели тура берутся из <c>TourismContract.PossibleBodies</c>: родная
    /// планета плюс тела, достигнутые экипажем, кроме неё самой - этим и занят
    /// фильтр <c>b => b != Planetarium.fetch.Home</c>
    /// (<c>TourismContract+&lt;&gt;c.&lt;PossibleBodies&gt;b__30_0</c>). Зовёт
    /// его только этот метод (инспектор, <c>--callers</c>), так что правка не
    /// задевает ни другие контракты, ни прогресс игрока. Условие -
    /// <see cref="HomeTours.Near{T}"/>: система родной планеты и тело над ней,
    /// Кербол (третья просьба - выход из сферы влияния Кербина). Дальше всё
    /// идёт как у игры: у тура в одну звезду - одно тело из Кербина, Муны,
    /// Минмуса и Кербола, в две и три - несколько; оплата - по её же формулам.
    /// </para>
    /// <para>
    /// У Кербола игра и так даёт туристам только пролёт и орбиту
    /// (<c>PossibleSituations</c>: посадки нет без твёрдой поверхности, полёта -
    /// у звезды), а их засчитывает уже выход из сферы влияния Кербина. Если в
    /// чужом паке над домом гигант с атмосферой, полёт в ней правка пропустит,
    /// а снимет фильтр - правило у них одно (<see cref="HomeTours.Allowed{T}"/>).
    /// </para>
    /// <para>
    /// Harmony - мод HarmonyKSP (<c>000_Harmony</c>), его тянут
    /// KSPCommunityFixes и многие другие. Без него правки нет, и дальние туры
    /// только снимаются (<see cref="TourFilter"/>). Типы Harmony - только в
    /// <see cref="Patch"/>: метод компилируется при первом вызове, а зовётся,
    /// лишь когда сборка Harmony загружена.
    /// </para>
    /// </summary>
    internal static class TourPatch
    {
        private const string Tag = "[KerbNavigator]";
        private const string HarmonyId = "KerbNavigator.Tours";
        private const string FilterName = "<PossibleBodies>b__30_0";

        /// <summary>Правка стоит: пока настройка включена, игра сама составляет ближние туры.</summary>
        public static bool Active { get; private set; }

        /// <summary>Один раз, из Awake хозяина окна, - до первой загруженной игры.</summary>
        public static void Apply()
        {
            if (Active)
            {
                return;
            }

            if (!HarmonyCheck.Loaded())
            {
                Debug.Log(Tag + " Harmony не найден: дальние туры будут только сниматься с предложения");
                return;
            }

            try
            {
                Patch();
            }
            catch (Exception e)
            {
                Debug.LogError(Tag + " правка выбора тел тура не встала: " + e);
            }
        }

        /// <summary>
        /// Без встраивания: иначе JIT мог бы искать типы Harmony, компилируя
        /// <see cref="Apply"/>, ещё до проверки, что сборка есть.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Patch()
        {
            Type lambdas = typeof(TourismContract).GetNestedType("<>c", BindingFlags.NonPublic);
            MethodInfo filter = lambdas != null
                ? lambdas.GetMethod(FilterName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                : null;
            if (filter == null)
            {
                // Другая сборка игры - имя лямбды другое. Тогда только снятие.
                Debug.LogError(Tag + " в TourismContract нет " + FilterName + ": дальние туры будут только сниматься");
                return;
            }

            new Harmony(HarmonyId).Patch(filter, postfix: new HarmonyMethod(typeof(TourPatch), nameof(KeepHome)));
            Active = true;
            Debug.Log(Tag + " выбор тел тура поправлен: при включённой настройке - система родной планеты и тело над ней");
        }

        /// <summary>
        /// Дописка к фильтру игры: пока настройка включена, тело идёт в тур,
        /// только если оно ещё и рядом с домом - в системе родной планеты или
        /// Кербол над ней. <c>__0</c> - первый
        /// аргумент фильтра, тело: по номеру, а не по имени, которое дал
        /// компилятор игры.
        /// </summary>
        private static void KeepHome(CelestialBody __0, ref bool __result)
        {
            if (__result && TourFilter.On && !TourFilter.Near(__0))
            {
                __result = false;
            }
        }
    }
}
