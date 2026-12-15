using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>Настройки взлёта - из полей подвкладки «Взлёт».</summary>
    internal sealed class AscentSettings
    {
        /// <summary>
        /// Высота подъёма над уровнем моря, м: круговая низкая орбита, к её апоцентру идёт разгон (2026-12-09: к
        /// апоцентру 5623 км напрямую корабль шёл почти горизонтально на 3 км/с в атмосфере, а перицентр 42 км там же).
        /// </summary>
        public double Altitude;

        /// <summary>
        /// Апоцентр итоговой орбиты, м: выше <see cref="Altitude"/> - после круговой орбиты второй узел поднимает апоцентр
        /// в точке с аргументом широты <see cref="Argument"/>; равен - круговая орбита, второго узла нет.
        /// </summary>
        public double Apoapsis;

        /// <summary>Перицентр итоговой орбиты, м (2026-12-09): он же высота круговой орбиты подъёма.</summary>
        public double Periapsis;

        /// <summary>Наклонение орбиты, градусы.</summary>
        public double Inclination;

        /// <summary>Начало разворота, м над точкой старта.</summary>
        public double TurnStart;

        /// <summary>Скорость начала разворота, м/с: разворот с неё или с <see cref="TurnStart"/>, что раньше.</summary>
        public double TurnSpeed;

        /// <summary>Конец разворота, м над уровнем моря.</summary>
        public double TurnEnd;

        public bool AutoStage = true;
        public bool LimitAoa = true;

        /// <summary>
        /// Взлетать в плоскость орбиты цели, а не по наклонению (2026-10-31): цель
        /// - <see cref="Plane"/>, наклонение тогда не нужно.
        /// </summary>
        public bool ToPlane;

        /// <summary>Цель игры в момент нажатия - в плоскость её орбиты; <c>null</c> - цели нет.</summary>
        public ITargetable Plane;

        /// <summary>
        /// Долгота восходящего узла, ° (2026-12-09): вместе с наклонением задаёт плоскость без цели, как в контрактах на
        /// орбиту; <c>NaN</c> - не задана.
        /// </summary>
        public double Lan = double.NaN;

        /// <summary>Аргумент перицентра, °: выбирает из двух окон в сутки; <c>NaN</c> - не задан, берётся ближайшее.</summary>
        public double Argument = double.NaN;

        /// <summary>Орбита-плоскость по <see cref="Lan"/> и наклонению; <c>null</c> - не по ним.</summary>
        public Orbit LanOrbit;

        /// <summary>Название плоскости в строках: цель или «Ω 96,6°».</summary>
        public string PlaneName = string.Empty;

        /// <summary>Ждать окна в плоскость: цели или заданной долготы узла.</summary>
        public bool InPlane { get { return ToPlane || LanOrbit != null; } }

        /// <summary>Орбита, в чью плоскость взлетаем; <c>null</c> - цели нет.</summary>
        public Orbit PlaneOrbit
        {
            get { return ToPlane ? (Plane != null ? Plane.GetOrbit() : null) : LanOrbit; }
        }
    }

    /// <summary>
    /// Автопилот «Взлёт» вкладки Kerb Maneuvers (2026-10-30) - классический
    /// профиль:
    /// <list type="number">
    /// <item>Вертикально до начала разворота над точкой старта или его скорости -
    /// что раньше (<see cref="AscentProfile.StillVertical"/>).</item>
    /// <item>Разворот: тангаж по степенной кривой к горизонту к концу
    /// разворота (<see cref="AscentProfile.Pitch"/>), курс - на наклонение с
    /// поправкой на вращение тела (<see cref="AscentProfile.Heading"/>). В
    /// атмосфере ось не уходит от скорости дальше 5°, когда напор набран
    /// (<see cref="AscentProfile.LimitAngle"/>), и меньше, когда момента не
    /// хватает (<see cref="AoaGuard"/>), - от этого ракеты и кувыркаются.
    /// Полная тяга, у целевого апоцентра убывает до нуля.</item>
    /// <item>Полёт к апоцентру без тяги, носом по скорости; сопротивление
    /// съело апоцентр - подтягивает 10 % тяги.</item>
    /// <item>Вне атмосферы - узел скругления в апоцентре, его исполняет
    /// «Выполнить манёвр» (<see cref="ManeuverExecutor"/>).</item>
    /// </list>
    /// <para>
    /// Ориентацию держит свой регулятор (<see cref="AttitudeHold"/>, 2026-11-02), SAS
    /// на время взлёта выключен. Было наоборот - SAS с поворотом и направлением на
    /// каждом шаге физики, «своего регулятора не нужно», - пока тяжёлая ракета на
    /// нём не легла на 11 км, а под другим автопилотом с тем же профилем не вышла на орбиту.
    /// Разбор - у <see cref="AttitudeRegulator"/>. На земле регулятор молчит, как у
    /// Другой автопилот: пока аппарат стоит, поворачивать нечего, а опоры ломать незачем.
    /// </para>
    /// <para>
    /// С отладкой (<see cref="DebugMode"/>) в журнал раз в секунду игрового времени
    /// (<see cref="Record"/>) - что задано и что вышло: без этого разобрать взлёт можно
    /// только по снимку и сохранениям.
    /// </para>
    /// <para>
    /// В плоскость цели (2026-10-31, <see cref="PlaneLaunch"/>): с земли взлёт
    /// ждёт, пока плоскость орбиты цели пройдёт над стартом, - время ускоряется
    /// до прохода, как кнопкой у навбола; курс на каждом шаге - по самой
    /// плоскости над аппаратом, к северу или к югу, с той же поправкой на
    /// вращение. Не проходит (широта больше наклонения) - взлёт, когда она
    /// ближе всего, строго на восток (у обратной - на запад).
    /// </para>
    /// <para>
    /// Крен не меняется: он снимается при включении относительно курса и
    /// поворачивается вместе с осью (<see cref="AscentProfile.Attitude"/>).
    /// Ступени - общими правилами (<see cref="AutoStaging"/>): выгорели все
    /// двигатели - следующая; выгорели ускорители, а центральный работает, -
    /// сброс ускорителей; на старте - включение двигателей и пусковые опоры.
    /// Работает и при закрытом окне - вкладка зовёт его каждый кадр.
    /// </para>
    /// </summary>
    internal sealed class AscentPilot
    {
        public enum Phase { Idle, Wait, Vertical, Turn, Coast }

        /// <summary>Ускорение времени до прохода плоскости кончается за столько секунд до него.</summary>
        private const double PlaneWarpMargin = 15.0;

        /// <summary>Проход плоскости пропущен больше чем на столько секунд (ускорили вручную) - ждать следующего.</summary>
        private const double PlaneMissed = 10.0;

        /// <summary>
        /// Работающих двигателей нет столько секунд - ступень выгорела, а не
        /// мигнула: пять шагов физики. Было полсекунды, и ещё секунду взлёт ждал
        /// после переключения, а тяга новой ступени росла с нуля за 2 с; автор
        /// попросил (2026-11-02): «при взлёте не должно быть задержек зажигания
        /// ступеней» - ракета без тяги в атмосфере теряет скорость и управление.
        /// </summary>
        private const double StagePreDelay = 0.1;

        /// <summary>
        /// После переключения ступени столько секунд ждём, пока игра включит её
        /// двигатели: включаются они сразу, а ступень из одного расцепителя
        /// следом переключается ещё раз - без прежней секунды.
        /// </summary>
        private const double StagePostDelay = 0.1;

        /// <summary>Переключений подряд без тяги - не больше: как у исполнителя.</summary>
        private const int MaxStagings = 5;

        /// <summary>На земле с тягой столько секунд - пора отпускать пусковые опоры.</summary>
        private const double ClampDelay = 1.0;

        /// <summary>
        /// RCS, включённый на смене ступени, выключается, когда новая ступень
        /// проработала с тягой столько секунд (<see cref="HoldRcs"/>).
        /// </summary>
        private const double RcsHold = 5.0;

        /// <summary>Сопротивление съело апоцентр больше этой доли - подтянуть.</summary>
        private const double CoastLoss = 0.005;

        /// <summary>Тяга, которой подтягивается апоцентр в атмосфере.</summary>
        private const double CoastThrottle = 0.1;

        /// <summary>Шаг записи взлёта в журнал, секунды игрового времени.</summary>
        private const double RecordStep = 1.0;

        private readonly ManeuverExecutor _executor;
        private readonly AttitudeHold _hold = new AttitudeHold();
        private readonly AoaGuard _guard = new AoaGuard();
        private readonly AeroMoment _air = new AeroMoment();
        private AscentSettings _settings;
        private Vessel _vessel;
        private double _launchAltitude;

        /// <summary>С какой высоты считается кривая разворота, м над уровнем моря: где он начался на самом деле.</summary>
        private double _turnFrom;

        // --- Предел угла атаки: сколько деталей было на прошлом шаге и сказано ли в
        // журнале, что с этой ступенью предел сжимается.
        private int _guardParts;
        private bool _guardSaid;

        private double _roll;
        private float _throttle;
        private bool _boost;
        private readonly List<ModuleEngines> _engines = new List<ModuleEngines>();
        private float _enginesAt;
        private float _stagedAt = -100f;
        private float _noThrustAt = -1f;
        private float _thrustOnGroundAt = -1f;
        private int _stagings;

        // --- RCS на смене ступени: включил ли его автопилот, при какой ступени
        // смотрели в прошлый раз и с какого момента новая ступень тянет.
        private bool _rcsOurs;
        private int _rcsStage;
        private float _pushingAt = -1f;

        /// <summary>В журнале уже сказано, что выгоревшее держим до скругления.</summary>
        private bool _keptSpent;

        // --- Запись в журнал: когда начали считать и когда следующая строка.
        private double _startedAt;
        private double _recordAt;

        /// <summary>Когда взлетать в плоскость цели, секунды игрового времени.</summary>
        private double _launchAt;

        /// <summary>Наклонение, если плоскость над стартом не проходит: широта старта, у обратной цели - 180° минус она.</summary>
        private double _closestInclination;

        public AscentPilot(ManeuverExecutor executor)
        {
            _executor = executor;
        }

        public Phase Current { get; private set; }

        public bool Running
        {
            get { return Current != Phase.Idle; }
        }

        /// <summary>Тангаж и курс, которые задаёт автопилот, градусы.</summary>
        public double Pitch { get; private set; }
        public double Heading { get; private set; }

        /// <summary>Двигатели ещё не включены: их включит первая ступень.</summary>
        public bool Igniting { get; private set; }

        /// <summary>Что со ступенями сейчас - ключ строки; <c>null</c> - ничего.</summary>
        public string Staging { get; private set; }

        /// <summary>Чем кончился последний взлёт - ключ строки; <c>null</c> - не было.</summary>
        public string Outcome { get; private set; }

        /// <summary>
        /// Время второго узла (апоцентр итоговой орбиты), UT; <c>NaN</c> - второго узла нет (2026-12-09). Страница по нему
        /// запускает исполнителя после первого узла: взлёт кончается, только когда выполнен и он.
        /// </summary>
        public double SecondAt { get; private set; }

        /// <summary>
        /// Время третьего узла - поворота в заданную плоскость (Ω, наклонение) после подъёма апоцентра, UT; <c>NaN</c> -
        /// не нужен (2026-12-09: «Тундра» вышла на 62,4° и Ω 98,5° вместо 63,4° и 96,6°, прогрев по ходу плоскость не
        /// меняет). Страница запускает его так же, как второй.
        /// </summary>
        public double ThirdAt { get; private set; }

        /// <summary>Когда писать в журнал отклонение от плоскости на подъёме, UT: раз в секунду игры.</summary>
        private double _planeLogAt;

        /// <summary>Почему исполнитель не взял узел скругления - ключ строки исполнителя.</summary>
        public string HandoverError { get; private set; }

        /// <summary>Апоцентр к концу взлёта, м над уровнем моря.</summary>
        public double FinalApoapsis { get; private set; }

        /// <summary>Окно взлёта в плоскость цели - посчитанное при нажатии; без плоскости - пустое.</summary>
        public PlaneWindow Window { get; private set; }

        /// <summary>Сколько секунд до взлёта в плоскость цели.</summary>
        public double LaunchIn
        {
            get { return _launchAt - Planetarium.GetUniversalTime(); }
        }

        public AscentSettings Settings
        {
            get { return _settings; }
        }

        /// <summary>Высота начала разворота над уровнем моря, м: точка старта плюс начало разворота.</summary>
        public double TurnStartAltitude
        {
            get { return _launchAltitude + (_settings != null ? _settings.TurnStart : 0.0); }
        }

        /// <summary>
        /// Почему взлёт сейчас не начать - ключ строки; <c>null</c> - можно: в
        /// полёте, аппарат управляем, он не на орбите, орбита выше атмосферы,
        /// двигатели работают или их включит ступень. SAS не нужен: нужен он только
        /// исполнителю для скругления, и тот скажет сам.
        /// </summary>
        public static string Blocker(AscentSettings settings)
        {
            Vessel vessel = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            if (vessel == null)
            {
                return "apFlight";
            }
            if (!vessel.IsControllable)
            {
                return "execNoControl";
            }
            if (vessel.situation == Vessel.Situations.ORBITING || vessel.situation == Vessel.Situations.ESCAPING
                || vessel.situation == Vessel.Situations.DOCKED)
            {
                return "ascInOrbit";
            }
            CelestialBody body = vessel.mainBody;
            if (settings != null && body != null && body.atmosphere && Math.Min(settings.Altitude, settings.Periapsis) <= body.atmosphereDepth)
            {
                return "ascLow";
            }
            if (settings != null && settings.InPlane)
            {
                Orbit plane = settings.PlaneOrbit;
                if (plane == null)
                {
                    return "noTarget";
                }
                if (plane.referenceBody != body)
                {
                    return "ascTargetOther";
                }
            }
            double thrust, isp;
            AutoStaging.Engines(vessel, null, out thrust, out isp);
            return thrust > 0.0 ? null : AutoStaging.IgniteBlocker(vessel);
        }

        /// <summary>
        /// Окно взлёта в плоскость орбиты <paramref name="plane"/> со старта
        /// аппарата (<see cref="PlaneLaunch.Next"/>): нормаль r × v цели - в
        /// мировых осях, как и оси старта: вектор орбиты в мировые -
        /// перестановкой xzy, как у самой игры в <c>Orbit.getPositionAtUT</c>.
        /// </summary>
        internal static PlaneWindow PlaneWindowFor(Vessel vessel, Orbit plane, double argument = double.NaN)
        {
            CelestialBody body = vessel.mainBody;
            double rate = body.rotates && Math.Abs(body.rotationPeriod) > 0.0 ? 2.0 * Math.PI / body.rotationPeriod : 0.0;
            return PlaneLaunch.Next(V(vessel.upAxis), V(vessel.north), V(vessel.east), vessel.latitude, Normal(plane), rate,
                argument, plane.inclination);
        }

        /// <summary>Нормаль плоскости орбиты r × v в мировых осях.</summary>
        private static Vec3 Normal(Orbit orbit)
        {
            double now = Planetarium.GetUniversalTime();
            Vector3d r = orbit.getRelativePositionAtUT(now);
            Vector3d v = orbit.getOrbitalVelocityAtUT(now);
            return Vec3.Cross(new Vec3(r.x, r.z, r.y), new Vec3(v.x, v.z, v.y));
        }

        /// <summary>Начать; <c>null</c> - начали, иначе ключ строки, почему нет.</summary>
        public string Start(AscentSettings settings)
        {
            string blocker = Blocker(settings);
            if (blocker != null)
            {
                return blocker;
            }

            _settings = settings;
            _vessel = FlightGlobals.ActiveVessel;
            _launchAltitude = _vessel.LandedOrSplashed || _vessel.situation == Vessel.Situations.PRELAUNCH
                ? _vessel.altitude
                : Math.Min(_vessel.altitude, _vessel.altitude - _vessel.heightFromTerrain);
            Current = Phase.Idle;
            Window = new PlaneWindow();
            if (_settings.InPlane)
            {
                // До курса и крена: курс - по плоскости, а с земли, может, ждать её.
                PlanLaunch();
            }
            Heading = HeadingNow();
            Transform reference = _vessel.ReferenceTransform;
            _roll = AscentProfile.Roll(V(_vessel.upAxis), V(_vessel.north), V(_vessel.east), Heading,
                V(reference.up), V(reference.forward));

            double thrust, isp;
            AutoStaging.Engines(_vessel, _engines, out thrust, out isp);
            _enginesAt = Time.realtimeSinceStartup;
            Igniting = thrust <= 0.0;

            _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            _hold.Reset();
            _guard.Reset();
            _air.Reset();
            _guardParts = _vessel.parts.Count;
            _guardSaid = false;
            _vessel.OnFlyByWire += Steer;
            _vessel.OnFlyByWire += Drive;

            _throttle = 0f;
            _boost = false;
            _keptSpent = false;
            _rcsOurs = false;
            _rcsStage = _vessel.currentStage;
            _pushingAt = -1f;
            _stagedAt = -100f;
            _noThrustAt = -1f;
            _thrustOnGroundAt = -1f;
            _stagings = 0;
            Staging = null;
            Outcome = null;
            SecondAt = double.NaN;
            ThirdAt = double.NaN;
            _planeLogAt = 0.0;
            HandoverError = null;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: орбита {0:0} км, наклонение {1:0.0}°, разворот {2:0.0}–{3:0.0} км или с {7:0} м/с, курс {4:0.0}°, крен {5:0.0}°{6}",
                _settings.Altitude / 1000.0, _settings.Inclination, _settings.TurnStart / 1000.0,
                _settings.TurnEnd / 1000.0, Heading, _roll, Igniting ? ", двигатели включит ступень" : "",
                _settings.TurnSpeed));
            if (Current != Phase.Wait)
            {
                BeginClimb();
            }
            return null;
        }

        /// <summary>Подъём начался: вертикально, если разворот ещё не пора; часы журнала - отсюда.</summary>
        private void BeginClimb()
        {
            Current = Phase.Vertical;
            _startedAt = Planetarium.GetUniversalTime();
            _recordAt = _startedAt;
            CheckTurn();
        }

        /// <summary>
        /// Вертикальный подъём кончился (<see cref="AscentProfile.StillVertical"/>) -
        /// разворот. Кривая считается от той высоты, где он начался, как у других автопилотов
        /// (<c>_actualTurnStart</c>), а не от поля: при скорости разворота высота поля
        /// ещё впереди, и тангаж до неё был бы 90°.
        /// </summary>
        private void CheckTurn()
        {
            if (AscentProfile.StillVertical(_vessel.altitude - _launchAltitude, _settings.TurnStart, _vessel.srfSpeed,
                    _settings.TurnSpeed))
            {
                return;
            }
            Current = Phase.Turn;
            _turnFrom = Math.Min(_vessel.altitude, _launchAltitude + _settings.TurnStart);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: разворот с высоты {0:0} м, скорость {1:0.0} м/с", _vessel.altitude, _vessel.srfSpeed));
        }

        /// <summary>
        /// В плоскость цели: окно - когда плоскость над стартом (или ближе
        /// всего к нему). С земли - ждать его, ускорив время до него без
        /// <see cref="PlaneWarpMargin"/>; в воздухе ждать нечего.
        /// </summary>
        private void PlanLaunch()
        {
            PlaneWindow window = PlaneWindowFor(_vessel, _settings.PlaneOrbit, _settings.Argument);
            Window = window;
            double latitude = Math.Abs(_vessel.latitude);
            _closestInclination = Math.Sin(window.Azimuth * Math.PI / 180.0) >= 0.0 ? latitude : 180.0 - latitude;
            _launchAt = Planetarium.GetUniversalTime() + window.Wait;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт в плоскость {0}: {1} через {2:0} с, курс по плоскости {3:0.0}°{4}",
                _settings.PlaneName, window.Reachable ? "проход над стартом" : "ближе всего к старту",
                window.Wait, window.Azimuth,
                window.Reachable ? string.Empty : string.Format(CultureInfo.InvariantCulture,
                    " - над стартом не проходит, останется {0:0.0}°", window.Miss)));
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: окно в UT {0:0.0}, сейчас UT {1:0.0}{2}", _launchAt, Planetarium.GetUniversalTime(),
                PlaneLine()));

            bool grounded = _vessel.LandedOrSplashed || _vessel.situation == Vessel.Situations.PRELAUNCH;
            if (grounded && window.Wait > 1.0)
            {
                Current = Phase.Wait;
                if (window.Wait > PlaneWarpMargin + 5.0 && TimeWarp.fetch != null)
                {
                    // Упаковка с земли (2026-11-04): у аппарата без ног флаг «на земле» снимается на миг, и в этот миг игра
                    // уводит его по орбите сквозь рельеф. Своя клавиша ускорения взрывала так же, поэтому держит GroundGuard.
                    TimeWarp.fetch.WarpTo(_launchAt - PlaneWarpMargin, 8.0, 2.5);
                }
            }
            else if (Current == Phase.Wait)
            {
                Liftoff();
            }
        }

        /// <summary>Ждём плоскость: пришла - взлёт; проход пропущен (ускоряли вручную дальше) - ждать следующего.</summary>
        private void WaitForPlane()
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _launchAt)
            {
                return;
            }
            if (now > _launchAt + PlaneMissed)
            {
                Debug.Log("[KerbNavigator] взлёт в плоскость: проход пропущен - жду следующего");
                PlanLaunch();
                return;
            }
            Liftoff();
        }

        /// <summary>Взлёт после ожидания: курс по плоскости сейчас, крен - от него, как при нажатии.</summary>
        private void Liftoff()
        {
            Heading = HeadingNow();
            Transform reference = _vessel.ReferenceTransform;
            _roll = AscentProfile.Roll(V(_vessel.upAxis), V(_vessel.north), V(_vessel.east), Heading,
                V(reference.up), V(reference.forward));
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт в плоскость: старт, курс {0:0.0}°, крен {1:0.0}°, UT {2:0.0}, позже окна на {3:0.0} с{4}",
                Heading, _roll, Planetarium.GetUniversalTime(), Planetarium.GetUniversalTime() - _launchAt, PlaneLine()));
            BeginClimb();
        }

        /// <summary>Остановить по кнопке: тяга ноль, SAS держит нынешнее положение.</summary>
        public void Stop()
        {
            Finish("ascStopped");
        }

        /// <summary>
        /// Смена сцены: аппарата больше нет - отцепиться и забыть итог, и у стоящего автопилота
        /// тоже (2026-11-03, как у <see cref="ManeuverExecutor.Abandon"/>): после загрузки
        /// сохранения у ракеты на старте оставалось «Взлёт закончен: апоцентр 99,8 км».
        /// </summary>
        public void Abandon()
        {
            if (Current != Phase.Idle)
            {
                Detach();
                _vessel = null;
                Current = Phase.Idle;
            }
            ClearOutcome();
        }

        /// <summary>Забыть итог прошлого взлёта.</summary>
        public void ClearOutcome()
        {
            if (Current == Phase.Idle)
            {
                Outcome = null;
                HandoverError = null;
            }
        }

        /// <summary>Каждый кадр: фазы, ступени, передача скругления исполнителю.</summary>
        public void Update()
        {
            if (Current == Phase.Idle)
            {
                return;
            }
            if (!HighLogic.LoadedSceneIsFlight || _vessel == null || FlightGlobals.ActiveVessel != _vessel)
            {
                Finish("ascLost");
                return;
            }

            // SAS выключен, пока идёт взлёт: его могли включить, а ось ведёт регулятор.
            if (_vessel.ActionGroups[KSPActionGroup.SAS])
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            }

            if (Time.realtimeSinceStartup - _enginesAt > 1f)
            {
                double ignoredThrust, ignoredIsp;
                AutoStaging.Engines(_vessel, _engines, out ignoredThrust, out ignoredIsp);
                _enginesAt = Time.realtimeSinceStartup;
            }

            double apoapsis = _vessel.orbit.ApA;
            CelestialBody body = _vessel.mainBody;
            switch (Current)
            {
                case Phase.Wait:
                    WaitForPlane();
                    break;

                case Phase.Vertical:
                    CheckTurn();
                    break;

                case Phase.Turn:
                    if (apoapsis >= _settings.Altitude)
                    {
                        Current = Phase.Coast;
                        Debug.Log(string.Format(CultureInfo.InvariantCulture,
                            "[KerbNavigator] взлёт: апоцентр {0:0.0} км, двигатели выключены на высоте {1:0.0} км{2}",
                            apoapsis / 1000.0, _vessel.altitude / 1000.0, PlaneLine()));
                    }
                    break;

                case Phase.Coast:
                    bool inAtmosphere = body.atmosphere && _vessel.altitude < body.atmosphereDepth;
                    if (!inAtmosphere)
                    {
                        Circularize();
                        return;
                    }
                    if (apoapsis < _settings.Altitude * (1.0 - CoastLoss))
                    {
                        _boost = true;
                    }
                    else if (apoapsis >= _settings.Altitude)
                    {
                        _boost = false;
                    }
                    break;
            }

            // Пока ждём плоскость, двигатели молчат - и ступени не трогаем.
            if (Current != Phase.Wait)
            {
                HoldRcs();
            }
            if (_settings.AutoStage && Current != Phase.Wait && !CheckStaging())
            {
                return;
            }

            if (_vessel == FlightGlobals.ActiveVessel)
            {
                FlightInputHandler.state.mainThrottle = _throttle;
            }
        }

        /// <summary>
        /// Шаг физики: куда смотреть и ведём туда. Вертикально и в развороте - по
        /// профилю, в атмосфере - не дальше предела угла атаки от скорости; к
        /// апоцентру - по скорости: у поверхности - относительно неё, выше -
        /// орбитальной. На земле не правим: ни поворачивать, ни ломать опоры незачем.
        /// </summary>
        private void Steer(FlightCtrlState state)
        {
            // Ждём плоскость - аппарат стоит.
            if (Current == Phase.Idle || Current == Phase.Wait || _vessel == null)
            {
                return;
            }

            Vec3 up = V(_vessel.upAxis);
            Vec3 north = V(_vessel.north);
            Vec3 east = V(_vessel.east);
            Vec3 nose, belly;
            if (Current == Phase.Coast)
            {
                CelestialBody body = _vessel.mainBody;
                bool low = body.atmosphere && _vessel.altitude < body.atmosphereDepth;
                Vec3 velocity = V(low ? _vessel.srf_velocity : _vessel.obt_velocity);
                nose = velocity.Length > 1e-3 ? velocity / velocity.Length : V(_vessel.ReferenceTransform.up);
                belly = Perpendicular(V(_vessel.ReferenceTransform.forward), nose);
                Pitch = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(nose, up)))) * 180.0 / Math.PI;
            }
            else
            {
                Heading = HeadingNow();
                Pitch = Current == Phase.Vertical
                    ? 90.0
                    : AscentProfile.Pitch(_vessel.altitude, _turnFrom, _settings.TurnEnd, AscentProfile.Shape);
                AscentProfile.Attitude(up, north, east, Pitch, Heading, _roll, out nose, out belly);
                if (_settings.LimitAoa && _vessel.srfSpeed > 1.0)
                {
                    Vec3 limited = AscentProfile.LimitAngle(nose, V(_vessel.srf_velocity), AngleLimit());
                    belly = Perpendicular(belly, limited);
                    nose = limited;
                }
            }

            if (_vessel.LandedOrSplashed || _vessel.situation == Vessel.Situations.PRELAUNCH)
            {
                _hold.Reset();
            }
            else
            {
                _hold.Drive(_vessel, nose, belly, state);
            }
            Record(up, nose);
            LogPlane();
        }

        /// <summary>
        /// Предел угла атаки сейчас, градусы. Пока напор мал - только по напору
        /// (<see cref="AscentProfile.AngleOfAttackLimit"/>): воздух не опасен, а при сбросе
        /// ступени на высоте узкий предел лишь задержал бы разворот. Напор набран - ещё и по
        /// запасу момента (<see cref="AoaGuard"/>). Сброс деталей - по числу деталей: отвалилось
        /// что угодно, а равновесие сил уже другое. В журнале - без отладки: кувырок
        /// занимает 3 с, и разбирать его потом не по чему.
        /// </summary>
        private double AngleLimit()
        {
            double q = _vessel.dynamicPressurekPa;
            int parts = _vessel.parts.Count;
            bool dropped = parts < _guardParts;
            _guardParts = parts;
            if (q < AscentProfile.AoaFadeout)
            {
                _guard.Reset();
                return AscentProfile.AngleOfAttackLimit(q);
            }

            Transform reference = _vessel.ReferenceTransform;
            Vec3 axis = V(reference.up);
            Vec3 velocity = V(_vessel.srf_velocity);
            if (dropped)
            {
                _guard.Dropped(OrbitShape.Angle(axis, velocity));
                _guardSaid = false;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: отвалились детали при напоре {0:0.0} кПа - предел угла атаки {1:0.0}°",
                    q, _guard.Allowed));
            }
            double allowed = _guard.Step(V(reference.right), axis, V(reference.forward), velocity, V(_air.Of(_vessel)),
                _hold.Available, TimeWarp.fixedDeltaTime);
            if (_guard.Closing && !_guardSaid)
            {
                _guardSaid = true;
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: воздух уводит нос, {0:0.0} кН·м из {1:0.0} - предел угла атаки сжимается с {2:0.0}°, напор {3:0.0} кПа, высота {4:0} м",
                    _guard.Away, _guard.Control, allowed, q, _vessel.altitude));
            }
            return allowed;
        }

        /// <summary>
        /// Строка в журнал раз в секунду игрового времени: t - с начала подъёма, с; h -
        /// высота, м; v - скорость относительно воздуха, м/с; путь, ось, профиль, цель -
        /// углы над горизонтом: скорости, носа, кривой разворота и того, куда ведём с
        /// пределом, °; к_скорости и к_цели - насколько нос от них, °; q - напор, кПа;
        /// M - число Маха; Ап - апоцентр, км; ε - наибольшее ускорение вращения,
        /// доля - доля момента, ω - скорость вращения, °/с² и °/с, все три по осям
        /// тангаж/крен/рыскание; масса, т; тяга, кН; предел - предел угла атаки по запасу
        /// момента, °; воздух - момент, уводящий нос от скорости, и момент управления
        /// вокруг той же оси, кН·м (<see cref="AoaGuard"/>).
        /// </summary>
        private void Record(Vec3 up, Vec3 nose)
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _recordAt || !DebugMode.On)
            {
                return;
            }
            _recordAt = now + RecordStep;

            const double deg = 180.0 / Math.PI;
            Vec3 axis = V(_vessel.ReferenceTransform.up);
            Vec3 velocity = V(_vessel.srf_velocity);
            Vector3d rate = _vessel.angularVelocityD;
            var values = new object[]
            {
                now - _startedAt, Current, _vessel.altitude, _vessel.srfSpeed,
                velocity.Length > 1.0 ? Elevation(velocity, up) : 90.0, Elevation(axis, up), Pitch, Elevation(nose, up),
                velocity.Length > 1.0 ? OrbitShape.Angle(axis, velocity) : 0.0, OrbitShape.Angle(axis, nose),
                _vessel.dynamicPressurekPa, _vessel.mach, _vessel.orbit.ApA / 1000.0,
                _hold.Accel.X * deg, _hold.Accel.Y * deg, _hold.Accel.Z * deg,
                _hold.Demand.X, _hold.Demand.Y, _hold.Demand.Z,
                rate.x * deg, rate.y * deg, rate.z * deg,
                _vessel.totalMass, AutoStaging.Thrust(_engines),
                _guard.Allowed, _guard.Away, _guard.Control,
            };
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: t={0:0.0} {1} h={2:0} v={3:0.0} путь={4:0.0} ось={5:0.0} профиль={6:0.0} цель={7:0.0} "
                + "к_скорости={8:0.0} к_цели={9:0.0} q={10:0.0} M={11:0.00} Ап={12:0.0} ε={13:0.00}/{14:0.00}/{15:0.00} "
                + "доля={16:0.00}/{17:0.00}/{18:0.00} ω={19:0.00}/{20:0.00}/{21:0.00} масса={22:0} тяга={23:0} "
                + "предел={24:0.0} воздух={25:0.0}/{26:0.0}", values));
        }

        /// <summary>Угол вектора над горизонтом, градусы.</summary>
        private static double Elevation(Vec3 v, Vec3 up)
        {
            return Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(v, up) / v.Length))) * 180.0 / Math.PI;
        }

        /// <summary>
        /// Шаг физики: тяга. До апоцентра - полная, у него убывает
        /// (<see cref="AscentProfile.ApoapsisThrottle"/>); работающих двигателей
        /// нет - рычаг вверх, чтобы Update заметил выгорание при открытом рычаге.
        /// К апоцентру - ноль или подтяжка. Рычаг - сразу на нужную тягу, и вверх
        /// тоже: до 2026-11-02 тяга росла плавно, за 2 с (<see cref="Burn.Rise"/>,
        /// как у исполнителя узла), и новая ступень набирала её с нуля - при
        /// взлёте это потеря скорости, автор попросил без задержек.
        /// </summary>
        private void Drive(FlightCtrlState state)
        {
            if (Current == Phase.Idle || Current == Phase.Wait || _vessel == null)
            {
                state.mainThrottle = 0f;
                return;
            }

            double target;
            if (Current == Phase.Coast)
            {
                target = _boost ? CoastThrottle : 0.0;
            }
            else
            {
                target = AscentProfile.ApoapsisThrottle(_vessel.orbit.ApA, _settings.Altitude);
                if (AutoStaging.MaxThrust(_engines) <= 0.0)
                {
                    target = 1.0;
                }
            }
            _throttle = (float)target;
            state.mainThrottle = _throttle;
        }

        /// <summary>
        /// Ступени по общим правилам. На земле с тягой - отпустить пусковые
        /// опоры; выгорели ускорители, а центральный работает, - сбросить их;
        /// не осталось работающих двигателей при открытом рычаге - следующая
        /// ступень, сразу на полной тяге. Нельзя - стоп с
        /// причиной, блокировка - ждём. <c>false</c> - взлёт кончился.
        /// </summary>
        private bool CheckStaging()
        {
            float now = Time.realtimeSinceStartup;
            if (now - _stagedAt < StagePostDelay || !StageManager.CanSeparate)
            {
                return true;
            }

            double running, ignoredIsp;
            AutoStaging.Engines(_vessel, null, out running, out ignoredIsp);
            bool grounded = _vessel.LandedOrSplashed || _vessel.situation == Vessel.Situations.PRELAUNCH;

            if (grounded && running > 0.0 && AutoStaging.Thrust(_engines) > 0.0)
            {
                if (_thrustOnGroundAt < 0f)
                {
                    _thrustOnGroundAt = now;
                }
                if (now - _thrustOnGroundAt >= ClampDelay && AutoStaging.ReleasesClamps(_vessel))
                {
                    StageNow("ascClamps");
                    return true;
                }
            }
            else
            {
                _thrustOnGroundAt = -1f;
            }

            if (running > 0.0 && AutoStaging.DropsSpent(_vessel))
            {
                StageNow("ascDrop");
                return true;
            }

            if (running > 0.0 || _throttle <= 0f)
            {
                _noThrustAt = -1f;
                if (running > 0.0 && AutoStaging.Thrust(_engines) > 0.0)
                {
                    _stagings = 0;
                    Staging = null;
                    Igniting = false;
                }
                // Рычаг на нуле - выгоревшее едет на аппарате до скругления. Другой автопилот
                // ступени меняет не глядя на рычаг: у автора (2026-11-02) ускорители
                // отцепились без тяги и ещё 160 с летели рядом, чуть не задели аппарат.
                else if (Current == Phase.Coast && running <= 0.0 && !_keptSpent)
                {
                    _keptSpent = true;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] взлёт: двигатели выгорели при нулевом рычаге на высоте {0:0} м - ступень сменит скругление",
                        _vessel.altitude));
                }
                return true;
            }

            if (_noThrustAt < 0f)
            {
                _noThrustAt = now;
            }
            double preDelay = Igniting && _stagings == 0 ? 0.0 : StagePreDelay;
            if (now - _noThrustAt < preDelay)
            {
                return true;
            }

            string blocker = _stagings >= MaxStagings ? "execNoStage" : AutoStaging.Blocker(_vessel);
            if (blocker == "execStageLocked")
            {
                Staging = "ascStageLocked";
                return true;
            }
            if (blocker != null)
            {
                Finish(AscentKey(blocker));
                return false;
            }
            StageNow(Igniting ? "ascIgnite" : "ascStage");
            return true;
        }

        /// <summary>
        /// Переключить ступень. Рычаг не трогаем: новые двигатели сразу на той
        /// тяге, что нужна (до 2026-11-02 - с нуля, чтобы не ударом).
        /// </summary>
        private void StageNow(string key)
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: {0} на высоте {1:0} м, переключаю на {2}", key, _vessel.altitude,
                _vessel.currentStage - 1));
            StageManager.ActivateNextStage();
            _stagings++;
            _stagedAt = Time.realtimeSinceStartup;
            _noThrustAt = -1f;
            _enginesAt = -100f;
            Staging = key;
        }

        /// <summary>
        /// RCS на смене ступени (2026-11-02, просьба автора). Взлёты
        /// «Space-Hotel-Lander-Kerbin-20» терялись на сбросе ускорителей на
        /// ~20 км: с ними уходили 16 рулевых стабилизаторов, а новая ступень ещё
        /// не тянула - и поворачивать сопло было нечем; автор, взлетая сам,
        /// включил RCS заранее и вывел с первого раза. Теперь в воздухе, едва
        /// ступень сменилась (автоступенями или игроком) или двигатели заглохли
        /// при открытом рычаге, RCS включается - если был выключен - и
        /// выключается, когда двигатели проработали с тягой <see cref="RcsHold"/>.
        /// Включённый игроком RCS не трогаем; на весь взлёт не включаем - это
        /// монотопливо на каждый доворот.
        /// </summary>
        private void HoldRcs()
        {
            if (_vessel != FlightGlobals.ActiveVessel)
            {
                return;
            }
            float now = Time.realtimeSinceStartup;
            int stage = _vessel.currentStage;
            bool staged = stage != _rcsStage;
            _rcsStage = stage;
            double running, ignoredIsp;
            AutoStaging.Engines(_vessel, null, out running, out ignoredIsp);
            bool pushing = running > 0.0 && AutoStaging.Thrust(_engines) > 0.0;
            bool grounded = _vessel.LandedOrSplashed || _vessel.situation == Vessel.Situations.PRELAUNCH;

            if (!grounded && (staged || (!pushing && _throttle > 0f)))
            {
                _pushingAt = -1f;
                if (!_rcsOurs && !_vessel.ActionGroups[KSPActionGroup.RCS])
                {
                    _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, true);
                    _rcsOurs = true;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] взлёт: RCS включён на смене ступени, высота {0:0} м", _vessel.altitude));
                }
                return;
            }
            if (!_rcsOurs)
            {
                return;
            }
            if (!pushing)
            {
                _pushingAt = -1f;
                return;
            }
            if (_pushingAt < 0f)
            {
                _pushingAt = now;
            }
            else if (now - _pushingAt >= RcsHold)
            {
                ReleaseRcs("новая ступень тянет");
            }
        }

        /// <summary>Выключить RCS, если его включил автопилот и игрок не выключил сам.</summary>
        private void ReleaseRcs(string why)
        {
            if (!_rcsOurs)
            {
                return;
            }
            _rcsOurs = false;
            _pushingAt = -1f;
            if (_vessel != null && _vessel == FlightGlobals.ActiveVessel && _vessel.ActionGroups[KSPActionGroup.RCS])
            {
                _vessel.ActionGroups.SetGroup(KSPActionGroup.RCS, false);
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: RCS выключен - {0}, высота {1:0} м", why, _vessel.altitude));
            }
        }

        /// <summary>Ключи исполнителя про ступени - в ключи взлёта: там «узел оставлен», здесь его нет.</summary>
        private static string AscentKey(string blocker)
        {
            switch (blocker)
            {
                case "execNoStage":
                    return "ascNoStage";
                case "execStageEngines":
                    return "ascStageEngines";
                case "execStageChute":
                    return "ascStageChute";
                default:
                    return blocker;
            }
        }

        /// <summary>
        /// Вне атмосферы: узел скругления в ближайшем апоцентре - тот же, что
        /// у операции «Скруглить орбиту», - и исполнителю. Скругление выключено
        /// - просто конец взлёта.
        /// </summary>
        private void Circularize()
        {
            Vessel vessel = _vessel;
            Finish("ascHanded");
            try
            {
                double now = Planetarium.GetUniversalTime();
                OrbitShape shape = NodePlanner.Shape(vessel.orbit, now);
                double t = shape.NextApoapsis(now + 1.0);
                if (double.IsNaN(t))
                {
                    Outcome = "ascCoastDone";
                    return;
                }
                Vec3 r, v;
                shape.StateAt(t, out r, out v);
                string how;
                Vec3 dv = CircularizeBurn(vessel.orbit, t, r, v, shape.Mu, out how);
                var plans = new List<NodePlan> { new NodePlan(t, r, v, dv) };
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: узел скругления через {0:0} с, Δv {1:0.0} м/с, {2}", t - now, dv.Length, how));
                Vec3 endR, endV;
                double endT;
                NodePlan? raise = SecondNode(vessel, shape.Mu, t, r, v + dv, out endT, out endR, out endV);
                if (raise.HasValue)
                {
                    plans.Add(raise.Value);
                    SecondAt = raise.Value.Time;
                }
                NodePlan? turn = PlaneNode(shape.Mu, endT, endR, endV);
                if (turn.HasValue)
                {
                    plans.Add(turn.Value);
                    ThirdAt = turn.Value.Time;
                }
                NodePlanner.Place(vessel, plans);

                string error = _executor.Start();
                if (error != null)
                {
                    Outcome = "ascNodeOnly";
                    HandoverError = error;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[KerbNavigator] узел скругления после взлёта не построился: " + e);
                Outcome = "ascCoastDone";
            }
        }

        /// <summary>Меньше этого угла, °, плоскость не поворачиваем: третий узел не нужен.</summary>
        private const double PlaneTurnMin = 0.05;

        /// <summary>
        /// Поворот плоскости дешевле этого, м/с, не ставим (2026-12-15: узлы в 2-5 м/с не стоили разворота и прогрева). И для заданной плоскости,
        /// и для плоскости цели: мелкую ошибку для сближения выберет сам <c>RendezvousPilot</c>, он совмещает плоскости первым шагом.
        /// </summary>
        private const double PlaneTurnMinDeltaV = 20.0;

        /// <summary>
        /// Третий узел (2026-12-09): поворот в заданную плоскость после всех узлов взлёта. Повернуть плоскость можно только
        /// там, где она пересекает нужную, - на линии <c>n × nₜ</c>; из двух точек берётся та, где Δv меньше (у вытянутой
        /// орбиты - ближе к апоцентру). Радиальная скорость остаётся, горизонтальная той же величины ложится в нужную
        /// плоскость. Состояние - после предыдущих узлов. <c>null</c> - плоскости нет или угол меньше
        /// <see cref="PlaneTurnMin"/>.
        /// </summary>
        private NodePlan? PlaneNode(double mu, double after, Vec3 position, Vec3 velocity)
        {
            Orbit plane = _settings.InPlane ? _settings.PlaneOrbit : null;
            if (plane == null)
            {
                return null;
            }
            Vec3 rt, vt;
            NodePlanner.StateOf(plane)(after, out rt, out vt);
            OrbitShape shape = OrbitShape.Of(position, velocity, mu, after);
            double at, angle;
            Vec3 r, v, dv;
            if (!AscentNodes.PlaneTurn(shape, after, Vec3.Cross(rt, vt), PlaneTurnMin, MaxCircularizeTurn, PlaneTurnMinDeltaV,
                    out at, out r, out v, out dv, out angle))
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: до плоскости {0:0.00}° - поворот плоскости не ставлю (угол вне границ или Δv меньше порога)", angle));
                return null;
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: узел поворота в плоскость через {0:0} с после предыдущего, угол {1:0.00}°, Δv {2:0.0} м/с",
                at - after, angle, dv.Length));
            return new NodePlan(at, r, v, dv);
        }

        /// <summary>
        /// Аппарат относительно заданной плоскости сейчас (2026-12-09, журнал): <paramref name="off"/> - угол от плоскости
        /// до точки, где он, °; <paramref name="tilt"/> - угол между плоскостью его орбиты и заданной, °.
        /// </summary>
        private bool PlaneOff(out double off, out double tilt)
        {
            off = double.NaN;
            tilt = double.NaN;
            Orbit plane = _settings != null && _settings.InPlane ? _settings.PlaneOrbit : null;
            if (plane == null || _vessel == null || _vessel.orbit == null)
            {
                return false;
            }
            double now = Planetarium.GetUniversalTime();
            Vec3 r, v, rt, vt;
            NodePlanner.StateOf(_vessel.orbit)(now, out r, out v);
            NodePlanner.StateOf(plane)(now, out rt, out vt);
            Vec3 n = Vec3.Cross(rt, vt);
            off = Math.Asin(Math.Max(-1.0, Math.Min(1.0, Vec3.Dot(n, r) / (n.Length * r.Length)))) * 180.0 / Math.PI;
            tilt = OrbitShape.Angle(Vec3.Cross(r, v), n);
            return true;
        }

        /// <summary>Строка журнала об отклонении от плоскости; пусто - плоскости нет.</summary>
        private string PlaneLine()
        {
            double off, tilt;
            return PlaneOff(out off, out tilt)
                ? string.Format(CultureInfo.InvariantCulture, ", от плоскости {0:0.000}°, плоскость орбиты к ней {1:0.000}°", off, tilt)
                : string.Empty;
        }

        /// <summary>На подъёме - раз в секунду игры строка об отклонении от плоскости (2026-12-09: найти, откуда 2°).</summary>
        private void LogPlane()
        {
            double now = Planetarium.GetUniversalTime();
            if (now < _planeLogAt || _settings == null || !_settings.InPlane)
            {
                return;
            }
            _planeLogAt = now + 1.0;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: плоскость, UT {0:0.0}, высота {1:0.0} км, курс {2:0.0}°{3}",
                now, _vessel.altitude / 1000.0, Heading, PlaneLine()));
        }

        /// <summary>Дальше этого, °, скругление от хода не поворачивает: что-то не так - по ходу, как раньше.</summary>
        private const double MaxCircularizeTurn = 30.0;

        /// <summary>
        /// Второй узел взлёта (2026-12-09): итоговый апоцентр выше круговой орбиты подъёма - один прогрев по ходу,
        /// после которого перицентр остаётся в точке прогрева, а апоцентр - напротив. Точка - там, где аргумент широты
        /// равен ω (восходящий узел плюс ω/360 периода по круговой орбите, не раньше чем через две минуты после
        /// первого узла); ω не задан - через четверть периода после первого. Скорость по vis-viva
        /// <c>v² = 2μ·ra / (rp·(ra + rp))</c>, <c>rp</c> - радиус точки. Состояние - после первого узла (круговое).
        /// <c>null</c> - второй узел не нужен.
        /// </summary>
        private NodePlan? SecondNode(Vessel vessel, double mu, double firstAt, Vec3 position, Vec3 velocity,
            out double endAt, out Vec3 endPosition, out Vec3 endVelocity)
        {
            endAt = firstAt;
            endPosition = position;
            endVelocity = velocity;
            double ra = vessel.mainBody.Radius + _settings.Apoapsis;
            if (_settings.Apoapsis <= _settings.Altitude + 1000.0)
            {
                return null;
            }
            OrbitShape circle = OrbitShape.Of(position, velocity, mu, firstAt);
            double at;
            Vec3 r, v, dv;
            if (!AscentNodes.Raise(circle, firstAt, _settings.Argument, NodePlanner.North(vessel.orbit), ra,
                    out at, out r, out v, out dv))
            {
                return null;
            }
            endAt = at;
            endPosition = r;
            endVelocity = v + dv;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[KerbNavigator] взлёт: второй узел через {0:0} с после первого, Δv {1:0.0} м/с, апоцентр {2:0} км, ω {3}",
                at - firstAt, dv.Length, _settings.Apoapsis / 1000.0,
                double.IsNaN(_settings.Argument) ? "не задан" : _settings.Argument.ToString("0.0", CultureInfo.InvariantCulture) + "°"));
            return new NodePlan(at, r, v, dv);
        }

        /// <summary>
        /// Импульс скругления в апоцентре (2026-11-01): в плоскость цели или на
        /// заданное наклонение, а не просто по ходу. Двигатели взлёта
        /// выключаются, как только дорос апоцентр, - у малых тел на нескольких
        /// километрах, при горизонтальной скорости в десятки м/с. Поправка курса
        /// на вращение тела посчитана для круговой скорости, а при малой
        /// скорости вращение сбивает направление сильнее: с Айка (широта 48°,
        /// вращение 8 м/с на восток) взлёт в плоскость Дюнолёта дал 5,25° к ней -
        /// старт был вовремя, курс по плоскости 210,6°, а по инерции вышло
        /// 205,4°. Скругление по ходу эту ошибку закрепляло; это - поворачивает
        /// в нужную плоскость, и при малой скорости почти даром (у Айка +3 м/с).
        /// Остаётся смещение самой точки от плоскости - доли градуса.
        /// </summary>
        private Vec3 CircularizeBurn(Orbit orbit, double t, Vec3 r, Vec3 v, double mu, out string how)
        {
            Vec3 plain;
            OrbitBurn.Circularize(r, v, mu, out plain);
            how = "по ходу";
            Vec3 normal;
            if (_settings.InPlane)
            {
                Orbit plane = _settings.PlaneOrbit;
                if (plane == null || plane.referenceBody != orbit.referenceBody)
                {
                    return plain;
                }
                Vec3 rt, vt;
                NodePlanner.StateOf(plane)(t, out rt, out vt);
                normal = Vec3.Cross(rt, vt);
            }
            else if (!OrbitBurn.InclinedPlane(r, v, NodePlanner.North(orbit), _settings.Inclination, out normal))
            {
                return plain;
            }

            Vec3 turned;
            if (OrbitBurn.CircularizeInPlane(r, v, mu, normal, out turned) != PlanTrouble.None)
            {
                return plain;
            }
            double angle = OrbitShape.Angle(v + turned, v + plain);
            if (angle > MaxCircularizeTurn)
            {
                Debug.LogWarning(string.Format(CultureInfo.InvariantCulture,
                    "[KerbNavigator] взлёт: скругление в плоскость повернуло бы на {0:0.0}° - скругляю по ходу", angle));
                return plain;
            }
            how = string.Format(CultureInfo.InvariantCulture, "{0}, поворот {1:0.00}°",
                _settings.InPlane ? "в плоскость" : "на наклонение", angle);
            return turned;
        }

        private void Finish(string outcome)
        {
            if (_vessel != null)
            {
                ReleaseRcs("взлёт кончился");
                Detach();
                if (_vessel == FlightGlobals.ActiveVessel)
                {
                    FlightInputHandler.state.mainThrottle = 0f;
                    // Остановили, пока ждали плоскость, - и ускорение до неё тоже.
                    if (Current == Phase.Wait && TimeWarp.fetch != null)
                    {
                        TimeWarp.fetch.CancelAutoWarp(0, false);
                    }
                    // Регулятор отцеплен: держит SAS, если он есть, - где сейчас.
                    if (_vessel.Autopilot != null && _vessel.Autopilot.SAS != null && _vessel.ReferenceTransform != null
                        && _vessel.Autopilot.CanSetMode(VesselAutopilot.AutopilotMode.StabilityAssist))
                    {
                        _vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
                        _vessel.Autopilot.SetMode(VesselAutopilot.AutopilotMode.StabilityAssist);
                        _vessel.Autopilot.SAS.LockRotation(_vessel.ReferenceTransform.rotation);
                        _vessel.Autopilot.SAS.SetTargetOrientation(_vessel.ReferenceTransform.up, false);
                    }
                }
                else
                {
                    // Сменили аппарат посреди взлёта (2026-11-06): газ неактивного - в его ctrlState, игра его
                    // не обнуляет, и брошенная ракета, по коду игры, тянула бы дальше без руля
                    // (KSP-PLUGIN-LESSONS.md, «Неактивный аппарат держит газ»).
                    _vessel.ctrlState.mainThrottle = 0f;
                    Debug.Log(string.Format(CultureInfo.InvariantCulture,
                        "[KerbNavigator] взлёт: «{0}» уже не активный - газ в ноль", _vessel.GetDisplayName()));
                }
                FinalApoapsis = _vessel.orbit != null ? _vessel.orbit.ApA : double.NaN;
            }
            Debug.Log("[KerbNavigator] взлёт: " + outcome);
            Outcome = outcome;
            Current = Phase.Idle;
            Igniting = false;
            Staging = null;
            _vessel = null;
            _throttle = 0f;
            _boost = false;
        }

        private void Detach()
        {
            if (_vessel != null)
            {
                _vessel.OnFlyByWire -= Steer;
                _vessel.OnFlyByWire -= Drive;
            }
        }

        /// <summary>
        /// Курс на наклонение с нынешней широты: круговая скорость на высоте
        /// орбиты и скорость вращения поверхности под аппаратом. В плоскость
        /// цели - инерциальный курс самой плоскости над аппаратом
        /// (<see cref="PlaneLaunch.Azimuth"/>) с той же поправкой; плоскость над
        /// стартом не проходит - наклонение, равное широте старта.
        /// </summary>
        private double HeadingNow()
        {
            CelestialBody body = _vessel.mainBody;
            double orbit = Math.Sqrt(body.gravParameter / (body.Radius + _settings.Altitude));
            double surface = body.rotates && body.rotationPeriod > 0.0
                ? 2.0 * Math.PI * (body.Radius + _vessel.altitude) * Math.Cos(_vessel.latitude * Math.PI / 180.0)
                  / body.rotationPeriod
                : 0.0;
            if (_settings.InPlane)
            {
                Orbit plane = _settings.PlaneOrbit;
                if (Window.Reachable && plane != null)
                {
                    double azimuth = PlaneLaunch.Azimuth(V(_vessel.upAxis), V(_vessel.north), V(_vessel.east), Normal(plane));
                    return AscentProfile.HeadingFromAzimuth(azimuth, orbit, surface);
                }
                return AscentProfile.Heading(_closestInclination, _vessel.latitude, orbit, surface);
            }
            return AscentProfile.Heading(_settings.Inclination, _vessel.latitude, orbit, surface);
        }

        /// <summary>Вектор <paramref name="v"/> без составляющей вдоль <paramref name="axis"/> - единичный; выродился - любой перпендикуляр.</summary>
        private static Vec3 Perpendicular(Vec3 v, Vec3 axis)
        {
            Vec3 p = v - axis * Vec3.Dot(v, axis);
            double length = p.Length;
            if (length > 1e-6)
            {
                return p / length;
            }
            Vec3 any = Math.Abs(axis.X) < 0.9 ? new Vec3(1.0, 0.0, 0.0) : new Vec3(0.0, 1.0, 0.0);
            p = any - axis * Vec3.Dot(any, axis);
            return p / p.Length;
        }

        private static Vec3 V(Vector3d v)
        {
            return new Vec3(v.x, v.y, v.z);
        }

        private static Vec3 V(Vector3 v)
        {
            return new Vec3(v.x, v.y, v.z);
        }
    }
}
