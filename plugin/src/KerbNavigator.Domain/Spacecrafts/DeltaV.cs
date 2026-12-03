using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KerbNavigator.Domain.Spacecrafts
{
    /// <summary>Ресурс на борту: сколько единиц и сколько тонн в единице.</summary>
    public sealed class ResourceAmount
    {
        public string Name;
        public double Units;

        /// <summary>Тонн на единицу. Берётся из игры, у домена своих чисел нет.</summary>
        public double Density;
    }

    /// <summary>Один компонент топливной смеси двигателя.</summary>
    public sealed class PropellantSpec
    {
        public string Name;

        /// <summary>Доля в смеси, в единицах объёма - как у игры в <c>Propellant.ratio</c>.</summary>
        public double Ratio;

        /// <summary>
        /// Тонн на единицу. Передаётся с двигателем, а не берётся из бортовых
        /// запасов: компонента может не оказаться на борту вовсе, и тогда
        /// «плотность неизвестна» нельзя путать с «компонент ничего не весит».
        /// <para>
        /// Ноль - безмассовый компонент, электричество у ионного двигателя.
        /// Он смесь НЕ ограничивает: в уравнение Циолковского не входит, а
        /// на борту восполняется панелями. Посчитай его ограничителем - и
        /// ионный аппарат с полным баком ксенона получил бы Δv в десятки раз
        /// меньше настоящей, потому что аккумулятор пуст за минуту работы.
        /// </para>
        /// </summary>
        public double Density;

        /// <summary>
        /// Забортный компонент: воздух. На борту его нет, и двигатель,
        /// которому он нужен, в вакууме не работает вовсе.
        /// </summary>
        public bool IgnoreForIsp;
    }

    public sealed class EngineSpec
    {
        /// <summary>Тяга в вакууме, кН, с учётом ограничителя тяги.</summary>
        public double ThrustVac;

        /// <summary>Удельный импульс в вакууме, с.</summary>
        public double IspVac;

        public List<PropellantSpec> Propellants;
    }

    /// <summary>Откуда взялось число. Определяет, писать ли «≈» и что сказать в подсказке.</summary>
    public enum DeltaVSource
    {
        /// <summary>Стоковый калькулятор игры: судно загружено, число точное.</summary>
        Stock,

        /// <summary>
        /// Наша оценка. Один набор двигателей на одном топливе - для зонда,
        /// станции или посадочного модуля это и есть правильное число.
        /// </summary>
        OneGroup,

        /// <summary>
        /// Наша оценка при нескольких разных двигателях или топливах. Порядок
        /// их работы из сохранения не восстановить, число приблизительное.
        /// </summary>
        SeveralGroups,

        /// <summary>Только воздушно-реактивные двигатели: в вакууме Δv нет.</summary>
        JetOnly,

        /// <summary>Нет двигателей или нет топлива.</summary>
        Nothing,
    }

    public sealed class DeltaVEstimate
    {
        public double Dv;
        public DeltaVSource Source;

        /// <summary>Стоит ли писать «≈» перед числом.</summary>
        public bool Approximate
        {
            get { return Source == DeltaVSource.OneGroup || Source == DeltaVSource.SeveralGroups; }
        }
    }

    /// <summary>
    /// Оценка запаса Δv по снимку судна.
    /// <para>
    /// Нужна потому, что стоковый калькулятор игры считает только по настоящим
    /// деталям, а у судна, которого нет рядом с игроком, деталей нет - есть
    /// снимок в файле сохранения. А в списке аппаратов выгружено почти всё.
    /// </para>
    /// <para>
    /// ЧЕГО ЗДЕСЬ ПРИНЦИПИАЛЬНО НЕТ: разбивки по ступеням. Порядок работы
    /// ступеней в снимке не сохраняется, и восстановить его догадками - значит
    /// показать уверенное неверное число. Поэтому считается один приём: всё
    /// доступное топливо через уравнение Циолковского. Для зонда, станции,
    /// ровера и посадочного модуля на орбите это ровно правильный ответ - у
    /// них одна ступень и осталась. Для недолетевшей многоступенчатой ракеты
    /// число будет завышено, и об этом говорит <see cref="DeltaVSource"/>.
    /// </para>
    /// </summary>
    public static class DeltaV
    {
        /// <param name="dryMass">Сухая масса всех деталей, т.</param>
        /// <param name="onboard">Ресурсы на борту. Повторы по имени складываются.</param>
        /// <param name="engines">Двигатели с учётом ограничителей тяги.</param>
        /// <param name="g0">
        /// Ускорение, которым игра переводит удельный импульс в скорость
        /// истечения, - <c>PhysicsGlobals.GravitationalAcceleration</c>. Своей
        /// константы домен не держит: у игры 9.81, а не 9.80665, и расходиться
        /// с ней на этом нельзя.
        /// </param>
        public static DeltaVEstimate Vacuum(double dryMass, IList<ResourceAmount> onboard,
            IList<EngineSpec> engines, double g0)
        {
            var result = new DeltaVEstimate { Dv = 0.0, Source = DeltaVSource.Nothing };
            if (engines == null || engines.Count == 0)
            {
                return result;
            }

            var units = new Dictionary<string, double>();
            double mass = dryMass;

            if (onboard != null)
            {
                foreach (ResourceAmount res in onboard)
                {
                    if (res == null || string.IsNullOrEmpty(res.Name) || res.Units <= 0.0)
                    {
                        continue;
                    }

                    double have;
                    units.TryGetValue(res.Name, out have);
                    units[res.Name] = have + res.Units;
                    mass += res.Units * res.Density;
                }
            }

            List<Group> groups = Groups(engines);
            if (groups.Count == 0)
            {
                // Все двигатели воздушно-реактивные: топливо есть, а толку в
                // вакууме нет. Это не «не смогли посчитать», а осмысленный
                // ответ, и подсказка скажет именно его.
                result.Source = DeltaVSource.JetOnly;
                return result;
            }

            // Главный двигатель первым. Порядок влияет на результат, и
            // угадывать его нечем: в снимке нет ни ступеней, ни истории.
            // Самый тяговитый работает первым в подавляющем большинстве
            // настоящих кораблей.
            groups.Sort(delegate(Group a, Group b) { return b.Thrust.CompareTo(a.Thrust); });

            int used = 0;
            foreach (Group group in groups)
            {
                double burned = Consume(group, units);
                if (burned <= 0.0 || mass - burned <= 0.0)
                {
                    continue;
                }

                result.Dv += group.Isp * g0 * Math.Log(mass / (mass - burned));
                mass -= burned;
                used++;
            }

            if (used == 0)
            {
                result.Source = DeltaVSource.Nothing;
            }
            else
            {
                result.Source = used == 1 ? DeltaVSource.OneGroup : DeltaVSource.SeveralGroups;
            }
            return result;
        }

        /// <summary>
        /// Сколько тонн смеси двигатель сможет сжечь, с вычетом из общего
        /// запаса. Ограничитель - самый дефицитный компонент: топливо без
        /// окислителя так и останется в баке. Безмассовые компоненты не
        /// ограничивают, см. <see cref="PropellantSpec.Density"/>.
        /// </summary>
        private static double Consume(Group group, Dictionary<string, double> units)
        {
            double mixUnits = double.MaxValue;
            double massPerMix = 0.0;

            foreach (PropellantSpec p in group.Propellants)
            {
                if (p.Ratio <= 0.0 || p.Density <= 0.0)
                {
                    continue;
                }

                double have;
                units.TryGetValue(p.Name, out have);
                double possible = have / p.Ratio;
                if (possible < mixUnits)
                {
                    mixUnits = possible;
                }
                massPerMix += p.Ratio * p.Density;
            }

            if (mixUnits <= 0.0 || mixUnits == double.MaxValue || massPerMix <= 0.0)
            {
                return 0.0;
            }

            foreach (PropellantSpec p in group.Propellants)
            {
                if (p.Ratio <= 0.0 || p.Density <= 0.0)
                {
                    continue;
                }
                double have;
                units.TryGetValue(p.Name, out have);
                units[p.Name] = have - mixUnits * p.Ratio;
            }

            return mixUnits * massPerMix;
        }

        /// <summary>
        /// Двигатели, собранные по одинаковому топливу: тяга складывается,
        /// удельный импульс берётся средним по тяге - так же, как считает
        /// стоковый калькулятор для одной ступени.
        /// <para>
        /// Воздушно-реактивные выбрасываются целиком: в вакууме им нечем
        /// дышать, а <c>atmosphereCurve</c> при нулевом давлении выдаёт число,
        /// которое к делу не относится.
        /// </para>
        /// </summary>
        private static List<Group> Groups(IList<EngineSpec> engines)
        {
            var byMix = new Dictionary<string, Group>();

            foreach (EngineSpec engine in engines)
            {
                if (engine == null || engine.Propellants == null
                    || engine.ThrustVac <= 0.0 || engine.IspVac <= 0.0)
                {
                    continue;
                }

                var mix = new List<PropellantSpec>();
                bool airBreathing = false;
                foreach (PropellantSpec p in engine.Propellants)
                {
                    if (p == null || string.IsNullOrEmpty(p.Name))
                    {
                        continue;
                    }
                    if (p.IgnoreForIsp)
                    {
                        airBreathing = true;
                        continue;
                    }
                    mix.Add(p);
                }

                if (airBreathing || mix.Count == 0)
                {
                    continue;
                }

                mix.Sort(delegate(PropellantSpec a, PropellantSpec b)
                {
                    return string.CompareOrdinal(a.Name, b.Name);
                });

                var key = new StringBuilder();
                foreach (PropellantSpec p in mix)
                {
                    key.Append(p.Name).Append(':')
                       .Append(p.Ratio.ToString("R", CultureInfo.InvariantCulture))
                       .Append(';');
                }

                Group group;
                string k = key.ToString();
                if (!byMix.TryGetValue(k, out group))
                {
                    group = new Group { Propellants = mix };
                    byMix[k] = group;
                }

                group.Thrust += engine.ThrustVac;
                group.ThrustOverIsp += engine.ThrustVac / engine.IspVac;
            }

            var result = new List<Group>();
            foreach (Group group in byMix.Values)
            {
                if (group.Thrust > 0.0 && group.ThrustOverIsp > 0.0)
                {
                    result.Add(group);
                }
            }
            return result;
        }

        private sealed class Group
        {
            public List<PropellantSpec> Propellants;
            public double Thrust;
            public double ThrustOverIsp;

            /// <summary>Средний по тяге удельный импульс группы.</summary>
            public double Isp
            {
                get { return Thrust / ThrustOverIsp; }
            }
        }
    }
}
