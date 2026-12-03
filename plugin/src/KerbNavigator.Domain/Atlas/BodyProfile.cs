using System.Collections.Generic;

namespace KerbNavigator.Domain.Atlas
{
    /// <summary>Чем тело приходится системе. Карликовых планет игра не различает - это слово статьи, а не игры.</summary>
    public enum BodyKind
    {
        Star,
        Planet,
        Moon,
    }

    /// <summary>
    /// Параметры тела, как их видит справочник. Простые поля: мост заполняет
    /// их из <c>CelestialBody</c> игры, а не из таблицы, - поэтому параметры
    /// верны и для тел планетного пака, и для стокового тела, которое пак
    /// передвинул или переразмерил.
    /// </summary>
    public sealed class BodyProfile
    {
        /// <summary>Внутреннее имя тела: Kerbin, Mun, Sun. По нему ищется статья.</summary>
        public string Id;

        /// <summary>Название в окне - переведённое игрой, пока языки совпадают.</summary>
        public string Name;

        public BodyKind Kind;

        /// <summary>Внутреннее имя и название родителя. <c>null</c> - у светила.</summary>
        public string ParentId;
        public string ParentName;

        /// <summary>Экваториальный радиус, м.</summary>
        public double Radius;

        /// <summary>Масса, кг.</summary>
        public double Mass;

        /// <summary>μ = G·M, м³/с².</summary>
        public double GravParameter;

        /// <summary>Сидерический период вращения, с.</summary>
        public double RotationPeriod;

        /// <summary>Повёрнуто к родителю одной стороной.</summary>
        public bool TidallyLocked;

        /// <summary>Радиус сферы влияния, м. У светила она бесконечна - ноль или бесконечность.</summary>
        public double SphereOfInfluence;

        public bool Atmosphere;

        /// <summary>Граница атмосферы, м.</summary>
        public double AtmosphereDepth;

        /// <summary>Давление у поверхности, кПа: одна атмосфера - 101,325.</summary>
        public double SeaLevelPressure;

        public bool Oxygen;
        public bool Ocean;

        /// <summary>Есть ли твёрдая поверхность. У газовых гигантов и светила - нет.</summary>
        public bool HasSurface;

        /// <summary>Высшая точка рельефа, м, - верхняя граница с запасом, по рельефу самой игры.</summary>
        public double HighestTerrain;

        // Орбита - у всего, кроме светила.
        public double SemiMajorAxis;
        public double Eccentricity;

        /// <summary>Наклонение, градусы.</summary>
        public double Inclination;

        /// <summary>Период обращения, с.</summary>
        public double OrbitalPeriod;

        /// <summary>Названия спутников - в порядке удаления от тела.</summary>
        public List<string> Moons = new List<string>();

        /// <summary>Названия биомов - без мини-биомов космического центра.</summary>
        public List<string> Biomes = new List<string>();

        /// <summary>Множитель науки на поверхности. Ноль - игра его не задала.</summary>
        public double LandedScience;

        /// <summary>Граница «высоко в космосе», м, - выше неё другая наука.</summary>
        public double SpaceHighAltitude;

        /// <summary>Граница «высоко в атмосфере», м. Ноль - атмосферы нет.</summary>
        public double FlyingHighAltitude;

        /// <summary>Описание тела в самой игре - на языке игры. Пусто, если игра его не дала.</summary>
        public string GameDescription;
    }
}
