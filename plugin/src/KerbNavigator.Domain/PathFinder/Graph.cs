using System;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>
    /// Орбитальное состояние. Порт NodeKind из site/src/domain/graph.ts -
    /// имена совпадают намеренно, чтобы эталонные векторы читались одинаково
    /// обеими реализациями.
    /// </summary>
    public enum NodeKind
    {
        /// <summary>На поверхности.</summary>
        Surface,
        /// <summary>Низкая круговая орбита.</summary>
        Low,
        /// <summary>Эллиптическая орбита до края сферы влияния.</summary>
        Elliptical,
        /// <summary>Точка перехвата - в сфере влияния родителя, но ещё не захвачен.</summary>
        Intercept,
        /// <summary>Синхронная орбита. Только домашняя планета.</summary>
        Keostationary,

        /// <summary>
        /// Общий узел межпланетного пространства - единственный экземпляр,
        /// см. <see cref="NodeId.TransferHub"/>.
        /// </summary>
        Transfer
    }

    /// <summary>Тип манёвра. Определяет формулировку строки в таблице.</summary>
    public enum ManeuverKind
    {
        /// <summary>Подъём с поверхности на орбиту.</summary>
        Ascent,
        /// <summary>Спуск с орбиты на поверхность.</summary>
        Descent,
        /// <summary>Разгон на отлёт, подъём апоцентра.</summary>
        Ejection,
        /// <summary>Торможение для захвата в сферу влияния.</summary>
        Capture,
        /// <summary>Скругление орбиты.</summary>
        Circularize,
        /// <summary>Межпланетный перелёт.</summary>
        Transfer,
        /// <summary>
        /// Переход между орбитами одного тела - например на кеосинхронную.
        /// В JSON пишется как <c>orbit-raise</c>.
        /// </summary>
        OrbitRaise,
        /// <summary>
        /// Коррекция наклонения. Всегда отдельным шагом.
        /// В JSON пишется как <c>plane-change</c>.
        /// </summary>
        PlaneChange,

        /// <summary>
        /// Разгон на перелёт к другой планете: отлёт и межпланетный перелёт
        /// одним импульсом у низкой орбиты, вместе с поворотом плоскости.
        /// Граф его не строит - шаг собирает <see cref="TransferWindows"/>
        /// из шагов карты Δv. В эталонных векторах сайта его нет.
        /// </summary>
        TransferBurn
    }

    /// <summary>
    /// Узел графа: тело плюс орбитальное состояние.
    /// Структура, а не строка - в C# это дешевле и типобезопаснее, чем
    /// строковые идентификаторы вида "kerbin:low" в TypeScript.
    /// </summary>
    public struct NodeId : IEquatable<NodeId>
    {
        public readonly string BodyId;
        public readonly NodeKind Kind;

        public NodeId(string bodyId, NodeKind kind)
        {
            BodyId = bodyId;
            Kind = kind;
        }

        /// <summary>
        /// Общий узел межпланетного пространства.
        /// <para>
        /// Идентификатор обязан совпадать с TypeScript: там это строковая
        /// константа <c>'system:transfer'</c>. Расхождение поймали эталонные
        /// векторы ещё до начала порта - C# строил <c>*transfer:intercept</c>.
        /// </para>
        /// </summary>
        public static readonly NodeId TransferHub = new NodeId("system", NodeKind.Transfer);

        public bool IsTransferHub
        {
            get { return Kind == NodeKind.Transfer; }
        }

        public bool Equals(NodeId other)
        {
            return string.Equals(BodyId, other.BodyId, StringComparison.Ordinal) && Kind == other.Kind;
        }

        public override bool Equals(object obj)
        {
            return obj is NodeId && Equals((NodeId)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((BodyId != null ? BodyId.GetHashCode() : 0) * 397) ^ (int)Kind;
            }
        }

        /// <summary>Формат совпадает с TypeScript: "kerbin:low".</summary>
        public override string ToString()
        {
            return BodyId + ":" + Kind.ToString().ToLowerInvariant();
        }
    }

    /// <summary>
    /// Ребро графа - один манёвр. Ненаправленное по стоимости, но
    /// направленное по смыслу: подъём и спуск это одно ребро, пройденное
    /// в разные стороны.
    /// </summary>
    public sealed class Edge
    {
        /// <summary>Конец, который «ниже» - ближе к поверхности или к центральному телу.</summary>
        public NodeId A { get; private set; }

        /// <summary>Конец, который «выше».</summary>
        public NodeId B { get; private set; }

        /// <summary>Стоимость манёвра, м/с. Одинакова в обе стороны.</summary>
        public double Dv { get; private set; }

        /// <summary>Название манёвра при движении A → B.</summary>
        public ManeuverKind Up { get; private set; }

        /// <summary>Название манёвра при движении B → A.</summary>
        public ManeuverKind Down { get; private set; }

        /// <summary>В чьей системе происходит манёвр.</summary>
        public string BodyId { get; private set; }

        /// <summary>
        /// Можно ли заменить манёвр B → A аэродинамическим торможением.
        /// Только для тел с атмосферой.
        /// </summary>
        public bool AerobrakeableDown { get; private set; }

        /// <summary>
        /// Максимальная цена коррекции наклонения при прохождении ребра, м/с.
        /// Выносится в маршрут ОТДЕЛЬНЫМ шагом, а не прибавляется к Dv:
        /// это единственный источник диапазонов «от–до».
        /// </summary>
        public double PlaneChange { get; private set; }

        /// <summary>Ребро даёт лишь приблизительную оценку.</summary>
        public bool Approximate { get; private set; }

        /// <summary>
        /// Разбивка составного ребра. null - ребро обычное, один манёвр.
        /// Прямой перелёт между спутниками разворачивается в отлёт, коррекцию
        /// и захват в трёх разных местах.
        /// </summary>
        public SiblingTransfer Breakdown { get; private set; }

        /// <summary>Ребро разворачивается в несколько манёвров.</summary>
        public bool Composite
        {
            get { return Breakdown != null; }
        }

        /// <summary>
        /// Идентификатор вида «a-&gt;b». Формат обязан совпадать с TypeScript:
        /// по нему сверяются эталонные векторы.
        /// </summary>
        public string Id
        {
            get { return A + "->" + B; }
        }

        public Edge(NodeId a, NodeId b, double dv, ManeuverKind up, ManeuverKind down,
                    string bodyId, bool aerobrakeableDown, double planeChange = 0.0,
                    bool approximate = false, SiblingTransfer breakdown = null)
        {
            A = a;
            B = b;
            Dv = dv;
            Up = up;
            Down = down;
            BodyId = bodyId;
            AerobrakeableDown = aerobrakeableDown;
            PlaneChange = planeChange;
            Approximate = approximate;
            Breakdown = breakdown;
        }

        /// <summary>Второй конец относительно заданного узла.</summary>
        public NodeId OtherEnd(NodeId from)
        {
            return A.Equals(from) ? B : A;
        }

        /// <summary>Манёвр при выходе из узла <paramref name="from"/>.</summary>
        public ManeuverKind ManeuverFrom(NodeId from)
        {
            return A.Equals(from) ? Up : Down;
        }

        /// <summary>Движение «вниз» - там, где может сработать аэроторможение.</summary>
        public bool IsDownward(NodeId from)
        {
            return B.Equals(from);
        }
    }
}
