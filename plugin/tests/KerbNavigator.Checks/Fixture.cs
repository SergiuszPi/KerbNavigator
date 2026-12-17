using System;
using System.Collections.Generic;
using KerbNavigator.Domain.PathFinder;
using Newtonsoft.Json.Linq;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Тело из тестовой оснастки shared/vectors.json.
    /// <para>
    /// В игре <see cref="IBodyData"/> реализует обёртка над
    /// <c>CelestialBody</c>. Здесь - та же роль, но данные приходят из файла:
    /// так порт графа проверяется без запуска KSP.
    /// </para>
    /// </summary>
    internal sealed class FixtureBody : IBodyData
    {
        private readonly JObject _json;

        public FixtureBody(JObject json)
        {
            _json = json;
        }

        /// <summary>Значения Δv, которыми пользовался TypeScript.</summary>
        public JObject Dv
        {
            get { return (JObject)_json["dv"]; }
        }

        public string Id { get { return _json["id"].ToString(); } }
        public string Name { get { return _json["name"].ToString(); } }

        public string ParentId
        {
            get
            {
                JToken p = _json["parent"];
                return p == null || p.Type == JTokenType.Null ? null : p.ToString();
            }
        }

        public double Radius { get { return _json["radius"].Value<double>(); } }

        /// <summary>
        /// Оснастка физику не несёт - граф её не использует, а Δv приходят
        /// готовыми. Обращение сюда означало бы ошибку в порте.
        /// </summary>
        public double GravParameter
        {
            get { throw new NotSupportedException("Оснастка не несёт гравитационных параметров"); }
        }

        public double SoiRadius
        {
            get
            {
                JToken v = _json["soiRadius"];
                return v == null || v.Type == JTokenType.Null
                    ? double.PositiveInfinity
                    : v.Value<double>();
            }
        }

        // В эталонах сайта давления нет: все их атмосферы плотные.
        public double SurfacePressure
        {
            get { return AtmosphereHeight > 0.0 ? 101.325 : 0.0; }
        }

        public double AtmosphereHeight
        {
            get { return _json["atmosphereHeight"].Value<double>(); }
        }

        public double HighestTerrain { get { return 0.0; } }
        public double SemiMajorAxis { get { return _json["semiMajorAxis"].Value<double>(); } }
        public double Inclination { get { return _json["inclination"].Value<double>(); } }
        public double Eccentricity { get { return _json["eccentricity"].Value<double>(); } }
        public bool CanLand { get { return _json["canLand"].Value<bool>(); } }
    }

    /// <summary>Набор тел одного планетного пака из оснастки.</summary>
    internal sealed class FixtureBodySet : IBodySet
    {
        private readonly List<IBodyData> _bodies = new List<IBodyData>();
        private readonly Dictionary<string, IBodyData> _byId =
            new Dictionary<string, IBodyData>();

        public FixtureBodySet(JArray bodies, string homeId)
        {
            foreach (JToken token in bodies)
            {
                var body = new FixtureBody((JObject)token);
                _bodies.Add(body);
                _byId[body.Id] = body;

                if (body.ParentId == null)
                {
                    Root = body;
                }
            }

            Home = ById(homeId);
        }

        public IReadOnlyList<IBodyData> Bodies { get { return _bodies; } }
        public IBodyData Root { get; private set; }
        public IBodyData Home { get; private set; }

        public IBodyData ById(string id)
        {
            IBodyData found;
            return id != null && _byId.TryGetValue(id, out found) ? found : null;
        }
    }

    /// <summary>
    /// Источник Δv, читающий значения из оснастки.
    /// <para>
    /// В игре на его месте будет реализация поверх <c>Orbit</c> самой KSP.
    /// Здесь берутся ровно те числа, которыми пользовался TypeScript, -
    /// иначе Дейкстра могла бы выбрать другой путь, и сверка структуры
    /// показывала бы ложное расхождение.
    /// </para>
    /// </summary>
    internal sealed class FixtureDeltaVSource : IDeltaVSource
    {
        private readonly Dictionary<string, JObject> _siblingEdges =
            new Dictionary<string, JObject>();

        public FixtureDeltaVSource(JArray graphEdges)
        {
            foreach (JToken token in graphEdges)
            {
                var edge = (JObject)token;
                if (edge["composite"] != null && edge["composite"].Value<bool>())
                {
                    _siblingEdges[edge["id"].ToString()] = edge;
                }
            }
        }

        private static double? Field(IBodyData body, string name)
        {
            var fixture = body as FixtureBody;
            if (fixture == null)
            {
                return null;
            }
            JToken value = fixture.Dv[name];
            return value == null || value.Type == JTokenType.Null
                ? (double?)null
                : value.Value<double>();
        }

        public double? GroundToLow(IBodyData body) { return Field(body, "groundToLow"); }
        public double? LowToElliptical(IBodyData body) { return Field(body, "lowToElliptical"); }
        public double? EllipticalToIntercept(IBodyData body) { return Field(body, "ellipticalToIntercept"); }
        public double? LowToIntercept(IBodyData body) { return Field(body, "lowToIntercept"); }
        public double? ToSynchronous(IBodyData body) { return Field(body, "toKeostationary"); }
        public double? InterceptToParentLow(IBodyData moon) { return Field(moon, "interceptToParentLow"); }
        public double? InterceptToParentElliptical(IBodyData moon) { return Field(moon, "interceptToParentElliptical"); }
        public double? ToTransferHub(IBodyData planet) { return Field(planet, "toKerbolTransfer"); }

        public double PlaneChange(IBodyData body)
        {
            double? v = Field(body, "planeChange");
            return v ?? 0.0;
        }

        public SiblingTransfer SiblingTransfer(IBodyData a, IBodyData b)
        {
            // Составные рёбра считаются физикой, которой у оснастки нет, -
            // берём готовые значения из векторов по идентификатору ребра.
            string id = a.Id + ":low->" + b.Id + ":low";
            JObject edge;
            if (!_siblingEdges.TryGetValue(id, out edge))
            {
                return null;
            }

            // Разбивку на отлёт и захват векторы не несут - только сумму.
            // Для сверки структуры это неважно: значения Δv не утверждаются,
            // проверяется, что ребро разворачивается в три шага нужных видов.
            double total = edge["dvReference"].Value<double>();

            return new SiblingTransfer(
                total / 2.0,
                total / 2.0,
                edge["planeChangeReference"].Value<double>(),
                0.0,
                edge["approximate"].Value<bool>());
        }
    }
}
