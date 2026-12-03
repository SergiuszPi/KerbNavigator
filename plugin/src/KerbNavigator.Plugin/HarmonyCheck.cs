using System;
using System.Reflection;

namespace KerbNavigator
{
    /// <summary>
    /// Загружен ли Harmony - мод HarmonyKSP (<c>000_Harmony</c>), его тянут
    /// KSPCommunityFixes и многие другие. Правки игры (ближние туры, навбол при
    /// исполнении манёвра) без него не ставятся, плагин работает и так. Типы
    /// Harmony каждая правка трогает только в своём методе без встраивания:
    /// он компилируется при первом вызове, а зовётся, лишь когда сборка есть.
    /// </summary>
    internal static class HarmonyCheck
    {
        public static bool Loaded()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == "0Harmony")
                {
                    return true;
                }
            }
            return false;
        }
    }
}
