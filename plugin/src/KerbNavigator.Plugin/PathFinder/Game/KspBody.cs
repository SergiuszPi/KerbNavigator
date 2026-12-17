using System.Collections.Generic;
using KerbNavigator.Domain.PathFinder;
using KerbNavigator.PathFinder.Ui;
using KerbNavigator.Ui;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Мост между небесным телом игры и доменным слоем.
    /// <para>
    /// Здесь и только здесь домен встречается с типами KSP. Всё, что ниже по
    /// стеку, работает с <see cref="IBodyData"/> и про игру не знает - поэтому
    /// проверяется без её запуска.
    /// </para>
    /// </summary>
    public sealed class KspBody : IBodyData
    {
        private readonly CelestialBody _body;

        public KspBody(CelestialBody body)
        {
            _body = body;
        }

        /// <summary>Исходный объект игры - нужен там, где считаем через Orbit.</summary>
        public CelestialBody Raw
        {
            get { return _body; }
        }

        public string Id
        {
            get { return _body.bodyName.ToLowerInvariant(); }
        }

        /// <summary>
        /// Отображаемое название - локализованное самой игрой, но только пока
        /// язык окна совпадает с языком игры.
        /// <para>
        /// Игра переводит названия на СВОЙ язык и переключателю в окне не
        /// подчиняется. Поэтому при русской игре «Кербин» оставался бы Кербином
        /// и в английском окне, и в польском, которого у игры нет вовсе. Когда
        /// языки разошлись, берётся внутреннее имя: сообщество на всех языках
        /// пишет Mun, Minmus, Tekto латиницей, так что это не потеря.
        /// </para>
        /// <para>
        /// ВАЖНО: <see cref="Id"/> при этом остаётся внутренним именем всегда.
        /// По нему ищутся выверенные значения карты и сходятся эталонные
        /// векторы; подставить туда «Кербин» значило бы сломать и то, и другое.
        /// </para>
        /// </summary>
        public string Name
        {
            get
            {
                // Светило - Кербол, а не «Солнце» игры, см. StarName.
                if (StarName.IsStockSun(_body))
                {
                    return StarName.Name;
                }

                if (Strings.Current != Strings.Game)
                {
                    return _body.bodyName;
                }

                string display = _body.displayName;
                if (string.IsNullOrEmpty(display))
                {
                    return _body.bodyName;
                }

                // Игра добавляет к названию суффикс склонения вида «^N».
                int marker = display.IndexOf('^');
                return marker > 0 ? display.Substring(0, marker) : display;
            }
        }

        public string ParentId
        {
            get
            {
                // Звезда ссылается сама на себя - для домена это отсутствие родителя.
                if (_body.referenceBody == null || _body.referenceBody == _body)
                {
                    return null;
                }
                return _body.referenceBody.bodyName.ToLowerInvariant();
            }
        }

        public double Radius
        {
            get { return _body.Radius; }
        }

        /// <summary>μ = G·M. Игра хранит готовым, выводить из массы не нужно.</summary>
        public double GravParameter
        {
            get { return _body.gravParameter; }
        }

        public double SoiRadius
        {
            get { return _body.sphereOfInfluence; }
        }

        public double SurfacePressure
        {
            get { return _body.atmosphere ? _body.atmospherePressureSeaLevel : 0.0; }
        }

        public double AtmosphereHeight
        {
            get { return _body.atmosphere ? _body.atmosphereDepth : 0.0; }
        }

        /// <summary>
        /// Высшая точка рельефа, м.
        /// <para>
        /// PQS - система процедурного рельефа. Её <c>radiusMax</c> даёт
        /// наибольший радиус с учётом гор; вычитая радиус тела, получаем высоту.
        /// У газовых гигантов поверхности нет и <c>pqsController</c> равен null.
        /// </para>
        /// <para>
        /// Ради этого числа плагин во многом и затевался: в конфигах Kopernicus
        /// рельефа нет, и на сайте высоты низких орбит для OPM пришлось брать
        /// соглашением. Здесь оно настоящее и для любого планетного пака.
        /// </para>
        /// </summary>
        public double HighestTerrain
        {
            get
            {
                if (_body.pqsController == null)
                {
                    return 0.0;
                }
                double max = _body.pqsController.radiusMax - _body.Radius;
                return max > 0.0 ? max : 0.0;
            }
        }

        public double SemiMajorAxis
        {
            get { return _body.orbit != null ? _body.orbit.semiMajorAxis : 0.0; }
        }

        public double Inclination
        {
            get { return _body.orbit != null ? _body.orbit.inclination : 0.0; }
        }

        public double Eccentricity
        {
            get { return _body.orbit != null ? _body.orbit.eccentricity : 0.0; }
        }

        /// <summary>
        /// Сесть можно там, где есть поверхность. Отсутствие PQS - надёжный
        /// признак газового гиганта: у Jool, Sarnus, Urlum и Neidon его нет.
        /// </summary>
        public bool CanLand
        {
            get { return _body.pqsController != null; }
        }
    }

    /// <summary>
    /// Набор тел текущей установки игры. Планетный пак выбирать не нужно -
    /// он и так тот, что стоит у игрока.
    /// </summary>
    public sealed class KspBodySet : IBodySet
    {
        private readonly List<IBodyData> _bodies = new List<IBodyData>();
        private readonly Dictionary<string, IBodyData> _byId =
            new Dictionary<string, IBodyData>();

        public KspBodySet()
        {
            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                var wrapped = new KspBody(body);
                _bodies.Add(wrapped);
                _byId[wrapped.Id] = wrapped;
            }

            CelestialBody home = FlightGlobals.GetHomeBody();
            Home = home != null ? ById(home.bodyName.ToLowerInvariant()) : null;

            foreach (IBodyData b in _bodies)
            {
                if (b.ParentId == null)
                {
                    Root = b;
                    break;
                }
            }
        }

        public IReadOnlyList<IBodyData> Bodies
        {
            get { return _bodies; }
        }

        public IBodyData Root { get; private set; }

        public IBodyData Home { get; private set; }

        /// <summary>
        /// Тело по идентификатору. null - если такого нет ИЛИ если запрошен
        /// null: у звезды нет родителя, и вызывающий код спрашивает про него
        /// совершенно законно. Без этой проверки Dictionary бросает
        /// ArgumentNullException, и построение графа падает целиком.
        /// </summary>
        public IBodyData ById(string id)
        {
            if (id == null)
            {
                return null;
            }
            IBodyData found;
            return _byId.TryGetValue(id, out found) ? found : null;
        }
    }
}
