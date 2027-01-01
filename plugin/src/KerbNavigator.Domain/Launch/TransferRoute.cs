using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Тело системы, как его видит поиск окон. Мост заполняет из <c>CelestialBody</c>.</summary>
    public sealed class LaunchBody
    {
        /// <summary>Внутреннее имя тела.</summary>
        public string Id;

        /// <summary>Вокруг кого обращается. <c>null</c> - центральное светило.</summary>
        public string ParentId;

        /// <summary>μ самого тела, м³/с², - для манёвра у низкой орбиты.</summary>
        public double Mu;

        /// <summary>Радиус тела, м.</summary>
        public double Radius;

        /// <summary>Радиус низкой орбиты, м: радиус тела плюс высота низкой орбиты.</summary>
        public double LowOrbitRadius;

        /// <summary>Годится ли атмосфера, чтобы тормозить ею.</summary>
        public bool CanAerobrake;

        /// <summary>Орбита вокруг родителя. <c>null</c> - у светила.</summary>
        public KeplerOrbit Orbit;
    }

    public enum RouteKind
    {
        /// <summary>Откуда и куда - одно тело.</summary>
        Same,

        /// <summary>Одно обращается вокруг другого (Кербин → Муна, Лейт → Джул): окно не нужно.</summary>
        Nested,

        /// <summary>Перелёт между телами вокруг общего центра - у него есть окно.</summary>
        Transfer,

        /// <summary>Тела нет в системе.</summary>
        Unknown,
    }

    /// <summary>
    /// Какой перелёт задаёт окно для пары «откуда - куда».
    /// <para>
    /// Окно открывает взаимное положение двух тел, обращающихся вокруг их
    /// общего центра. С Муны на Айк - это Кербин и Дюна вокруг звезды: Муна
    /// уносит корабль вместе с Кербином, Айк ждёт у Дюны. С Муны на Минмус -
    /// сами Муна и Минмус вокруг Кербина. С Кербина на Муну окна нет: Муна
    /// внутри сферы влияния Кербина, лететь можно с любого витка.
    /// </para>
    /// </summary>
    public sealed class TransferRoute
    {
        public RouteKind Kind;

        /// <summary>Тела перелёта - дети общего центра, к которым относятся отправление и цель.</summary>
        public LaunchBody From;
        public LaunchBody To;

        /// <summary>Общий центр перелёта.</summary>
        public LaunchBody Center;

        public static TransferRoute Resolve(IDictionary<string, LaunchBody> bodies, string originId, string targetId)
        {
            List<string> up = Chain(bodies, originId);
            List<string> down = Chain(bodies, targetId);
            if (up.Count == 0 || down.Count == 0)
            {
                return new TransferRoute { Kind = RouteKind.Unknown };
            }
            if (originId == targetId)
            {
                return new TransferRoute { Kind = RouteKind.Same };
            }

            // Общий центр - первый предок отправления, который есть и у цели.
            int iUp = -1, iDown = -1;
            for (int i = 0; i < up.Count && iUp < 0; i++)
            {
                int j = down.IndexOf(up[i]);
                if (j >= 0)
                {
                    iUp = i;
                    iDown = j;
                }
            }

            if (iUp < 0)
            {
                return new TransferRoute { Kind = RouteKind.Unknown };
            }

            // Центр - само отправление или сама цель: одно внутри другого.
            if (iUp == 0 || iDown == 0)
            {
                return new TransferRoute { Kind = RouteKind.Nested, Center = bodies[up[iUp]] };
            }

            return new TransferRoute
            {
                Kind = RouteKind.Transfer,
                From = bodies[up[iUp - 1]],
                To = bodies[down[iDown - 1]],
                Center = bodies[up[iUp]],
            };
        }

        /// <summary>
        /// Соседи тела - кто обращается вокруг того же центра, по удалению от
        /// него. Для Кербина это остальные планеты, для Муны - Минмус, для
        /// Лейта - Вал, Тило, Боп и Пол. Окно до каждого задаёт сама пара тел.
        /// У светила соседей нет. Строки списка вкладки - <see cref="ListTargets"/>.
        /// </summary>
        public static List<string> Neighbours(IDictionary<string, LaunchBody> bodies, string originId)
        {
            var result = new List<LaunchBody>();
            LaunchBody origin;
            if (originId == null || !bodies.TryGetValue(originId, out origin) || origin.ParentId == null)
            {
                return new List<string>();
            }

            foreach (LaunchBody body in bodies.Values)
            {
                if (body.Id != originId && body.ParentId == origin.ParentId && body.Orbit != null)
                {
                    result.Add(body);
                }
            }

            result.Sort((a, b) => a.Orbit.SemiMajorAxis.CompareTo(b.Orbit.SemiMajorAxis));
            return result.ConvertAll(b => b.Id);
        }

        /// <summary>
        /// Строки списка вкладки: соседи самого тела, затем соседи его предков.
        /// У планеты это те же соседи, у Муны - Минмус и остальные планеты, у Айка
        /// - одни планеты. Спутник летит вместе с планетой, поэтому окно к другой
        /// планете задаёт она (<see cref="Resolve"/>). Прежде строками были только
        /// соседи, и у Айка с Гилли список был пуст (2026-11-04, автор: «нету окон…
        /// наверное окна главного тела системы»).
        /// </summary>
        public static List<string> ListTargets(IDictionary<string, LaunchBody> bodies, string originId)
        {
            var result = new List<string>();
            foreach (string id in Chain(bodies, originId))
            {
                result.AddRange(Neighbours(bodies, id));
            }
            return result;
        }

        /// <summary>
        /// Тело вместе со своими спутниками и их спутниками: для Дюны - Дюна и Айк. Так считаются контракты
        /// строки окна запуска (2027-01-01): окно к планете - это и перелёт к её спутникам.
        /// </summary>
        public static List<string> Family(IDictionary<string, LaunchBody> bodies, string id)
        {
            var result = new List<string>();
            foreach (string body in bodies.Keys)
            {
                if (Chain(bodies, body).Contains(id))
                {
                    result.Add(body);
                }
            }
            return result;
        }

        /// <summary>Тело и все его предки вверх до светила. Замкнутый родитель цепочку обрывает.</summary>
        private static List<string> Chain(IDictionary<string, LaunchBody> bodies, string id)
        {
            var chain = new List<string>();
            LaunchBody body;
            while (id != null && bodies.TryGetValue(id, out body) && !chain.Contains(id))
            {
                chain.Add(id);
                id = body.ParentId;
            }
            return chain;
        }
    }
}
