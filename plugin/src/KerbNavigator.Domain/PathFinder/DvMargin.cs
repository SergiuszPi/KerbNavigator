namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Запас Δv на ошибки по этапам (2026-12-24, доли назначил автор). Было одно число - 10 % запаса корабля на коррекции:
    /// в «Итого» «Маршрутов» оно не входило, и строку «не учтено: коррекции (10 % запаса)» нельзя было понять. Теперь запас
    /// стоит строкой перед «Итого» и входит в него, а тарифы считают на тех же долях.
    /// </summary>
    public static class DvMargin
    {
        /// <summary>Взлёт и посадка: всё зависит от пилота и корабля.</summary>
        public const double Surface = 0.10;

        /// <summary>Перелёт между планетами: отлёт, поправка плоскости и торможение у цели.</summary>
        public const double Planets = 0.20;

        /// <summary>Перелёт внутри одной системы: планета и спутники.</summary>
        public const double Local = 0.05;

        public const int SurfacePercent = 10;
        public const int PlanetsPercent = 20;
        public const int LocalPercent = 5;

        /// <summary>
        /// Доля запаса каждого шага. Между планетами - разгон, после которого следующий шаг уже в чужой системе, и всё,
        /// чем этот перелёт кончается там (поправка плоскости, захват, круговая орбита).
        /// </summary>
        /// <param name="bodies">Тела карты; <c>null</c> - каждый перелёт считается межпланетным.</param>
        public static double[] Rates(Route route, IBodySet bodies)
        {
            var rates = new double[route.Steps.Count];
            var system = new string[rates.Length];
            for (int i = 0; i < rates.Length; i++)
            {
                system[i] = System(bodies, route.Steps[i].BodyId);
                rates[i] = OnSurface(route.Steps[i]) ? Surface : bodies == null ? Planets : Local;
            }
            for (int i = 1; i < rates.Length; i++)
            {
                if (system[i] == null || system[i - 1] == null || system[i] == system[i - 1])
                {
                    continue;
                }
                if (!OnSurface(route.Steps[i - 1]))
                {
                    rates[i - 1] = Planets;
                }
                for (int k = i; k < rates.Length && system[k] == system[i] && Arrives(route.Steps[k]); k++)
                {
                    rates[k] = Planets;
                }
            }
            return rates;
        }

        private static bool OnSurface(Step step)
        {
            return step.Kind == ManeuverKind.Ascent || step.Kind == ManeuverKind.Descent;
        }

        private static bool Arrives(Step step)
        {
            return step.Kind == ManeuverKind.PlaneChange || step.Kind == ManeuverKind.Transfer
                   || step.Kind == ManeuverKind.Capture || step.Kind == ManeuverKind.Circularize;
        }

        /// <summary>Планета, в чьей системе тело; у звезды - она сама. <c>null</c> - тела на карте нет.</summary>
        private static string System(IBodySet bodies, string bodyId)
        {
            IBodyData body = bodies != null && bodyId != null ? bodies.ById(bodyId) : null;
            while (body != null && body.ParentId != null && bodies.Root != null && body.ParentId != bodies.Root.Id)
            {
                body = bodies.ById(body.ParentId);
            }
            return body != null ? body.Id : null;
        }
    }
}
