using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что делает автопилот стыковки.</summary>
    public enum DockingStage
    {
        /// <summary>За плоскостью узла цели и близко к оси - отойти вбок, за габарит цели.</summary>
        Back,

        /// <summary>За габаритом цели - пройти вперёд, за плоскость её узла.</summary>
        Around,

        /// <summary>Перед узлом - встать на его ось на расстоянии ожидания.</summary>
        Align,

        /// <summary>На оси - подходить к узлу, к касанию медленнее.</summary>
        Approach,
    }

    /// <summary>
    /// Стыковка вкладки Kerb Maneuvers (2026-10-30): своим стыковочным узлом -
    /// к узлу цели, ось к оси, двигателями ориентации.
    /// Здесь - какую относительную скорость держать: своего узла относительно
    /// узла цели, по тому, где он сейчас. Ось узла цели смотрит из узла наружу;
    /// «спереди» - по ней, «сбоку» - поперёк.
    /// </summary>
    public static class Docking
    {
        /// <summary>Подход по оси - не быстрее, м/с.</summary>
        public const double MaxSpeed = 1.0;

        /// <summary>Отход, обход и выход на ось - не быстрее, м/с. Было 0,5, столько же, как подход - с 2026-11-03, просьба автора.</summary>
        public const double SideSpeed = 1.0;

        /// <summary>Скорость у самого касания, м/с: узлы сцепляются мягко.</summary>
        public const double ContactSpeed = 0.1;

        /// <summary>
        /// Торможение профиля скорости - доля ускорения двигателей ориентации (<see cref="RcsAuthority"/>), м/с², но не
        /// больше <see cref="MaxBrake"/> (2026-12-08, жалоба автора: «часто ведёт со скоростью ~0,2 м/с, ограничение 1 м/с»).
        /// Прежде подход шёл по 0,1 + 0,05 м/с на метр, то есть 1 м/с только с 18 м и 0,2 м/с в 2 м, а на ось и к
        /// расстоянию ожидания - по 0,2 м/с на метр: с 1 м - 0,2 м/с, дальше всё медленнее. Профиль был рассчитан на
        /// самые слабые двигатели, 0,05 м/с², и сильным ничего не давал. Половина - запас: вторая половина гасит
        /// ошибку скорости и качание узла.
        /// </summary>
        public const double BrakeShare = 0.5;

        /// <summary>
        /// Торможение профиля - не больше, м/с²: у сильных двигателей иначе к самому касанию скорость не успевала бы
        /// упасть (12 м/с² - 1 м/с за 0,1 м до узла). С 0,1 подход в 5,5 м - 1 м/с, в 2 м - 0,56, в 1 м - 0,33.
        /// </summary>
        public const double MaxBrake = 0.1;

        /// <summary>
        /// Последние сантиметры до оси и до точки ожидания - не быстрее стольких м/с на метр: тормозной путь там короче
        /// запаздывания двигателей (<see cref="RcsTime"/>), и без этой границы аппарат проскакивал бы ось.
        /// </summary>
        public const double FineGain = 0.5;

        /// <summary>
        /// Последние столько метров перед узлом - скорость касания <see cref="ContactSpeed"/>, м. Двигатели отстают от
        /// профиля на торможение × <see cref="RcsTime"/>, и без этого участка модель касалась на 0,16-0,21 м/с вместо 0,1.
        /// </summary>
        public const double ContactZone = 0.5;

        /// <summary>На оси - ближе этого к ней, м, и ещё 5 % расстояния до узла.</summary>
        public const double AxisTolerance = 0.2;
        public const double AxisCone = 0.05;

        /// <summary>Ближе этого перед узлом, м, - уже не «перед», а рядом с плоскостью узла.</summary>
        public const double FrontMargin = 1.0;

        /// <summary>
        /// Расстояние ожидания перед узлом - не меньше, м. Дальше него аппарат
        /// выходит на ось, двигаясь и к узлу; ближе - выравнивается на месте:
        /// отходить назад незачем, это лишнее топливо (2026-10-30, по замечанию
        /// автора: отход на 100–150 м перед подходом тратит монотопливо).
        /// </summary>
        public const double MinStandoff = 10.0;

        /// <summary>Ближе этого перед узлом, м, выравниваться тесно - отойти до него, не дальше.</summary>
        public const double AlignMin = 5.0;

        /// <summary>
        /// Сбоку от цели, за её габаритом, обходить вперёд до этой доли
        /// расстояния ожидания: поперёк оси аппарат идёт уже перед узлом, а не
        /// вдоль самой цели.
        /// </summary>
        public const double AroundShare = 0.8;

        /// <summary>Разница скоростей гасится двигателями ориентации за столько секунд.</summary>
        public const double RcsTime = 0.5;

        /// <summary>Разницу скоростей меньше этой по оси двигатели ориентации не трогают, м/с: иначе монотопливо уходит на дрожь.</summary>
        public const double RcsDeadband = 0.02;

        /// <summary>
        /// Команда двигателям ориентации по оси - не меньше этой доли (2026-11-04). По IL <c>ModuleRCS</c> ввод по оси меньше
        /// 0,05 - ноль (<c>Update</c>), сопло с долей до 0,05 не работает (<c>CalculateThrust</c>), а доля сопла - ещё и
        /// проекция ввода на него. Без этой границы слабая команда просто не исполнялась: лёгкий аппарат с сильными
        /// двигателями не гасил разницу до 0,025 м/с на каждый м/с² их ускорения. С 0,1 ввод работает при любом
        /// направлении: блоки через 60° по кольцу дают проекцию не меньше 0,6.
        /// </summary>
        public const double RcsMinShare = 0.1;

        /// <summary>
        /// Ускорение двигателей ориентации по одной оси, м/с²: их тяга, кН, по четверти на ось, на массу, т (0 - нет
        /// массы). Считать только работающие сопла: у блока с вариантами в модели лежат сопла всех вариантов (RV-105 из
        /// ReStock: 18, работают 4 - <c>ModuleRCS.FixedUpdate</c> пропускает неактивные). С 2026-11-04; до этого сюда шли
        /// все, у «Дюна-down-up-module-v2» вышло 4,91 м/с² вместо 1,09 - команды впятеро слабее нужных.
        /// </summary>
        public static double RcsAuthority(double thrust, double mass)
        {
            return mass > 0.0 ? thrust / 4.0 / mass : 0.0;
        }

        /// <summary>
        /// Команда двигателям ориентации по одной оси, −1…1: разница скоростей <paramref name="error"/>, м/с, на их ускорение
        /// <paramref name="authority"/>, м/с², за <see cref="RcsTime"/>. Меньше <see cref="RcsDeadband"/> - ноль, иначе не
        /// слабее <see cref="RcsMinShare"/>.
        /// </summary>
        public static double RcsShare(double error, double authority)
        {
            double size = Math.Abs(error);
            if (size < RcsDeadband || authority <= 0.0)
            {
                return 0.0;
            }
            return Math.Sign(error) * Math.Min(1.0, Math.Max(RcsMinShare, size / (authority * RcsTime)));
        }

        /// <summary>Торможение профиля скорости при ускорении двигателей ориентации <paramref name="authority"/>, м/с².</summary>
        public static double Brake(double authority)
        {
            return Math.Max(0.0, Math.Min(MaxBrake, BrakeShare * authority));
        }

        /// <summary>
        /// Скорость подхода в <paramref name="axial"/> метрах перед узлом: успеть сбросить до <see cref="ContactSpeed"/>
        /// за <see cref="ContactZone"/> до касания с торможением <see cref="Brake"/>, не быстрее <see cref="MaxSpeed"/>.
        /// </summary>
        public static double ApproachSpeed(double axial, double authority)
        {
            double speed = Math.Sqrt(ContactSpeed * ContactSpeed + 2.0 * Brake(authority) * Math.Max(0.0, axial - ContactZone));
            return Math.Max(ContactSpeed, Math.Min(MaxSpeed, speed));
        }

        /// <summary>
        /// Скорость к точке в <paramref name="distance"/> метрах, где надо встать: успеть остановиться с торможением
        /// <see cref="Brake"/>, у самой точки - <see cref="FineGain"/>, не быстрее <paramref name="most"/>.
        /// </summary>
        public static double Toward(double distance, double authority, double most)
        {
            double d = Math.Max(0.0, distance);
            return Math.Min(most, Math.Min(Math.Sqrt(2.0 * Brake(authority) * d), FineGain * d));
        }

        /// <summary>Насколько можно отойти от оси и ещё подходить, м.</summary>
        public static double Tolerance(double axial)
        {
            return AxisTolerance + AxisCone * Math.Max(0.0, axial);
        }

        /// <summary>
        /// Нужная скорость своего узла относительно узла цели:
        /// <list type="bullet">
        /// <item>на оси и не за узлом - подход: по оси к узлу со скоростью
        /// <see cref="ApproachSpeed"/>, сбоку - к оси;</item>
        /// <item>перед узлом - выйти на ось, не быстрее <see cref="SideSpeed"/>:
        /// дальше расстояния ожидания <paramref name="standoff"/> - заодно к
        /// нему, ближе <see cref="AlignMin"/> - отойти до него, между ними -
        /// на месте. «Перед узлом» - дальше <see cref="FrontMargin"/> внутри
        /// габарита цели <paramref name="clear"/> и дальше
        /// <see cref="AroundShare"/> ожидания за ним: сбоку от цели поперёк оси
        /// идём не вдоль самой цели;</item>
        /// <item>у плоскости узла или за ней, ближе к оси, чем габарит цели, -
        /// отойти вбок;</item>
        /// <item>за габаритом - пройти вперёд.</item>
        /// </list>
        /// </summary>
        /// <param name="offset">Свой узел минус узел цели, м.</param>
        /// <param name="facing">Ось узла цели - из него наружу.</param>
        /// <param name="authority">Ускорение двигателей ориентации по оси, м/с² (<see cref="RcsAuthority"/>): по нему торможение профиля (<see cref="Brake"/>).</param>
        public static Vec3 Desired(Vec3 offset, Vec3 facing, double standoff, double clear, double authority,
            out DockingStage stage, out double axial, out double lateral)
        {
            Vec3 f = facing / facing.Length;
            axial = Vec3.Dot(offset, f);
            Vec3 side = offset - f * axial;
            lateral = side.Length;

            if (axial > -0.5 && lateral <= Tolerance(axial))
            {
                stage = DockingStage.Approach;
                return f * -ApproachSpeed(axial, authority) - ToAxis(side, lateral, authority);
            }
            bool inside = lateral < clear;
            if (axial > FrontMargin && (inside || axial >= AroundShare * standoff))
            {
                stage = DockingStage.Align;
                double along = axial > standoff ? -Toward(axial - standoff, authority, SideSpeed)
                    : axial < AlignMin ? Toward(AlignMin - axial, authority, SideSpeed) : 0.0;
                // Каждая часть не быстрее предела, чтобы одна не ждала другую, и вместе тоже: иначе наискось 1,4 м/с.
                return Limit(f * along - ToAxis(side, lateral, authority), SideSpeed);
            }
            if (inside)
            {
                stage = DockingStage.Back;
                return Outward(side, f) * SideSpeed;
            }
            stage = DockingStage.Around;
            return f * SideSpeed;
        }

        /// <summary>
        /// Ошибка крена, градусы, от −180 до 180 (2026-11-02): на сколько
        /// нынешний поворот довёрнут вокруг носа относительно нужного - после
        /// того как нос кратчайшим путём пришёл к нужному. Положительная -
        /// поворот на этот угол вокруг носа ведёт от нужной «спины» к нынешней.
        /// Поэтому разворот носа её не меняет, а эйлеров угол игры у большого
        /// разворота меняется: разность поворотов на 90° вокруг оси между
        /// тангажом и рысканием даёт «крен» 45°, хотя вокруг носа аппарат не
        /// поворачивался. Нос строго обратно - кратчайшего пути нет, ноль.
        /// Все векторы единичные.
        /// </summary>
        /// <param name="up">Нынешний нос.</param>
        /// <param name="forward">Нынешняя «спина» - поперёк носа.</param>
        /// <param name="wantUp">Нужный нос.</param>
        /// <param name="wantForward">Нужная «спина».</param>
        public static double RollError(Vec3 up, Vec3 forward, Vec3 wantUp, Vec3 wantForward)
        {
            double cos = Vec3.Dot(up, wantUp);
            if (cos <= -1.0 + 1e-9)
            {
                return 0.0;
            }
            // Кратчайший поворот от up к wantUp: x + k × x + k × (k × x) / (1 + cos), k = up × wantUp.
            Vec3 k = Vec3.Cross(up, wantUp);
            Vec3 across = Vec3.Cross(k, forward);
            Vec3 swung = forward + across + Vec3.Cross(k, across) / (1.0 + cos);
            return Math.Atan2(Vec3.Dot(wantUp, Vec3.Cross(wantForward, swung)), Vec3.Dot(wantForward, swung))
                   * 180.0 / Math.PI;
        }

        /// <summary>Скорость к оси узла цели - против смещения <paramref name="side"/> длиной <paramref name="lateral"/> (<see cref="Toward"/>), со знаком от оси.</summary>
        private static Vec3 ToAxis(Vec3 side, double lateral, double authority)
        {
            return lateral > 1e-9 ? side * (Toward(lateral, authority, SideSpeed) / lateral) : new Vec3();
        }

        /// <summary>Вектор не длиннее <paramref name="most"/>.</summary>
        private static Vec3 Limit(Vec3 v, double most)
        {
            double length = v.Length;
            return length > most ? v * (most / length) : v;
        }

        /// <summary>Вбок от оси: по нынешнему смещению, а на самой оси - любой перпендикуляр.</summary>
        private static Vec3 Outward(Vec3 side, Vec3 facing)
        {
            double length = side.Length;
            if (length > 1e-3)
            {
                return side / length;
            }
            Vec3 any = Math.Abs(facing.X) < 0.9 ? new Vec3(1.0, 0.0, 0.0) : new Vec3(0.0, 1.0, 0.0);
            Vec3 across = any - facing * Vec3.Dot(any, facing);
            return across / across.Length;
        }
    }
}
