using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Launch
{
    /// <summary>
    /// Названия тарифов и причины, почему тарифа нет, - одни на две вкладки (2026-12-23). До 2026-12-24 здесь был переключатель «Лететь»; теперь все тарифы стоят строками рядом.
    /// </summary>
    internal static class TravelBar
    {
        public static string Name(Tariff tariff)
        {
            return TravelStrings.T(tariff == Tariff.Bum ? "bum" : tariff == Tariff.Premium ? "fast"
                : tariff == Tariff.Full ? "full" : "economy");
        }

        /// <summary>Почему тарифа нет или он не тот, или <c>null</c>.</summary>
        public static string Verdict(TravelVerdict verdict, double shortage, bool withReturn = false)
        {
            switch (verdict)
            {
                case TravelVerdict.TooFar:
                    return TravelStrings.Format("short", Math.Ceiling(shortage));
                case TravelVerdict.NoReturn:
                    return TravelStrings.T(withReturn ? "overHalf" : "noReturn");
                case TravelVerdict.NoFaster:
                    return TravelStrings.T("noFaster");
                default:
                    return null;
            }
        }
    }
}
