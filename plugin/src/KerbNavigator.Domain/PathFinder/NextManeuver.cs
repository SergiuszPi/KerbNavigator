using System.Collections.Generic;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>Что делать в «Манёврах» на этапе маршрута.</summary>
    public enum ManeuverAction
    {
        Ascent,
        Landing,
        Circularize,

        /// <summary>Гомановский переход к луне тела, у которого аппарат.</summary>
        ToMoon,

        /// <summary>Возврат с луны: к планете или к соседней луне через неё.</summary>
        Return,

        /// <summary>Переход к другой планете или её луне.</summary>
        Transfer
    }

    /// <summary>
    /// Кнопка «Перейти к манёвру» в «Маршрутах» (2026-12-24, просьба автора): по первому
    /// непройденному этапу - какую страницу открыть.
    /// </summary>
    public sealed class NextManeuver
    {
        public ManeuverAction Action { get; private set; }

        /// <summary>Тело этапа.</summary>
        public string From { get; private set; }

        /// <summary>Куда отлёт; у этапов без отлёта - <c>null</c>.</summary>
        public string To { get; private set; }

        private NextManeuver(ManeuverAction action, string from, string to)
        {
            Action = action;
            From = from;
            To = to;
        }

        /// <summary>
        /// Имя тела в игре по идентификатору маршрута (в нижнем регистре); <c>null</c> - такого нет. 2026-12-25, снимок
        /// автора: кнопка отдавала «Манёврам» kerbin и duna, и те отвечали «Такого тела в игре нет».
        /// </summary>
        public static string GameName(string id, IReadOnlyList<string> names)
        {
            for (int i = 0; i < names.Count; i++)
            {
                if (names[i].ToLowerInvariant() == id)
                {
                    return names[i];
                }
            }
            return null;
        }

        /// <summary>
        /// <c>null</c> - открывать нечего: всё пройдено. Поправка плоскости, перелёт и смена орбиты
        /// своей страницы не имеют и пропускаются.
        /// </summary>
        public static NextManeuver Of(IReadOnlyList<Step> steps, int passed, IBodySet bodies, string at = null)
        {
            for (int i = passed < 0 ? 0 : passed; i < steps.Count; i++)
            {
                string body = steps[i].BodyId;
                switch (steps[i].Kind)
                {
                    case ManeuverKind.Ascent:
                        return new NextManeuver(ManeuverAction.Ascent, body, null);
                    case ManeuverKind.Descent:
                        return new NextManeuver(ManeuverAction.Landing, body, null);
                    case ManeuverKind.Capture:
                    case ManeuverKind.Circularize:
                        return new NextManeuver(ManeuverAction.Circularize, body, null);
                    case ManeuverKind.Ejection:
                    case ManeuverKind.TransferBurn:
                        for (int next = i + 1; next < steps.Count; next++)
                        {
                            string to = steps[next].BodyId;
                            if (to != body && bodies.ById(to) != null)
                            {
                                // Отлетать аппарату оттуда, где он сейчас: после возврата с луны это уже планета.
                                string origin = at != null && at != to ? at : body;
                                return new NextManeuver(DepartureTo(bodies, origin, to), origin, to);
                            }
                        }
                        break;
                }
            }
            return null;
        }

        private static ManeuverAction DepartureTo(IBodySet bodies, string from, string to)
        {
            IBodyData origin = bodies.ById(from);
            IBodyData target = bodies.ById(to);
            if (target.ParentId == from)
            {
                return ManeuverAction.ToMoon;
            }

            bool moon = origin != null && origin.ParentId != null && origin.ParentId != bodies.Root.Id;
            return moon && (to == origin.ParentId || target.ParentId == origin.ParentId)
                ? ManeuverAction.Return
                : ManeuverAction.Transfer;
        }
    }
}
