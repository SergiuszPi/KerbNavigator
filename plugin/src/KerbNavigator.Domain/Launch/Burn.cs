using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Разгон по узлу для «Выполнить манёвр» (2026-10-27): сколько он длится и
    /// какая тяга под конец. Начинать за время, нужное на
    /// половину Δv, - тогда узел приходится на середину разгона; последние
    /// секунды тяга убывает с остатком, чтобы не перелететь.
    /// </summary>
    public static class Burn
    {
        /// <summary>Стандартное ускорение свободного падения - для удельного импульса, м/с².</summary>
        public const double G0 = 9.80665;

        /// <summary>Остаток, при котором тяга начинает убывать, - столько даёт полная тяга за эти секунды.</summary>
        public const double Ramp = 2.0;

        /// <summary>Меньше этой доли тяга не опускается, иначе хвост тянется бесконечно.</summary>
        public const double MinThrottle = 0.05;

        /// <summary>
        /// Хвост разгона, м/с (2026-10-30): остаток меньше - разворачиваться к
        /// нему уже не стоит. Под конец направление остатка гуляет: вдоль оси
        /// его выбирает тяга, а то, что вбок, - ошибка наведения за весь
        /// разгон - остаётся и становится главным. Станция в 0,2 м/с от конца
        /// встала с остатком почти поперёк оси: тяга по углу - ноль, а SAS
        /// разворачивал её без конца. В хвосте тяга идёт по доле остатка
        /// вдоль оси, без ожидания разворота, а конец - когда вдоль оси тянуть
        /// нечего (<see cref="BurnWatch"/>).
        /// </summary>
        public const double FinalRemaining = 1.0;

        /// <summary>Ускорение времени кончается хотя бы за столько секунд до начала разгона: SAS успевает довернуть.</summary>
        public const double WarpMargin = 30.0;

        /// <summary>Скорость разворота, °/с, пока её не измерили, - как у большой станции.</summary>
        public const double DefaultTurnRate = 0.5;

        /// <summary>Во столько раз дольше разворот после ускорения, чем по средней скорости: набор и гашение вращения, доводка.</summary>
        public const double TurnReserve = 1.5;

        /// <summary>
        /// После ускорения времени столько секунд ось стоит на месте
        /// (2026-10-30): детали только что распакованного аппарата улягутся, и
        /// лишь потом SAS начнёт доворачивать. Считается от распаковки
        /// (<see cref="WarpOver"/>).
        /// </summary>
        public const double SettleTime = 5.0;

        /// <summary>
        /// Кончилось ли ускорение времени (2026-11-03): аппарат распакован, а
        /// упаковку игра снимает при кратности 1
        /// (<c>OrbitPhysicsManager.LateUpdate</c>). По индексу кратности, как
        /// прежде, рано: на ноль он падает, когда игра только начинает гасить
        /// кратность, за секунду реального времени до конца, а это
        /// (кратность + 1) / 2 с игрового, при 1000× - 500,5 с. Выдержка
        /// (<see cref="SettleTime"/>) уходила на гашение: при 5× от неё оставалось
        /// 2 с, при 10× и выше - ничего, и SAS доворачивал сразу при распаковке.
        /// </summary>
        /// <param name="elapsed">Реальных секунд с начала ускорения: первую секунду оно ещё набирается.</param>
        /// <param name="rateZero">Индекс кратности - ноль.</param>
        /// <param name="packed">Аппарат упакован.</param>
        /// <param name="late">Разгону уже пора: не распаковался - ждать дальше нельзя.</param>
        public static bool WarpOver(double elapsed, bool rateZero, bool packed, bool late)
        {
            return elapsed > 1.0 && rateZero && (!packed || late);
        }

        /// <summary>
        /// На сколько градусов аппарат уйдёт с направления за ускорение времени
        /// (2026-10-30): <paramref name="seconds"/> из него - ниже высоты, где
        /// система отсчёта вращается вместе с телом (у Кербина 100 км), а там
        /// упакованный аппарат поворачивается с планетой - за 2 000 с у
        /// Кербина (сутки 21 549 с) на 33°. Большая станция после такого
        /// ускорения не успевала довернуть за прежние 30 с. Больше 180° уйти
        /// нельзя.
        /// </summary>
        public static double FrameDrift(double seconds, double period)
        {
            if (seconds <= 0.0 || double.IsNaN(period) || Math.Abs(period) <= 0.0)
            {
                return 0.0;
            }
            return Math.Min(180.0, 360.0 * seconds / Math.Abs(period));
        }

        /// <summary>
        /// За сколько секунд до начала разгона кончить ускорение времени:
        /// <see cref="SettleTime"/> на выдержку после него, <see cref="WarpMargin"/>
        /// на доводку и разворот на угол ухода <paramref name="drift"/>° со
        /// скоростью аппарата <paramref name="turnRate"/> °/с - с запасом
        /// <see cref="TurnReserve"/>. Скорость не измерена (<c>NaN</c>) -
        /// <see cref="DefaultTurnRate"/>.
        /// </summary>
        public static double WarpLead(double drift, double turnRate)
        {
            if (double.IsNaN(drift) || drift <= 0.0)
            {
                return SettleTime + WarpMargin;
            }
            double rate = double.IsNaN(turnRate) || turnRate <= 0.0 ? DefaultTurnRate : turnRate;
            return SettleTime + WarpMargin + TurnReserve * drift / rate;
        }

        /// <summary>
        /// Ускорение до запаса (<see cref="WarpLead"/>) короче стольких секунд не
        /// начинается: аппарат ждёт начала разгона при обычном ходе времени.
        /// </summary>
        public const double WarpMinRun = 5.0;

        /// <summary>
        /// Разворот к манёвру - не раньше чем за столько секунд до его начала (2026-11-11, просьба автора). Прежде
        /// автопилоты разворачивались к манёвру сразу, даже если до него были дни, - лишнее движение. Теперь дальше
        /// этого сперва ускорение времени с нынешней осью, до этого срока, а потом разворот, успокоение и ускорение до
        /// манёвра, как прежде. Ранний разворот ничему не нужен: скорость разворота и запас ускорения меряются и на нём,
        /// в последний час.
        /// </summary>
        public const double TurnLead = 3600.0;

        /// <summary>Ускорение до <see cref="TurnLead"/> короче стольких секунд не затевается, с: тогда разворот сразу.</summary>
        public const double CoastMinRun = 300.0;

        /// <summary>
        /// Сперва ускорить время без разворота (<see cref="TurnLead"/>): до начала манёвра больше часа и ещё
        /// <see cref="CoastMinRun"/>. Срок неизвестен - нет.
        /// </summary>
        /// <param name="untilStart">Через сколько начнётся манёвр, с.</param>
        public static bool CoastFirst(double untilStart)
        {
            return untilStart > TurnLead + CoastMinRun;
        }

        /// <summary>
        /// Секунды, за которые тяга растёт от нуля до полной (2026-10-29). Без
        /// этого 8 «Мамонтов» на связке в 1 300 т давали 32 000 кН за один шаг
        /// физики - удар по всем соединениям, с которого и начиналась раскачка.
        /// </summary>
        public const double SpoolUp = 2.0;

        /// <summary>
        /// Секунды полной тяги на <paramref name="deltaV"/> м/с: по Циолковскому
        /// t = m₀·Isp·g₀/F·(1 − e^(−Δv/(Isp·g₀))). Масса - т, тяга - кН, удельный
        /// импульс - с; кН/(м/с) - это т/с, единицы сходятся. Нет тяги - <c>NaN</c>.
        /// </summary>
        public static double Duration(double deltaV, double mass, double thrust, double isp)
        {
            if (thrust <= 0.0 || isp <= 0.0 || mass <= 0.0)
            {
                return double.NaN;
            }
            double exhaust = isp * G0;
            return mass * exhaust / thrust * (1.0 - Math.Exp(-deltaV / exhaust));
        }

        /// <summary>
        /// Секунды на <paramref name="deltaV"/> м/с по ступеням подряд - как
        /// считает навбол игры (<c>NavBallBurnVector.CalculateBurnTime</c>):
        /// ступень, которой хватает, работает по Циолковскому до нужного Δv; не
        /// хватает - целиком, своё время до выгорания, а остаток достаётся
        /// следующей. Без этого время выходило по одной текущей ступени: у
        /// пяти «Носорогов», которым не хватало 75 м/с, - 2 мин 5 с вместо
        /// 3 мин 14 с навбола, потому что хвост доделывают ЯРД в 40 раз слабее.
        /// Ступеней не хватило - время их всех, <paramref name="enough"/> =
        /// <c>false</c>. Ни одной годной - <c>NaN</c>.
        /// </summary>
        /// <param name="stages">В порядке работы: текущая первой.</param>
        public static double StagedDuration(double deltaV, IList<BurnStage> stages, out bool enough)
        {
            enough = false;
            if (stages == null || stages.Count == 0)
            {
                return double.NaN;
            }

            double time = 0.0;
            double left = deltaV;
            foreach (BurnStage stage in stages)
            {
                if (left <= 0.0)
                {
                    break;
                }
                if (stage.DeltaV >= left)
                {
                    double tail = Duration(left, stage.StartMass, stage.Thrust, stage.Isp);
                    if (double.IsNaN(tail))
                    {
                        return double.NaN;
                    }
                    enough = true;
                    return time + tail;
                }
                time += stage.BurnTime;
                left -= stage.DeltaV;
            }
            enough = left <= 0.0;
            return time;
        }

        /// <summary>
        /// Доля тяги при остатке <paramref name="remaining"/> м/с и полном
        /// ускорении <paramref name="acceleration"/> м/с²: полная, пока остаток
        /// больше двух секунд полной тяги, дальше - пропорционально, но не
        /// меньше 5 %.
        /// </summary>
        public static double Throttle(double remaining, double acceleration)
        {
            if (acceleration <= 0.0 || remaining <= 0.0)
            {
                return 0.0;
            }
            return Math.Max(MinThrottle, Math.Min(1.0, remaining / (acceleration * Ramp)));
        }

        /// <summary>
        /// Тяга на следующем шаге физики: к <paramref name="target"/> от
        /// <paramref name="current"/>. Вверх - не быстрее, чем от нуля до полной
        /// за <see cref="SpoolUp"/>; вниз - сразу. Убывание и так плавное, по
        /// остатку и углу, а под конец разгона медлить нельзя - перелетим.
        /// </summary>
        public static double Rise(double current, double target, double step)
        {
            if (target <= current)
            {
                return Math.Max(0.0, target);
            }
            return Math.Min(target, Math.Max(0.0, current) + step / SpoolUp);
        }

        /// <summary>
        /// Доля тяги по уходу оси от направления разгона: до
        /// <paramref name="full"/>° - полная, дальше убывает и к
        /// <paramref name="zero"/>° - ноль. Раньше на 10° тяга обрывалась
        /// разом и разом возвращалась: на раскачивающейся связке такие толчки
        /// попадали в такт и раскачивали её сильнее.
        /// </summary>
        public static double AngleShare(double angle, double full, double zero)
        {
            if (angle <= full)
            {
                return 1.0;
            }
            if (angle >= zero)
            {
                return 0.0;
            }
            return (zero - angle) / (zero - full);
        }

        /// <summary>
        /// Разгон долгий, если за его половину аппарат у узла проходит больше
        /// этого угла, радианы: 10° - дальше направление узла в мировых осях
        /// уходит от «по ходу» на месте разгона (2026-10-30).
        /// </summary>
        public const double LongAngle = 10.0 * Math.PI / 180.0;

        /// <summary>
        /// Конец разгона - когда остаток меньше этой доли начального: дальше
        /// его рост значит, что ближе к узлу не подойти.
        /// </summary>
        public const double LateShare = 0.25;

        /// <summary>
        /// Долгий ли разгон: за половину его - <paramref name="half"/> секунд -
        /// аппарат с угловой скоростью у узла <paramref name="rate"/> (рад/с,
        /// |r × v| / r²) проходит больше <see cref="LongAngle"/>. Угловая
        /// скорость, а не доля периода: у вытянутой орбиты в перицентре аппарат
        /// за минуту проходит в десятки раз больше, чем в среднем по витку
        /// (2026-10-30, разгоны в перицентре). Нет угловой скорости - не долгий.
        /// </summary>
        public static bool IsLong(double half, double rate)
        {
            return !double.IsNaN(rate) && rate > 0.0 && half * rate > LongAngle;
        }

        /// <summary>
        /// Дольшая из двух частей разгона, с: до узла (<paramref name="before"/>)
        /// и после него, - для <see cref="IsLong"/> (2026-10-30). Узел приходится
        /// на середину Δv, а не времени. У станции первая ступень сильна, а
        /// следующие слабы: половина Δv шла 41 с до узла, а вторая - 125 с после.
        /// По части до узла разгон выходил не долгим (8° витка), тяга на
        /// неподвижную метку к концу уходила от «по ходу» на 24°, остаток
        /// разворачивался поперёк оси, и тяга вставала на ноль. Длительность
        /// неизвестна - часть до узла.
        /// </summary>
        public static double LongerSide(double before, double duration)
        {
            if (double.IsNaN(duration))
            {
                return before;
            }
            return Math.Max(before, duration - before);
        }

        /// <summary>
        /// Ступени после того, как отдано <paramref name="spent"/> м/с: выгоревшие
        /// выпадают, у начатой - меньше масса, запас и время (по Циолковскому).
        /// </summary>
        public static List<BurnStage> After(IList<BurnStage> stages, double spent)
        {
            var left = new List<BurnStage>();
            foreach (BurnStage stage in stages)
            {
                if (spent >= stage.DeltaV)
                {
                    spent -= stage.DeltaV;
                    continue;
                }
                if (spent > 0.0 && stage.Isp > 0.0)
                {
                    double time = Duration(spent, stage.StartMass, stage.Thrust, stage.Isp);
                    double mass = stage.StartMass * Math.Exp(-spent / (stage.Isp * G0));
                    left.Add(new BurnStage(stage.DeltaV - spent, Math.Max(0.0, stage.BurnTime - time), mass,
                        stage.Thrust, stage.Isp));
                    spent = 0.0;
                    continue;
                }
                left.Add(stage);
            }
            return left;
        }

        /// <summary>Удельная энергия орбиты, Дж/кг: v²/2 − μ/r. Больше нуля - незамкнутая.</summary>
        public static double Energy(Vec3 r, Vec3 v, double mu)
        {
            return 0.5 * Vec3.Dot(v, v) - mu / r.Length;
        }

        /// <summary>
        /// На сколько секунд разгон с плавным набором тяги отстаёт от
        /// мгновенного: при росте за <see cref="SpoolUp"/> - на его половину,
        /// у разгона короче - на половину самого разгона. На столько раньше
        /// он начинается и дольше длится, чтобы узел остался посередине.
        /// </summary>
        public static double SpoolLag(double duration)
        {
            if (double.IsNaN(duration) || duration <= 0.0)
            {
                return 0.0;
            }
            return 0.5 * Math.Min(duration, SpoolUp);
        }
    }

    /// <summary>Что с разгоном по узлу.</summary>
    public enum BurnVerdict
    {
        /// <summary>Идёт.</summary>
        Burning,

        /// <summary>Кончен: остаток мал или ближе к узлу уже не подойти.</summary>
        Done,

        /// <summary>Двигатели работают, а остаток не уменьшается: что-то не так, узел оставить.</summary>
        Stalled,
    }

    /// <summary>
    /// Когда разгон по узлу кончен (2026-10-30). Прежде «остаток вырос на
    /// 1 м/с выше наименьшего» значило «выполнен» в любой момент - и
    /// 20-минутный разгон станции «выполнился» с остатком 2 615 м/с из 2 667:
    /// остаток посреди долгого разгона растёт и сам по себе. Теперь:
    /// <list type="bullet">
    /// <item>остаток меньше <see cref="DoneRemaining"/> или развернулся за
    /// один шаг - узел проскочили - кончен: развернуться остаток может, только
    /// пройдя через ноль;</item>
    /// <item>остаток меньше четверти начального (<see cref="Burn.LateShare"/>)
    /// и растёт выше наименьшего на 0,2 м/с или 2 % - кончен: ближе не
    /// подойти;</item>
    /// <item>двигатели тянут больше чем на 30 %, а остаток 30 с не уменьшился
    /// хоть на 5 см/с - стоп с узлом: атмосфера, тяга не туда или не та ось;</item>
    /// <item>тяга меньше 30 % - ось далеко, ждём разворота, - а остаток
    /// 2 минуты не уменьшился (<see cref="IdleTime"/>) - тоже стоп с узлом:
    /// прежде это ожидание не кончалось;</item>
    /// <item>в хвосте (<see cref="Burn.FinalRemaining"/>) вдоль оси осталось
    /// меньше <see cref="DoneRemaining"/> - кончен: остаток вбок, разворот к
    /// нему дольше, чем он стоит, а доберёт его коррекция; остаток в хвосте
    /// 10 с не уменьшается при любой тяге - кончен, ближе не подойти. Прежде
    /// при остатке поперёк оси тяга по углу стояла на нуле, стоп её не
    /// считал (ниже 30 %), и исполнение висело без конца (2026-10-30).</item>
    /// </list>
    /// </summary>
    public sealed class BurnWatch
    {
        /// <summary>
        /// Остаток, при котором разгон кончен, м/с. Было 0,1 (до 2026-12-22): при сближении такой
        /// остаток перехода за полчаса перелёта уводил встречу на сотни метров (406 м вместо сотни у
        /// Igni-Harvester-v1), и промах добирали лишние узлы. Меньше 0,02 не нужно: минимальная тяга
        /// <see cref="Burn.MinThrottle"/> за шаг физики даёт столько же.
        /// </summary>
        public const double DoneRemaining = 0.02;

        /// <summary>Секунд работы без продвижения до стопа.</summary>
        public const double StallTime = 30.0;

        /// <summary>Продвижение - остаток меньше прежнего наименьшего хотя бы на столько, м/с.</summary>
        public const double Progress = 0.05;

        /// <summary>Тяга ниже этой доли - работой не считается: ось уходит или ступень меняется.</summary>
        public const double WorkingThrottle = 0.3;

        /// <summary>Хвост не уменьшается столько секунд при любой тяге - кончен.</summary>
        public const double FinalWait = 10.0;

        /// <summary>Продвижение в хвосте, м/с: мельче обычного, чтобы и слабый ионный двигатель его давал.</summary>
        public const double FinalProgress = 0.01;

        /// <summary>
        /// Секунд без продвижения при тяге ниже <see cref="WorkingThrottle"/> до
        /// стопа (2026-10-30). Тяга стоит на нуле, пока ось далеко от
        /// направления, и прежде такое ожидание не кончалось ничем: у станции
        /// остаток 3,18 м/с ушёл от оси, тяга встала, и исполнение ждало, пока
        /// его не остановили вручную. Две минуты хватает большой станции
        /// довернуть и на ступень, а дальше - стоп с узлом.
        /// </summary>
        public const double IdleTime = 120.0;

        private readonly double _initial;
        private double _best;
        private double _lateMin = double.PositiveInfinity;
        private double _stall;
        private double _idle;
        private double _finalBest = double.PositiveInfinity;
        private double _finalStall;
        private Vec3 _previous;
        private bool _hasPrevious;

        public BurnWatch(double initial)
        {
            _initial = initial;
            _best = initial;
        }

        /// <summary>Секунд работы без продвижения сейчас.</summary>
        public double Stall
        {
            get { return _stall; }
        }

        /// <summary>
        /// Шаг физики: остаток узла <paramref name="burn"/>, ось тяги
        /// <paramref name="facing"/> (единичная), тяга, длина шага.
        /// </summary>
        public BurnVerdict Step(Vec3 burn, Vec3 facing, double throttle, double dt)
        {
            double remaining = burn.Length;
            bool reversed = _hasPrevious && Vec3.Dot(burn, _previous) < 0.0;
            _previous = burn;
            _hasPrevious = true;
            if (remaining < DoneRemaining || reversed)
            {
                return BurnVerdict.Done;
            }

            if (remaining < Burn.FinalRemaining)
            {
                if (Vec3.Dot(burn, facing) <= DoneRemaining)
                {
                    return BurnVerdict.Done;
                }
                if (remaining < _finalBest - FinalProgress)
                {
                    _finalBest = remaining;
                    _finalStall = 0.0;
                }
                else
                {
                    _finalStall += dt;
                    if (_finalStall > FinalWait)
                    {
                        return BurnVerdict.Done;
                    }
                }
            }

            if (remaining < _best - Progress)
            {
                _best = remaining;
                _stall = 0.0;
                _idle = 0.0;
            }
            else if (throttle > WorkingThrottle)
            {
                _stall += dt;
            }
            else
            {
                _idle += dt;
            }

            if (remaining <= Burn.LateShare * _initial)
            {
                if (remaining > _lateMin + Math.Max(0.2, 0.02 * _lateMin))
                {
                    return BurnVerdict.Done;
                }
                _lateMin = Math.Min(_lateMin, remaining);
            }
            return _stall > StallTime || _idle > IdleTime ? BurnVerdict.Stalled : BurnVerdict.Burning;
        }
    }

    /// <summary>
    /// Конец долгого разгона (2026-10-30). Остаток игры для него не годится:
    /// он сравнивает скорости в момент узла, а долгий разгон сдвигает, когда
    /// аппарат туда придёт, - остаток растёт и при верной тяге. Скорость в
    /// самой точке узла - тоже: разгон по ходу за 96° до узла переносит туда
    /// перицентр, и в точке узла скорость меньше и с радиальной частью. Цель
    /// долгого разгона - орбита, и у отлёта главное в ней - энергия: она
    /// задаёт скорость выхода из сферы влияния. Поэтому:
    /// <list type="bullet">
    /// <item>узел меняет энергию заметно (больше трети того, что дал бы весь
    /// его Δv по ходу), - кончен, когда энергия дошла до плановой; не дошла,
    /// а отдано уже больше предела или 30 с работы без продвижения -
    /// стоп;</item>
    /// <item>иначе (поворот плоскости) - кончен, когда отдан весь Δv узла.</item>
    /// </list>
    /// Долгий разгон тратит больше Δv узла: энергию он набирает и там, где
    /// скорость ниже, чем в узле. Сколько - знает модель (<c>LongBurn</c>), и
    /// предел - с запасом от неё.
    /// </summary>
    public sealed class LongBurnWatch
    {
        /// <summary>Энергия меняется больше этой доли от «весь Δv по ходу» - разгон по энергии.</summary>
        public const double EnergyShare = 1.0 / 3.0;

        /// <summary>Запас предела: отдано на столько больше ожидаемого, а энергия не дошла, - стоп.</summary>
        public const double Overrun = 1.25;

        private readonly double _plan;
        private readonly double _deltaV;
        private readonly double _budget;
        private readonly bool _byEnergy;
        private readonly bool _raise;
        private double _delivered;
        private double _best;
        private double _stall;
        private double _idle;

        /// <param name="start">Удельная энергия орбиты в начале, Дж/кг.</param>
        /// <param name="plan">Удельная энергия орбиты по плану узла, Дж/кг.</param>
        /// <param name="deltaV">Δv узла, м/с.</param>
        /// <param name="speed">Скорость в начале, м/с: «весь Δv по ходу» меняет энергию на v·Δv.</param>
        /// <param name="budget">Сколько Δv можно отдать, а энергия всё не дошла, м/с, - дальше стоп.</param>
        public LongBurnWatch(double start, double plan, double deltaV, double speed, double budget)
        {
            _plan = plan;
            _deltaV = deltaV;
            _budget = budget;
            _raise = plan >= start;
            _byEnergy = Math.Abs(plan - start) > EnergyShare * speed * deltaV;
            _best = Math.Abs(plan - start);
        }

        /// <summary>Разгон кончается по энергии орбиты, а не по отданному Δv.</summary>
        public bool ByEnergy
        {
            get { return _byEnergy; }
        }

        /// <summary>Сколько отдано, м/с.</summary>
        public double Delivered
        {
            get { return _delivered; }
        }

        /// <summary>Остаток в м/с: у разгона по энергии - недостача энергии на скорость (dE = v·dv), иначе - неотданный Δv.</summary>
        public double Remaining(double energy, double speed)
        {
            if (!_byEnergy)
            {
                return Math.Max(0.0, _deltaV - _delivered);
            }
            double gap = _raise ? _plan - energy : energy - _plan;
            return Math.Max(0.0, gap) / Math.Max(1.0, speed);
        }

        /// <summary>
        /// Остаток для показа, м/с узла (2026-10-30): недостача энергии как Δv по
        /// ходу в точке узла, где скорость до разгона <paramref name="nodeSpeed"/>,
        /// - √(v² + 2·ΔE) − v. В начале разгона это Δv узла, как на навболе.
        /// <see cref="Remaining"/> делит недостачу на нынешнюю скорость, а вдали от
        /// перицентра она меньше: у станции в начале отлёта вышло 2 367 м/с при
        /// узле 1 720, будто разгон пошёл не туда, - и его остановили.
        /// </summary>
        public double Equivalent(double energy, double nodeSpeed)
        {
            if (!_byEnergy)
            {
                return Math.Max(0.0, _deltaV - _delivered);
            }
            double gap = Math.Max(0.0, _raise ? _plan - energy : energy - _plan);
            double v = Math.Max(0.0, nodeSpeed);
            return _raise
                ? Math.Sqrt(v * v + 2.0 * gap) - v
                : v - Math.Sqrt(Math.Max(0.0, v * v - 2.0 * gap));
        }

        /// <summary>Шаг физики: энергия орбиты сейчас и Δv, отданный за шаг.</summary>
        public BurnVerdict Step(double energy, double delivered, double dt, double throttle)
        {
            _delivered += delivered;
            if (!_byEnergy)
            {
                return _delivered >= _deltaV ? BurnVerdict.Done : BurnVerdict.Burning;
            }

            double gap = _raise ? _plan - energy : energy - _plan;
            if (gap <= 0.0)
            {
                return BurnVerdict.Done;
            }
            if (gap < _best * (1.0 - 1e-6))
            {
                _best = gap;
                _stall = 0.0;
                _idle = 0.0;
            }
            else if (throttle > BurnWatch.WorkingThrottle)
            {
                _stall += dt;
            }
            else
            {
                // Тяга стоит, пока ось далеко, - и ожидание тоже не бесконечно (BurnWatch.IdleTime).
                _idle += dt;
            }
            return _delivered > _budget || _stall > BurnWatch.StallTime || _idle > BurnWatch.IdleTime
                ? BurnVerdict.Stalled
                : BurnVerdict.Burning;
        }
    }

    /// <summary>
    /// Ступень для <see cref="Burn.StagedDuration"/> - то, что игра знает о ней
    /// (<c>DeltaVStageInfo</c>): запас Δv, м/с; время работы до выгорания, с;
    /// масса в начале работы, т; тяга, кН; удельный импульс, с.
    /// </summary>
    public struct BurnStage
    {
        public double DeltaV;
        public double BurnTime;
        public double StartMass;
        public double Thrust;
        public double Isp;

        public BurnStage(double deltaV, double burnTime, double startMass, double thrust, double isp)
        {
            DeltaV = deltaV;
            BurnTime = burnTime;
            StartMass = startMass;
            Thrust = thrust;
            Isp = isp;
        }
    }
}
