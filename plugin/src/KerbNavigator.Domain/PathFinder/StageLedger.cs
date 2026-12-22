using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KerbNavigator.Domain.PathFinder
{
    /// <summary>Что видно о корабле на одном шаге физики.</summary>
    public struct FlightSample
    {
        /// <summary>Тело, в чьей сфере влияния корабль, строчными буквами.</summary>
        public string Body;

        /// <summary>Стоит на поверхности или на воде, в том числе на столе.</summary>
        public bool Grounded;

        /// <summary>Игра числит корабль на орбите, на уходе или в стыковке, а не в полёте над телом.</summary>
        public bool InOrbit;

        /// <summary>Впереди выход из сферы влияния или встреча с другим телом.</summary>
        public bool Leaving;

        /// <summary>Тянет хотя бы один двигатель.</summary>
        public bool Burning;

        /// <summary>Израсходовано за весь полёт, вместе с этим шагом физики, м/с.</summary>
        public double Spent;

        /// <summary>Игровое время, с.</summary>
        public double Time;

        /// <summary>Апоцентр от центра тела, м. У незамкнутой орбиты - отрицательный.</summary>
        public double ApR;

        /// <summary>Перицентр от центра тела, м.</summary>
        public double PeR;

        /// <summary>Радиус тела вместе с атмосферой, м: орбита с перицентром ниже задевает тело.</summary>
        public double Floor;
    }

    /// <summary>
    /// Столбец «факт»: сколько Δv ушло на каждый этап маршрута.
    /// <para>
    /// Этап закрывается не своим окончанием, а началом следующего (решено автором 2026-12-10).
    /// По окончании не угадать: захват делают и в два прожига с паузой, на орбите ещё
    /// маневрируют, и чем кончится этап, заранее не известно. Начало следующего видно всегда:
    /// отрыв, отлёт, прилёт к телу, увод перицентра под поверхность. Всё потраченное до него,
    /// сколько бы прожигов ни было, достаётся прежнему этапу, а отсчёт нового идёт с включения
    /// двигателей в том прожиге, который его начал.
    /// </para>
    /// <para>
    /// До этого этап закрывался, когда орбита или поверхность совпадали с узлом маршрута, и в
    /// полёте «Руда-с-Муны» 2026-12-10 получилось: взлёт - 0 (отсчёт начинался после него),
    /// захват - 85 (засчитан, как только орбита замкнулась), посадка - 154 (засчитана во время
    /// схода с орбиты), а само торможение записано взлётом с Муны.
    /// </para>
    /// </summary>
    public sealed class StageLedger
    {
        private enum StageKind
        {
            Ascent,
            Departure,
            Arrival,
            Descent
        }

        /// <summary>
        /// Соседние шаги с одним началом: два разгона подряд, перелёт в придачу к отлёту,
        /// коррекция вместе с захватом. Разделить расход между ними нечем.
        /// </summary>
        private sealed class Stage
        {
            public StageKind Kind;
            public string Body;
            public int First;
            public int Last;

            /// <summary>Шаг, в чьей строке стоит число.</summary>
            public int Face;
        }

        private const double Unknown = -1.0;

        /// <summary>
        /// Перерыв тяги короче этого - тот же прожиг: смена ступени и дотяжка исполнителя
        /// гасят двигатели на секунды.
        /// </summary>
        private const double BurnGap = 5.0;

        /// <summary>Версия в начале слепка: старые записи с границами прежнего счёта не годятся.</summary>
        private const string Version = "2|";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private readonly List<Stage> _stages = new List<Stage>();
        private readonly List<double> _done = new List<double>();

        /// <summary>Расход на начало текущего этапа или <see cref="Unknown"/>.</summary>
        private double _start;

        /// <summary>Расход на включении последнего прожига.</summary>
        private double _ignition = Unknown;

        /// <summary>
        /// Расход на включении первого из прожигов подряд, поднимавших апоцентр с одной и той же
        /// орбиты: отлёт несколькими узлами начинается с первого толчка, а не с последнего.
        /// </summary>
        private double _kicks = Unknown;

        /// <summary>Расход, пока корабль последний раз стоял с выключенными двигателями: с него считается взлёт.</summary>
        private double _ground = Unknown;

        /// <summary>
        /// Корабль уже был на орбите, не задевающей тело. Без этого отлётом счёлся бы пролёт
        /// мимо спутника, а посадкой - сам взлёт.
        /// </summary>
        private bool _parked;

        private bool _grounded;
        private string _body;

        // Прожиг в разгаре - в сохранение не пишется: после загрузки он начинается заново.
        private bool _burning;
        private double _offSince = double.NaN;
        private double _lastSpent = double.NaN;
        private double _lastApR;
        private double _lastPeR;
        private double _burnApR;
        private double _burnPeR;
        private bool _burnParked;

        /// <summary>Слепок маршрута, по которому идёт учёт.</summary>
        public string Signature { get; private set; }

        /// <summary>Сколько закрытых этапов уже записано в журнал полётов.</summary>
        public int Logged { get; set; }

        private StageLedger(string signature)
        {
            Signature = signature;

            string[] steps = signature.Substring(Version.Length).Split('|');
            int index = 0;
            foreach (string step in steps)
            {
                int colon = step.IndexOf(':');
                int kind;
                if (colon <= 0 || !int.TryParse(step.Substring(0, colon), NumberStyles.Integer, Inv, out kind))
                {
                    continue;
                }

                Add((ManeuverKind)kind, step.Substring(colon + 1), index++);
            }
        }

        /// <summary>
        /// Номер шага, раньше которого корабль быть уже не может: посадка на тело состоялась,
        /// значит всё до неё позади.
        /// <para>
        /// Дома и в начале маршрута одной отметки мало (2026-12-22): там корабль рождается, и
        /// отметка остаётся со старта. У станции автора стояло «садился на Кербин», а посадка на
        /// Кербин - последний шаг обратного пути, и пройденным числилось всё, включая взлёт и
        /// посадку на Минмусе, где станция не садилась. Такая посадка считается, только когда
        /// учёт этапов сам довёл корабль до неё (<paramref name="ledgerPassed"/>) и он стоит.
        /// </para>
        /// </summary>
        public static int LandingFloor(IReadOnlyList<Step> steps, Func<string, bool> landedOn,
            string startBody, string homeBody, int ledgerPassed, bool grounded)
        {
            int floor = 0;
            for (int i = 0; i < steps.Count; i++)
            {
                Step step = steps[i];
                if (step.Kind != ManeuverKind.Descent || !landedOn(step.BodyId))
                {
                    continue;
                }

                bool born = step.BodyId == startBody || step.BodyId == homeBody;
                if (!born || grounded && ledgerPassed >= i)
                {
                    floor = i + 1;
                }
            }
            return floor;
        }

        /// <summary>Слепок маршрута: манёвры и тела по порядку.</summary>
        public static string SignatureOf(IReadOnlyList<Step> steps)
        {
            var text = new StringBuilder(Version);
            foreach (Step step in steps)
            {
                text.Append(((int)step.Kind).ToString(Inv)).Append(':')
                    .Append(step.BodyId).Append('|');
            }
            return text.ToString();
        }

        /// <summary>
        /// Учёт заново: новый маршрут. <paramref name="passed"/> шагов корабль уже сделал, когда
        /// их начало никто не видел, - поэтому у начатого этапа числа не будет.
        /// </summary>
        public static StageLedger Start(string signature, double spent, int passed)
        {
            var ledger = new StageLedger(signature);
            ledger._start = spent;

            int current = passed > 0 ? ledger.StageOf(passed - 1) : -1;
            if (current >= 0)
            {
                for (int i = 0; i < current; i++)
                {
                    ledger._done.Add(Unknown);
                }
                ledger._start = Unknown;
                ledger.Logged = current;
            }
            return ledger;
        }

        private void Add(ManeuverKind maneuver, string body, int index)
        {
            StageKind kind;
            switch (maneuver)
            {
                case ManeuverKind.Ascent:
                    kind = StageKind.Ascent;
                    break;
                case ManeuverKind.Descent:
                    kind = StageKind.Descent;
                    break;
                case ManeuverKind.Ejection:
                case ManeuverKind.TransferBurn:
                    kind = StageKind.Departure;
                    break;
                case ManeuverKind.Capture:
                case ManeuverKind.Circularize:
                case ManeuverKind.PlaneChange:
                    kind = StageKind.Arrival;
                    break;
                default:
                    // Перелёт и подъём на синхронную своего начала не имеют.
                    if (_stages.Count > 0)
                    {
                        _stages[_stages.Count - 1].Last = index;
                        return;
                    }
                    kind = StageKind.Departure;
                    break;
            }

            Stage last = _stages.Count > 0 ? _stages[_stages.Count - 1] : null;
            if (last != null && last.Kind == kind && last.Body == body)
            {
                // Коррекция идёт в маршруте раньше захвата, а число - в строке захвата:
                // коррекция сворачивается в неё.
                if (last.Face == last.First && _faceIsPlaneChange && maneuver != ManeuverKind.PlaneChange)
                {
                    last.Face = index;
                    _faceIsPlaneChange = false;
                }
                last.Last = index;
                return;
            }

            _faceIsPlaneChange = maneuver == ManeuverKind.PlaneChange;
            _stages.Add(new Stage { Kind = kind, Body = body, First = index, Last = index, Face = index });
        }

        private bool _faceIsPlaneChange;

        private int Current
        {
            get { return _done.Count; }
        }

        private int StageOf(int step)
        {
            for (int i = 0; i < _stages.Count; i++)
            {
                if (step >= _stages[i].First && step <= _stages[i].Last)
                {
                    return i;
                }
            }
            return -1;
        }

        private bool Is(int stage, StageKind kind, string body)
        {
            return stage >= 0 && stage < _stages.Count
                   && _stages[stage].Kind == kind && _stages[stage].Body == body;
        }

        /// <summary>Сколько первых шагов маршрута позади наверняка: все этапы до начатого.</summary>
        public int PassedSteps
        {
            get { return Current < _stages.Count ? (Current > 0 ? _stages[Current].First : 0) : 0; }
        }

        /// <summary>
        /// Факт в строке шага. <c>null</c> - числа нет: этап ещё не начат, его начало не видели
        /// или число стоит в соседней строке. У начатого этапа число растёт вместе с расходом.
        /// </summary>
        public double? SpentAt(int step, double spent)
        {
            int stage = StageOf(step);
            if (stage < 0 || _stages[stage].Face != step)
            {
                return null;
            }

            if (stage < Current)
            {
                return _done[stage] < 0.0 ? (double?)null : _done[stage];
            }

            if (stage > Current || _start < 0.0)
            {
                return null;
            }

            // Корабль уже оторвался, а орбиты ещё нет: этот прожиг - взлёт, а не прежний этап.
            if (!_grounded && _ground >= 0.0 && Is(Current + 1, StageKind.Ascent, _body))
            {
                spent = _ground;
            }
            return Math.Max(0.0, spent - _start);
        }

        /// <summary>Прожиг идёт или только что кончился.</summary>
        public bool InBurn
        {
            get { return _burning; }
        }

        /// <summary>Сколько этапов закрыто началом следующих.</summary>
        public int ClosedStages
        {
            get { return _done.Count; }
        }

        /// <summary>Этап для журнала полётов: его шаги, строка с числом и факт.</summary>
        public bool TryGetStage(int stage, double spent, out int first, out int last, out int face,
            out double? actual)
        {
            if (stage < 0 || stage >= _stages.Count)
            {
                first = last = face = 0;
                actual = null;
                return false;
            }

            first = _stages[stage].First;
            last = _stages[stage].Last;
            face = _stages[stage].Face;
            actual = SpentAt(face, spent);
            return true;
        }

        /// <summary>Номер этапа, к которому относится шаг.</summary>
        public int StageNumber(int step)
        {
            return StageOf(step);
        }

        public void Observe(FlightSample s)
        {
            if (string.IsNullOrEmpty(s.Body))
            {
                return;
            }

            if (double.IsNaN(_lastSpent))
            {
                _lastSpent = s.Spent;
                _lastApR = s.ApR;
                _lastPeR = s.PeR;
            }

            bool arrived = _body != null && _body != s.Body;
            if (_body == null)
            {
                _grounded = s.Grounded;
            }
            _body = s.Body;

            if (arrived)
            {
                Forget();
                _burning = false;
                int next = ArrivalAhead(s.Body);
                if (next == Current + 2)
                {
                    // Отлёт не заметили, и он сидит в расходе прежнего этапа: числа нет ни у того, ни у другого.
                    _start = Unknown;
                }
                Advance(next, s.Spent);
            }

            TrackBurn(s);

            if (s.Grounded)
            {
                if (!_grounded && !arrived)
                {
                    Advance(DescentAhead(s.Body), BurnMark(s));
                }
                // Не Forget: двигатель при отрыве включается ещё на земле, и отметку взлёта
                // тут стирать нельзя.
                _parked = false;
                _kicks = Unknown;
                if (!s.Burning)
                {
                    _ground = s.Spent;
                }
            }
            else
            {
                if (s.InOrbit && _ground >= 0.0 && Is(Current + 1, StageKind.Ascent, s.Body))
                {
                    Advance(Current + 1, _ground);
                }

                if (s.InOrbit && !s.Burning && !s.Leaving && s.ApR > 0.0 && s.PeR > s.Floor)
                {
                    _parked = true;
                    _ground = Unknown;
                }

                if (_parked && s.Leaving)
                {
                    Advance(DepartureAhead(s.Body), _kicks >= 0.0 && _kicks >= _start ? _kicks : BurnMark(s));
                }
                else if (_parked && s.Burning && s.PeR < s.Floor && Is(Current + 1, StageKind.Descent, s.Body))
                {
                    Advance(Current + 1, BurnMark(s));
                }
            }

            _grounded = s.Grounded;
            _lastSpent = s.Spent;
            _lastApR = s.ApR;
            _lastPeR = s.PeR;
        }

        private void TrackBurn(FlightSample s)
        {
            if (s.Burning)
            {
                if (!_burning)
                {
                    _burning = true;
                    _ignition = _lastSpent;
                    _burnApR = _lastApR;
                    _burnPeR = _lastPeR;
                    _burnParked = _parked;
                }
                _offSince = double.NaN;
            }
            else if (_burning)
            {
                if (double.IsNaN(_offSince))
                {
                    _offSince = s.Time;
                }
                else if (s.Time - _offSince > BurnGap || s.Time < _offSince)
                {
                    _burning = false;
                    // Толчок отлёта: апоцентр вырос заметно, а перицентр остался где был.
                    // Скругление поднимает перицентр и цепочку обрывает.
                    double rise = s.ApR - _burnApR;
                    bool kick = _burnParked && s.ApR > 0.0 && _burnApR > 0.0
                                && rise > 0.05 * _burnApR && Math.Abs(s.PeR - _burnPeR) < 0.25 * rise;
                    _kicks = !kick ? Unknown : _kicks >= 0.0 ? _kicks : _ignition;
                }
            }
        }

        private double BurnMark(FlightSample s)
        {
            return _ignition >= 0.0 && _ignition >= _start ? _ignition : s.Spent;
        }

        private void Forget()
        {
            _parked = false;
            _kicks = Unknown;
            _ground = Unknown;
        }

        /// <summary>
        /// Прилёт засчитывается только следующим по маршруту, самое большее через незамеченный
        /// отлёт: по дороге к другой планете корабль может пройти сферу Муны и вернуться к
        /// Кербину, и это не обратный путь.
        /// </summary>
        private int ArrivalAhead(string body)
        {
            if (Is(Current + 1, StageKind.Arrival, body))
            {
                return Current + 1;
            }

            return Current + 1 < _stages.Count && _stages[Current + 1].Kind == StageKind.Departure
                   && Is(Current + 2, StageKind.Arrival, body)
                ? Current + 2
                : -1;
        }

        /// <summary>Отлёт - в том числе без посадки, которая стояла в маршруте.</summary>
        private int DepartureAhead(string body)
        {
            for (int i = Current + 1; i < _stages.Count && _stages[i].Body == body; i++)
            {
                if (_stages[i].Kind == StageKind.Departure)
                {
                    return i;
                }
            }
            return -1;
        }

        private int DescentAhead(string body)
        {
            if (Is(Current + 1, StageKind.Descent, body))
            {
                return Current + 1;
            }
            return Is(Current + 2, StageKind.Descent, body) ? Current + 2 : -1;
        }

        private void Advance(int stage, double mark)
        {
            if (stage <= Current || stage >= _stages.Count)
            {
                return;
            }

            if (_start >= 0.0 && mark < _start)
            {
                mark = _start;
            }

            _done.Add(_start < 0.0 ? Unknown : mark - _start);
            while (_done.Count < stage)
            {
                _done.Add(Unknown);
            }
            _start = mark;
            Forget();
        }

        /// <summary>Одной строкой для сохранения.</summary>
        public string Encode()
        {
            var done = new string[_done.Count];
            for (int i = 0; i < done.Length; i++)
            {
                done[i] = _done[i].ToString("R", Inv);
            }

            return string.Join(";", new[]
            {
                Signature,
                _start.ToString("R", Inv),
                _ignition.ToString("R", Inv),
                _kicks.ToString("R", Inv),
                _ground.ToString("R", Inv),
                _parked ? "1" : "0",
                _grounded ? "1" : "0",
                _body ?? string.Empty,
                Logged.ToString(Inv),
                string.Join(",", done),
            });
        }

        /// <summary><c>null</c>, если строка не разбирается.</summary>
        public static StageLedger Decode(string value)
        {
            string[] parts = value != null ? value.Split(';') : null;
            if (parts == null || parts.Length != 10 || !parts[0].StartsWith(Version, StringComparison.Ordinal))
            {
                return null;
            }

            var ledger = new StageLedger(parts[0]);
            var numbers = new double[4];
            for (int i = 0; i < numbers.Length; i++)
            {
                if (!double.TryParse(parts[i + 1], NumberStyles.Float, Inv, out numbers[i]))
                {
                    return null;
                }
            }

            ledger._start = numbers[0];
            ledger._ignition = numbers[1];
            ledger._kicks = numbers[2];
            ledger._ground = numbers[3];
            ledger._parked = parts[5] == "1";
            ledger._grounded = parts[6] == "1";
            ledger._body = parts[7].Length > 0 ? parts[7] : null;

            int logged;
            ledger.Logged = int.TryParse(parts[8], NumberStyles.Integer, Inv, out logged) ? logged : 0;

            foreach (string item in parts[9].Split(','))
            {
                double amount;
                if (double.TryParse(item, NumberStyles.Float, Inv, out amount))
                {
                    ledger._done.Add(amount);
                }
            }

            // Ни одного числа и начала текущего этапа тоже нет: терять нечего, учёт строится
            // заново по тому, где корабль. Так чинятся записи, где из-за отметки о старте
            // пройденным числился весь маршрут (2026-12-22).
            if (ledger._start < 0.0 && ledger._done.Count > 0 && ledger._done.TrueForAll(v => v < 0.0))
            {
                return null;
            }
            return ledger;
        }
    }
}
