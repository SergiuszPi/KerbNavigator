using System.Collections.Generic;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Данные о небесном теле, нужные для построения графа.
    /// <para>
    /// Интерфейс, а не класс, намеренно: в игре его реализует обёртка над
    /// <c>CelestialBody</c> и данные берутся живьём, а в сверке эталонных
    /// векторов - простой класс из JSON. Доменный слой не знает, откуда они.
    /// </para>
    /// </summary>
    public interface IBodyData
    {
        /// <summary>Идентификатор в нижнем регистре: kerbin, minmus, sarnus.</summary>
        string Id { get; }

        /// <summary>Отображаемое имя.</summary>
        string Name { get; }

        /// <summary>Вокруг чего вращается. null только у центральной звезды.</summary>
        string ParentId { get; }

        /// <summary>Экваториальный радиус, м.</summary>
        double Radius { get; }

        /// <summary>Гравитационный параметр μ = G·M, м³/с². В игре берётся готовым.</summary>
        double GravParameter { get; }

        /// <summary>Радиус сферы влияния, м. Бесконечность у звезды.</summary>
        double SoiRadius { get; }

        /// <summary>Верхняя граница атмосферы, м. Ноль - тело безатмосферное.</summary>
        double AtmosphereHeight { get; }

        /// <summary>Давление у поверхности, кПа. Ноль - тело безатмосферное.</summary>
        double SurfacePressure { get; }

        /// <summary>Высшая точка рельефа, м. Определяет безопасную низкую орбиту.</summary>
        double HighestTerrain { get; }

        /// <summary>Большая полуось орбиты, м. Ноль у звезды.</summary>
        double SemiMajorAxis { get; }

        /// <summary>Наклонение орбиты, градусы.</summary>
        double Inclination { get; }

        /// <summary>Эксцентриситет орбиты.</summary>
        double Eccentricity { get; }

        /// <summary>Можно ли сесть. У газовых гигантов - нет.</summary>
        bool CanLand { get; }
    }

    /// <summary>Есть ли у тела атмосфера.</summary>
    public static class BodyDataExtensions
    {
        public static bool HasAtmosphere(this IBodyData body)
        {
            return body.AtmosphereHeight > 0.0;
        }

        /// <summary>
        /// Годится ли атмосфера для аэроторможения. 2026-12-17: хватало самой атмосферы, и у планеты Игни (0,25 кПа) маршрут
        /// показывал захват и посадку «0 (аэро)», хотя такой воздух аппарат не остановит. Порог 1 кПа (около 0,01 атм): ниже
        /// не раскрываются и стоковые парашюты. У Дюны 6,8 кПа.
        /// </summary>
        public static bool CanAerobrake(this IBodyData body)
        {
            return Brakes(body.HasAtmosphere(), body.SurfacePressure);
        }

        /// <summary>
        /// То же правило там, где тела графа нет. 2026-12-25: «Окна запуска», поправка отлёта и карточка тела спрашивали
        /// только про саму атмосферу и у Игни обещали торможение воздухом.
        /// </summary>
        public static bool Brakes(bool atmosphere, double seaLevelKPa)
        {
            return atmosphere && seaLevelKPa >= AerobrakingPressure;
        }

        private const double AerobrakingPressure = 1.0;

        /// <summary>
        /// Высота низкой орбиты по правилу карты Δv: 10 км над атмосферой либо
        /// над рельефом. В отличие от сайта, где рельеф OPM пришлось брать
        /// соглашением, здесь он известен точно - игра его знает.
        /// </summary>
        public static double LowOrbitAltitude(this IBodyData body)
        {
            double baseline = body.HasAtmosphere() ? body.AtmosphereHeight : body.HighestTerrain;
            return baseline + 10000.0;
        }

        /// <summary>Радиус низкой орбиты от центра тела, м.</summary>
        public static double LowOrbitRadius(this IBodyData body)
        {
            return body.Radius + body.LowOrbitAltitude();
        }
    }

    /// <summary>
    /// Набор тел одной установки игры. Заменяет реестр паков с сайта:
    /// здесь пак не выбирают, он и так тот, что стоит у игрока.
    /// </summary>
    public interface IBodySet
    {
        IReadOnlyList<IBodyData> Bodies { get; }
        IBodyData ById(string id);
        /// <summary>Тело, вокруг которого вращается всё остальное.</summary>
        IBodyData Root { get; }
        /// <summary>Домашняя планета - точка отсчёта межпланетных перелётов.</summary>
        IBodyData Home { get; }
    }
}
