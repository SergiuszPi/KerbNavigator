using System;
using KerbNavigator.Domain.PathFinder;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Значения Δv, посчитанные по данным самой игры.
    /// <para>
    /// Что здесь берётся у KSP, а что считается: гравитационные параметры,
    /// радиусы, сферы влияния, атмосферы и орбиты приходят из игры; скорости
    /// на орбитах и взаимное наклонение - из класса <c>Orbit</c>. Формулы
    /// перелётов приходится считать самим: API «сколько Δv от A до B» у игры
    /// нет и быть не может.
    /// </para>
    /// <para>
    /// Поэтому независимость здесь во ВХОДНЫХ данных, а не в математике.
    /// Настоящая проверка - сравнить результат со стоковой картой Δv:
    /// см. DEVELOPMENT.md §8.4.
    /// </para>
    /// </summary>
    public sealed class KspDeltaVSource : IDeltaVSource
    {
        private readonly IBodySet _bodies;

        /// <summary>
        /// Использовать выверенные значения карты там, где они есть.
        /// <para>
        /// Выключается для второго экземпляра, который выгрузка использует
        /// ради сравнения: иначе расчёт нечем проверить - карта сравнивалась
        /// бы сама с собой.
        /// </para>
        /// </summary>
        private readonly bool _useKnown;

        public KspDeltaVSource(IBodySet bodies, bool useKnown = true)
        {
            _bodies = bodies;
            _useKnown = useKnown;
        }

        /// <summary>Источник, считающий всё сам - для сверки с картой.</summary>
        public KspDeltaVSource ComputedOnly()
        {
            return new KspDeltaVSource(_bodies, false);
        }

        // -------------------------------------------------------------------
        // Орбитальная механика
        // -------------------------------------------------------------------

        /// <summary>Скорость на круговой орбите радиуса r.</summary>
        private static double CircularSpeed(double mu, double r)
        {
            return Math.Sqrt(mu / r);
        }

        /// <summary>
        /// Импульс с круговой орбиты на гиперболу с заданным избытком
        /// скорости. Учитывает эффект Оберта: жечь глубоко в колодце дешевле.
        /// </summary>
        private static double EscapeBurn(double mu, double r, double vInf)
        {
            return Math.Sqrt(vInf * vInf + 2.0 * mu / r) - CircularSpeed(mu, r);
        }

        /// <summary>
        /// Коррекция наклонения на узле: 2·v·sin(i/2). Дороже всего там, где
        /// корабль движется быстро, поэтому её делают у апоцентра.
        /// </summary>
        private static double PlaneChangeAt(double speed, double inclinationDeg)
        {
            double half = inclinationDeg * Math.PI / 360.0;
            return 2.0 * speed * Math.Sin(half);
        }

        /// <summary>Скорость в перицентре эллипса с заданными радиусами.</summary>
        private static double PeriapsisSpeed(double mu, double rPeri, double rApo)
        {
            double a = (rPeri + rApo) / 2.0;
            return Math.Sqrt(mu * (2.0 / rPeri - 1.0 / a));
        }

        private static double LowOrbitRadius(IBodyData body)
        {
            return body.Radius + body.LowOrbitAltitude();
        }

        private static CelestialBody Raw(IBodyData body)
        {
            var wrapped = body as KspBody;
            return wrapped != null ? wrapped.Raw : null;
        }

        // -------------------------------------------------------------------
        // Подъём с поверхности
        // -------------------------------------------------------------------

        /// <summary>
        /// Подъём с поверхности на низкую орбиту.
        /// <para>
        /// ЕДИНСТВЕННОЕ значение, которое игра не знает даже теоретически:
        /// оно зависит от ракеты, тяговооружённости и профиля выведения.
        /// «Правильного» числа не существует, поэтому здесь эмпирический
        /// множитель к круговой скорости у поверхности, откалиброванный по
        /// стоковой карте:
        /// </para>
        /// <para>
        /// безвоздушные 1.06 (Mun 1.017, Tylo 1.046, Dres 1.090);
        /// атмосферные - кусочно по давлению: Duna 0.07 атм → 1.494,
        /// Laythe 0.6 → 1.464, Kerbin 1.0 → 1.401, Eve 5.0 → 2.341,
        /// Jool 15.0 → 2.040. Немонотонно: у тонких атмосфер сказывается
        /// низкая тяговооружённость.
        /// </para>
        /// <para>
        /// Точность около ±5%. Это самое слабое место расчёта, и уточняется
        /// оно только замером в полёте.
        /// </para>
        /// </summary>
        public double? GroundToLow(IBodyData body)
        {
            if (!body.CanLand)
            {
                return null;
            }

            // Известное значение бьёт расчётное: для стоковых тел карта Δv
            // даёт числа из тысяч реальных полётов, и приближать их формулой,
            // которая под них же калибровалась, - заведомо хуже.
            double? known = _useKnown ? KnownDeltaV.GroundToLow(body) : null;
            if (known.HasValue)
            {
                return known.Value;
            }

            return ComputedAscent(body);
        }

        /// <summary>
        /// Расчётный подъём - для тел, которых нет в выверенной карте.
        /// Выделен отдельно, чтобы выгрузка могла показать оба значения рядом:
        /// иначе сверка с картой сравнивала бы карту саму с собой.
        /// </summary>
        public double? ComputedAscent(IBodyData body)
        {
            if (!body.CanLand)
            {
                return null;
            }

            double vSurface = CircularSpeed(body.GravParameter, body.Radius);
            double atm = AtmospheresAtSeaLevel(body);

            double factor;
            if (atm < 0.05) factor = 1.06 + 8.0 * atm;
            else if (atm <= 1.5) factor = 1.45;
            else if (atm <= 5.0) factor = 1.45 + 0.25 * (atm - 1.5);
            else factor = 2.04;

            return Math.Round(vSurface * factor / 10.0) * 10.0;
        }

        private static double AtmospheresAtSeaLevel(IBodyData body)
        {
            CelestialBody raw = Raw(body);
            if (raw == null || !raw.atmosphere)
            {
                return 0.0;
            }
            // atmospherePressureSeaLevel в килопаскалях, одна атмосфера - 101.325.
            return raw.atmospherePressureSeaLevel / 101.325;
        }

        // -------------------------------------------------------------------
        // Отлёт: низкая орбита → край сферы влияния
        // -------------------------------------------------------------------

        /// <summary>
        /// Разбиение отлёта на два этапа применяется только к планетам с
        /// атмосферой - так устроена стоковая карта Δv, и структура графа
        /// закреплена эталонными векторами. У безвоздушных планет и у всех
        /// спутников отлёт считается одним ребром.
        /// </summary>
        private bool UsesEllipticalSplit(IBodyData body)
        {
            return IsPlanet(body) && body.HasAtmosphere();
        }

        private bool IsPlanet(IBodyData body)
        {
            return _bodies.Root != null && body.ParentId == _bodies.Root.Id;
        }

        public double? LowToElliptical(IBodyData body)
        {
            double? known = _useKnown ? KnownDeltaV.LowToElliptical(body) : null;
            if (known.HasValue) return known;

            if (!UsesEllipticalSplit(body) || double.IsInfinity(body.SoiRadius))
            {
                return null;
            }

            double rLow = LowOrbitRadius(body);
            double vPeri = PeriapsisSpeed(body.GravParameter, rLow, body.SoiRadius);
            double dv = vPeri - CircularSpeed(body.GravParameter, rLow);
            return Math.Round(dv / 10.0) * 10.0;
        }

        public double? EllipticalToIntercept(IBodyData body)
        {
            double? known = _useKnown ? KnownDeltaV.EllipticalToIntercept(body) : null;
            if (known.HasValue) return known;

            if (!UsesEllipticalSplit(body) || double.IsInfinity(body.SoiRadius))
            {
                return null;
            }

            // Это ЗАХВАТ, а не разгон. Корабль подходит по гиперболе и в
            // перицентре у низкой орбиты тормозит в вытянутую орбиту с
            // апоцентром у границы сферы влияния. Следом lowToElliptical её
            // скругляет - вместе они дают полный захват.
            //
            // Раньше здесь считался импульс в апоцентре «до гиперболы», и у
            // Eve выходило 400 вместо 80. Сфера влияния не стенка: долетев до
            // её края почти без скорости, корабль уже ушёл.
            double mu = body.GravParameter;
            double rp = LowOrbitRadius(body);
            double a = (rp + body.SoiRadius) / 2.0;

            double vInf = EscapeExcess(body);
            if (double.IsNaN(vInf))
            {
                return null;
            }

            double vHyperbolic = Math.Sqrt(vInf * vInf + 2.0 * mu / rp);
            double vEllipse = Math.Sqrt(mu * (2.0 / rp - 1.0 / a));
            double dv = Math.Max(10.0, vHyperbolic - vEllipse);
            return Math.Round(dv / 10.0) * 10.0;
        }

        /// <summary>
        /// Отлёт одним этапом. Нужен избыток скорости, с которым корабль
        /// покидает сферу влияния, - а он зависит от того, куда лететь.
        /// Берётся переход Хомана до орбиты родителя (для спутников) либо до
        /// домашней планеты (для планет).
        /// </summary>
        public double? LowToIntercept(IBodyData body)
        {
            double? known = _useKnown ? KnownDeltaV.LowToIntercept(body) : null;
            if (known.HasValue) return known;

            if (UsesEllipticalSplit(body))
            {
                return null;
            }

            double vInf = EscapeExcess(body);
            if (double.IsNaN(vInf))
            {
                return null;
            }

            double dv = EscapeBurn(body.GravParameter, LowOrbitRadius(body), vInf);
            return Math.Round(dv / 10.0) * 10.0;
        }

        /// <summary>
        /// Избыток скорости при уходе из сферы влияния тела.
        /// NaN - посчитать не из чего.
        /// </summary>
        private double EscapeExcess(IBodyData body)
        {
            IBodyData parent = _bodies.ById(body.ParentId);
            if (parent == null || body.SemiMajorAxis <= 0.0)
            {
                return double.NaN;
            }

            if (IsPlanet(body))
            {
                IBodyData home = _bodies.Home;
                if (home == null || home.SemiMajorAxis <= 0.0)
                {
                    return double.NaN;
                }
                return HohmannArrivalExcess(parent, home.SemiMajorAxis, body.SemiMajorAxis);
            }

            // Спутник: перелёт с низкой орбиты родителя.
            double rParentLow = LowOrbitRadius(parent);
            return HohmannArrivalExcess(parent, rParentLow, body.SemiMajorAxis);
        }

        /// <summary>
        /// Избыток скорости при подлёте по переходу Хомана от радиуса
        /// <paramref name="rFrom"/> к <paramref name="rTo"/> вокруг
        /// <paramref name="centre"/>.
        /// </summary>
        private static double HohmannArrivalExcess(IBodyData centre,
                                                   double rFrom, double rTo)
        {
            double mu = centre.GravParameter;
            double a = (rFrom + rTo) / 2.0;
            double vAtTarget = Math.Sqrt(mu * (2.0 / rTo - 1.0 / a));
            double vCircTarget = CircularSpeed(mu, rTo);
            return Math.Abs(vAtTarget - vCircTarget);
        }

        /// <summary>
        /// Разность скоростей у стартового радиуса: |v на переходной орбите
        /// − v на круговой|.
        /// <para>
        /// ОДНА формула, два разных смысла, и путать их нельзя:
        /// </para>
        /// <para>
        /// • перелёт ВНУТРИ одной системы (к спутнику) - это уже готовый
        /// импульс, применять как есть;
        /// </para>
        /// <para>
        /// • перелёт МЕЖДУ системами (к планете) - это избыток скорости,
        /// с которым надо покинуть сферу влияния, и его ещё предстоит
        /// пересчитать в импульс у низкой орбиты через EscapeBurn.
        /// </para>
        /// <para>
        /// Смешение этих случаев давало у Mun 1060 вместо 860.
        /// </para>
        /// </summary>
        private static double HohmannDepartureBurn(IBodyData centre,
                                                   double rFrom, double rTo)
        {
            double mu = centre.GravParameter;
            double a = (rFrom + rTo) / 2.0;
            double vAtStart = Math.Sqrt(mu * (2.0 / rFrom - 1.0 / a));
            double vCircStart = CircularSpeed(mu, rFrom);
            return Math.Abs(vAtStart - vCircStart);
        }

        // -------------------------------------------------------------------
        // Связь с системой родителя
        // -------------------------------------------------------------------

        /// <summary>
        /// Спутники крупных тел заходят с эллиптической орбиты родителя,
        /// прочие - с низкой. Разделение взято из стоковой карты и закреплено
        /// векторами: у Jool и газовых гигантов OPM низкая орбита слишком
        /// дорога, чтобы через неё маршрутизировать.
        /// </summary>
        private bool ParentUsesElliptical(IBodyData moon)
        {
            IBodyData parent = _bodies.ById(moon.ParentId);
            return parent != null && UsesEllipticalSplit(parent)
                   && parent.Id != (_bodies.Home != null ? _bodies.Home.Id : null);
        }

        public double? InterceptToParentLow(IBodyData moon)
        {
            double? known = _useKnown ? KnownDeltaV.InterceptToParentLow(moon) : null;
            if (known.HasValue) return known;

            if (IsPlanet(moon) || ParentUsesElliptical(moon))
            {
                return null;
            }

            IBodyData parent = _bodies.ById(moon.ParentId);
            if (parent == null || moon.SemiMajorAxis <= 0.0)
            {
                return null;
            }

            // Перелёт целиком внутри системы родителя: из сферы влияния
            // никуда выходить не надо, поэтому импульс перехода Хомана и есть
            // ответ. Раньше он дополнительно оборачивался в EscapeBurn, будто
            // это избыток скорости на гиперболе, - двойной счёт давал у Mun
            // 1060 вместо 860.
            double rLow = LowOrbitRadius(parent);
            double dv = HohmannDepartureBurn(parent, rLow, moon.SemiMajorAxis);
            return Math.Round(dv / 10.0) * 10.0;
        }

        public double? InterceptToParentElliptical(IBodyData moon)
        {
            double? known = _useKnown ? KnownDeltaV.InterceptToParentElliptical(moon) : null;
            if (known.HasValue) return known;

            if (IsPlanet(moon) || !ParentUsesElliptical(moon))
            {
                return null;
            }

            IBodyData parent = _bodies.ById(moon.ParentId);
            if (parent == null || moon.SemiMajorAxis <= 0.0
                || double.IsInfinity(parent.SoiRadius))
            {
                return null;
            }

            // Корабль уже у родителя на почти убегающей орбите: перицентр
            // возле низкой орбиты, апоцентр у границы сферы влияния. Манёвр -
            // жечь В ПЕРИЦЕНТРЕ, опуская апоцентр до орбиты спутника.
            //
            // Эффект Оберта делает это дёшево: Tylo стоит 400 м/с, хотя
            // разность круговых скоростей там 1300. Прежняя формула считала
            // именно разность и завышала впятеро на Ike.
            double mu = parent.GravParameter;
            double rp = LowOrbitRadius(parent);

            double aArrival = (rp + parent.SoiRadius) / 2.0;
            double vArrival = Math.Sqrt(mu * (2.0 / rp - 1.0 / aArrival));

            double aTarget = (rp + moon.SemiMajorAxis) / 2.0;
            double vTarget = Math.Sqrt(mu * (2.0 / rp - 1.0 / aTarget));

            return Math.Round(Math.Abs(vArrival - vTarget) / 10.0) * 10.0;
        }

        // -------------------------------------------------------------------
        // Межпланетное пространство
        // -------------------------------------------------------------------

        /// <summary>
        /// От края сферы влияния домашней планеты до перехвата цели.
        /// <para>
        /// Карта Δv меряет эту величину как ОСТАТОК после отлётного импульса
        /// с домашней планеты, поэтому он здесь вычитается.
        /// </para>
        /// </summary>
        public double? ToTransferHub(IBodyData planet)
        {
            double? known = _useKnown ? KnownDeltaV.ToKerbolTransfer(planet) : null;
            if (known.HasValue) return known;

            if (!IsPlanet(planet) || _bodies.Home == null
                || planet.Id == _bodies.Home.Id || planet.SemiMajorAxis <= 0.0)
            {
                return null;
            }

            IBodyData home = _bodies.Home;
            IBodyData star = _bodies.Root;
            if (star == null || home.SemiMajorAxis <= 0.0)
            {
                return null;
            }

            double vInf = HohmannDepartureBurn(star, home.SemiMajorAxis,
                                                 planet.SemiMajorAxis);
            double fromLow = EscapeBurn(home.GravParameter, LowOrbitRadius(home), vInf);

            double? homeEjection = LowToElliptical(home);
            double dv = fromLow - (homeEjection ?? 0.0);
            return Math.Round(Math.Max(0.0, dv) / 10.0) * 10.0;
        }

        // -------------------------------------------------------------------
        // Коррекция наклонения
        // -------------------------------------------------------------------

        /// <summary>
        /// Максимальная коррекция наклонения при входе в систему тела.
        /// <para>
        /// Наклонение берётся у самой игры через
        /// <c>Orbit.RelativeInclination</c> - это единственное место, где
        /// стоковая карта не документирует методику, и её собственный ответ
        /// ценен как независимый.
        /// </para>
        /// </summary>
        public double PlaneChange(IBodyData body)
        {
            double? known = _useKnown ? KnownDeltaV.PlaneChange(body) : null;
            if (known.HasValue) return known.Value;

            IBodyData parent = _bodies.ById(body.ParentId);
            if (parent == null || body.SemiMajorAxis <= 0.0)
            {
                return 0.0;
            }

            double inclination = RelativeInclination(body, parent);
            if (inclination <= 0.0)
            {
                return 0.0;
            }

            // Коррекция делается на переходной орбите, у её перицентра.
            double rFrom = IsPlanet(body) && _bodies.Home != null
                ? _bodies.Home.SemiMajorAxis
                : LowOrbitRadius(parent);

            if (rFrom <= 0.0)
            {
                return 0.0;
            }

            // Коррекция считается в ПЕРИЦЕНТРЕ переходной орбиты - на самом
            // быстром её участке. Это худший случай, а карта Δv публикует
            // именно максимум, и наш диапазон идёт от нуля до него.
            //
            // Для внешних целей перицентр у точки старта, для внутренних -
            // у самой цели. Раньше здесь всегда бралась точка старта, поэтому
            // Dres и Jool совпадали, а Moho занижался втрое: к нему летят
            // ВНУТРЬ, и быстрый конец перелёта находится у него, а не у нас.
            double rTarget = body.SemiMajorAxis;
            double rPeriapsis = Math.Min(rFrom, rTarget);
            double a = (rFrom + rTarget) / 2.0;
            double speed = Math.Sqrt(parent.GravParameter * (2.0 / rPeriapsis - 1.0 / a));

            return Math.Round(PlaneChangeAt(speed, inclination) / 10.0) * 10.0;
        }

        /// <summary>
        /// Взаимное наклонение орбит. Считает игра, если объекты доступны;
        /// иначе - разность наклонений с отражением через 360°, потому что
        /// угол между плоскостями не бывает больше 180°. Это важно для
        /// ретроградных орбит вроде Thatmo с наклонением 161°.
        /// </summary>
        private double RelativeInclination(IBodyData body, IBodyData reference)
        {
            CelestialBody raw = Raw(body);
            CelestialBody rawReference = Raw(reference);

            if (raw != null && raw.orbit != null
                && rawReference != null && rawReference.orbit != null
                && IsPlanet(body))
            {
                IBodyData home = _bodies.Home;
                CelestialBody rawHome = home != null ? Raw(home) : null;
                if (rawHome != null && rawHome.orbit != null)
                {
                    return Math.Abs(Orbit.RelativeInclination(raw.orbit, rawHome.orbit));
                }
            }

            // Наклонение спутника ЗАДАНО относительно его планеты - складывать
            // с наклонением планеты нечего. Прежнее сложение давало у Pol
            // 4.25° + 1.304° = 5.554° и завышало коррекцию на треть.
            if (reference != null && body.ParentId == reference.Id)
            {
                return body.Inclination;
            }

            // Два тела на разных орбитах вокруг общего центра: худший случай -
            // узлы противоположны, наклонения складываются. Отражение через
            // 360° нужно для ретроградных орбит вроде Thatmo (161°): угол
            // между плоскостями не бывает больше 180°.
            double sum = body.Inclination + reference.Inclination;
            return Math.Min(sum, 360.0 - sum);
        }

        // -------------------------------------------------------------------
        // Прямой перелёт между спутниками
        // -------------------------------------------------------------------

        public SiblingTransfer SiblingTransfer(IBodyData a, IBodyData b)
        {
            if (a.ParentId == null || a.ParentId != b.ParentId)
            {
                return null;
            }

            IBodyData parent = _bodies.ById(a.ParentId);
            if (parent == null || a.SemiMajorAxis <= 0.0 || b.SemiMajorAxis <= 0.0)
            {
                return null;
            }

            double mu = parent.GravParameter;
            double rA = a.SemiMajorAxis;
            double rB = b.SemiMajorAxis;

            double dvAtA = HohmannDepartureBurn(parent, rA, rB);
            double dvAtB = HohmannArrivalExcess(parent, rA, rB);

            // Импульсы гасятся в колодцах самих спутников - эффект Оберта.
            double burnA = EscapeBurn(a.GravParameter, LowOrbitRadius(a), dvAtA);
            double burnB = EscapeBurn(b.GravParameter, LowOrbitRadius(b), dvAtB);

            double relInclination = RelativeInclination(a, b);
            double transferSpeed = Math.Sqrt(mu * (2.0 / rA - 2.0 / (rA + rB)));
            double planeChange = Math.Round(
                PlaneChangeAt(transferSpeed, relInclination) / 10.0) * 10.0;

            // Круговое приближение честно только для почти круговых орбит,
            // а на одной орбите переход Хомана вырождается вовсе.
            bool eccentric = Math.Max(a.Eccentricity, b.Eccentricity) > 0.1;
            bool coOrbital = Math.Abs(rA - rB) / rA < 0.01;

            return new SiblingTransfer(
                Math.Round(burnA / 10.0) * 10.0,
                Math.Round(burnB / 10.0) * 10.0,
                planeChange,
                relInclination,
                eccentric || coOrbital);
        }

        /// <summary>Синхронная орбита - только у домашней планеты.</summary>
        public double? ToSynchronous(IBodyData body)
        {
            double? known = _useKnown ? KnownDeltaV.ToKeostationary(body) : null;
            if (known.HasValue) return known;

            if (_bodies.Home == null || body.Id != _bodies.Home.Id)
            {
                return null;
            }

            CelestialBody raw = Raw(body);
            if (raw == null || raw.rotationPeriod <= 0.0)
            {
                return null;
            }

            // Радиус синхронной орбиты из третьего закона Кеплера.
            double mu = body.GravParameter;
            double period = raw.rotationPeriod;
            double rSync = Math.Pow(mu * period * period / (4.0 * Math.PI * Math.PI),
                                    1.0 / 3.0);

            double rLow = LowOrbitRadius(body);
            if (rSync <= rLow)
            {
                return null;
            }

            // Переход Хомана: разгон у низкой орбиты плюс скругление наверху.
            double a = (rLow + rSync) / 2.0;
            double vPeri = Math.Sqrt(mu * (2.0 / rLow - 1.0 / a));
            double vApo = Math.Sqrt(mu * (2.0 / rSync - 1.0 / a));

            double dv = (vPeri - CircularSpeed(mu, rLow))
                        + (CircularSpeed(mu, rSync) - vApo);
            return Math.Round(dv / 5.0) * 5.0;
        }
    }
}
