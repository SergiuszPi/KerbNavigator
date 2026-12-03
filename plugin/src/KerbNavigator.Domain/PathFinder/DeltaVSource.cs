namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Источник значений Δv для рёбер графа.
    /// <para>
    /// Вынесен в отдельную зависимость намеренно. В игре его реализация
    /// считает через <c>Orbit</c> самой KSP - тогда её числа становятся
    /// НЕЗАВИСИМЫМ эталоном для формул сайта. В проверках подставляется
    /// реализация, читающая значения из shared/vectors.json: так порт графа
    /// сверяется без запуска игры.
    /// </para>
    /// <para>
    /// Если бы Δv жили прямо в <see cref="IBodyData"/>, подменить источник
    /// было бы нечем, и сверка выродилась бы в сравнение реализации с
    /// реализацией. См. DEVELOPMENT.md §8.4.
    /// </para>
    /// <para>
    /// Возврат <c>null</c> означает «такого манёвра у этого тела нет» -
    /// ребро не строится. Ноль означает «манёвр есть и он бесплатен».
    /// </para>
    /// </summary>
    public interface IDeltaVSource
    {
        /// <summary>Поверхность ↔ низкая орбита. Подъём и посадка.</summary>
        double? GroundToLow(IBodyData body);

        /// <summary>Низкая орбита ↔ эллиптическая до края сферы влияния.</summary>
        double? LowToElliptical(IBodyData body);

        /// <summary>Эллиптическая орбита ↔ перехват.</summary>
        double? EllipticalToIntercept(IBodyData body);

        /// <summary>
        /// Низкая орбита ↔ перехват. Для тел, у которых карта Δv не разбивает
        /// отлёт на два этапа.
        /// </summary>
        double? LowToIntercept(IBodyData body);

        /// <summary>Низкая ↔ синхронная орбита. Только у домашней планеты.</summary>
        double? ToSynchronous(IBodyData body);

        /// <summary>
        /// Перехват спутника ↔ низкая орбита родителя.
        /// Взаимоисключающе с <see cref="InterceptToParentElliptical"/>.
        /// </summary>
        double? InterceptToParentLow(IBodyData moon);

        /// <summary>Перехват спутника ↔ эллиптическая орбита родителя.</summary>
        double? InterceptToParentElliptical(IBodyData moon);

        /// <summary>
        /// Перехват планеты ↔ общий узел межпланетного пространства.
        /// </summary>
        double? ToTransferHub(IBodyData planet);

        /// <summary>
        /// Максимальная коррекция наклонения при входе в систему тела, м/с.
        /// Ноль - коррекция не нужна. Выносится отдельным шагом маршрута,
        /// а не прибавляется к стоимости ребра.
        /// </summary>
        double PlaneChange(IBodyData body);

        /// <summary>
        /// Прямой перелёт между двумя спутниками одной планеты.
        /// Возврат <c>null</c> - прямого перелёта нет, только через родителя.
        /// </summary>
        SiblingTransfer SiblingTransfer(IBodyData a, IBodyData b);
    }

    /// <summary>
    /// Прямой перелёт между спутниками одной планеты.
    /// <para>
    /// Это не один импульс, а три манёвра в разных местах: отлёт с орбиты
    /// первого спутника, коррекция наклонения по дороге и захват у второго.
    /// Поэтому хранится разбивка, а не только сумма - маршрут показывает их
    /// отдельными строками.
    /// </para>
    /// </summary>
    public sealed class SiblingTransfer
    {
        /// <summary>Отлёт с орбиты тела A, м/с.</summary>
        public double DvAtA { get; private set; }

        /// <summary>Захват у тела B, м/с.</summary>
        public double DvAtB { get; private set; }

        /// <summary>Суммарная стоимость, м/с.</summary>
        public double Dv
        {
            get { return DvAtA + DvAtB; }
        }

        /// <summary>Максимальная коррекция наклонения, м/с.</summary>
        public double PlaneChange { get; private set; }

        /// <summary>Взаимное наклонение орбит, градусы - для подписи шага.</summary>
        public double RelativeInclination { get; private set; }

        /// <summary>
        /// Оценка грубая: эксцентричные орбиты либо тела на одной орбите
        /// (троянская пара - переход Хомана вырождается).
        /// </summary>
        public bool Approximate { get; private set; }

        public SiblingTransfer(double dvAtA, double dvAtB, double planeChange,
                               double relativeInclination, bool approximate)
        {
            DvAtA = dvAtA;
            DvAtB = dvAtB;
            PlaneChange = planeChange;
            RelativeInclination = relativeInclination;
            Approximate = approximate;
        }
    }
}
