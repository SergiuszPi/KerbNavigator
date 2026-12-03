using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Tours
{
    /// <summary>
    /// Цель тура: тело и что с ним сделать. Пролёт и орбита - отдельным
    /// признаком: у тела над родной планетой их засчитывает уже выход из её
    /// сферы влияния.
    /// </summary>
    public struct TourTarget<T> where T : class
    {
        public readonly T Body;

        /// <summary>Пролёт или орбита - не посадка, не полёт в атмосфере, не суборбита.</summary>
        public readonly bool Passing;

        public TourTarget(T body, bool passing)
        {
            Body = body;
            Passing = passing;
        }
    }

    /// <summary>
    /// Туристы только рядом с домом (просьба 2026-10-30): тур к Минмусу, Айку
    /// и Мохо разом летит лет десять, и за всю игру таких выйдет по одному на
    /// планету, а деньги нужны сейчас. Рядом - это система родной планеты и
    /// выход из её сферы влияния: пролёт и орбита тела, вокруг которого она
    /// обращается, - у стока Кербола (вторая просьба того же дня: «вылететь из
    /// системы тяготения Кербина и тут же вернуться»).
    /// <para>
    /// Здесь - только правило. Тела приходят снаружи вместе со способом
    /// узнать центральное тело - у игры это <c>CelestialBody.referenceBody</c>,
    /// у проверок - поле.
    /// </para>
    /// </summary>
    public static class HomeTours
    {
        /// <summary>
        /// Глубже спутника спутника систем не бывает. Предел - защита от петли
        /// в чужом планетном паке, а не ограничение для настоящих систем.
        /// </summary>
        private const int MaxDepth = 8;

        /// <summary>
        /// Тело - сама родная планета, её спутник или спутник спутника: цепочка
        /// центральных тел доходит до родной раньше, чем до звезды. Звезда
        /// ссылается сама на себя - на ней цепочка и кончается.
        /// </summary>
        public static bool InHomeSystem<T>(T body, T home, Func<T, T> parent) where T : class
        {
            for (int i = 0; body != null && i < MaxDepth; i++)
            {
                if (ReferenceEquals(body, home))
                {
                    return true;
                }

                T up = parent(body);
                if (ReferenceEquals(up, body))
                {
                    return false;
                }
                body = up;
            }
            return false;
        }

        /// <summary>
        /// Тело, вокруг которого обращается родная планета: в его сферу влияния
        /// попадаешь, выйдя из её сферы. У стока - Кербол, в паке, где дом -
        /// спутник гиганта, - гигант. <c>null</c> - дом сам корень системы.
        /// </summary>
        public static T Above<T>(T home, Func<T, T> parent) where T : class
        {
            if (home == null)
            {
                return null;
            }
            T up = parent(home);
            return ReferenceEquals(up, home) ? null : up;
        }

        /// <summary>
        /// Тело можно брать в тур: оно в системе родной планеты или над ней.
        /// Что делать у тела над ней - решает <see cref="Allowed{T}"/>.
        /// </summary>
        public static bool Near<T>(T body, T home, Func<T, T> parent) where T : class
        {
            return InHomeSystem(body, home, parent)
                   || (body != null && ReferenceEquals(body, Above(home, parent)));
        }

        /// <summary>
        /// Цель годится: в системе родной планеты - любая; у тела над ней -
        /// только пролёт и орбита, их засчитывает уже выход из сферы влияния.
        /// </summary>
        public static bool Allowed<T>(TourTarget<T> target, T home, Func<T, T> parent) where T : class
        {
            if (InHomeSystem(target.Body, home, parent))
            {
                return true;
            }
            return target.Passing && target.Body != null && ReferenceEquals(target.Body, Above(home, parent));
        }

        /// <summary>
        /// Тур годится, если годятся все его цели. Тур без целей - перегрузки
        /// над Кербином - годится тоже: лететь в нём некуда.
        /// </summary>
        public static bool Fits<T>(IEnumerable<TourTarget<T>> targets, T home, Func<T, T> parent) where T : class
        {
            foreach (TourTarget<T> target in targets)
            {
                if (!Allowed(target, home, parent))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
