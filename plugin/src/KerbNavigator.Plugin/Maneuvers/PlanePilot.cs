using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Мост автопилота самолёта (<see cref="PlaneFlight"/>) к игре (2026-12-11): углы и скорости - из аппарата, чем рулить -
    /// из моментов рулей, маховиков и подвеса (<see cref="AttitudeHold.Torque"/>), назад - входы, газ, носовое колесо и
    /// шасси. Всё ведётся из <c>Vessel.OnFlyByWire</c>.
    /// </summary>
    internal sealed class PlanePilot
    {
        private const string Tag = "[KerbNavigator] самолёт";

        /// <summary>Пилот отклонил ось дальше этого от триммера - ось его, как у других автопилотов.</summary>
        private const float ManualInput = 0.1f;

        private readonly AttitudeHold _torque = new AttitudeHold();
        private PlaneFlight _flight;
        private Vessel _vessel;
        private bool _sas, _gearUp, _gearDown, _brakes;
        private PlaneRunway _runway, _axis;
        private double _logAt, _engineAt;
        private float _throttle;

        /// <summary>Идёт набор после взлёта: «Удерживать» тогда прерывает его и фиксирует текущую высоту (2026-12-15, просьба автора).</summary>
        private bool _takeoff;
        private int _passed;

        /// <summary>Дальше этого от порога, лицом от него, на взлёт может не хватить полосы, м.</summary>
        private const double RunwayLeft = 1500.0;

        /// <summary>Ближе к цели набора, чем это, набор считается законченным, м.</summary>
        private const double ClimbDone = 30.0;

        /// <summary>Ниже этой высоты над землёй при посадке физическое ускорение времени выключается, м.</summary>
        private const double WarpOffHeight = 200.0;

        public bool Running
        {
            get { return _flight != null; }
        }

        public PlaneStage Stage
        {
            get { return _flight != null ? _flight.Stage : PlaneStage.Fly; }
        }

        public double Altitude { get; private set; }

        public double Heading { get; private set; }

        public double Speed { get; private set; }

        public double TargetAltitude
        {
            get { return _flight != null ? _flight.TargetAltitude : 0.0; }
        }

        public double TargetHeading
        {
            get { return _flight != null ? _flight.TargetHeading : 0.0; }
        }

        public double TargetSpeed
        {
            get { return _flight != null ? _flight.TargetSpeed : 0.0; }
        }

        /// <summary>Ключ строки о том, чем кончилось; <c>null</c> - нечего сказать.</summary>
        public string Outcome { get; private set; }

        /// <summary>Взлёт с места; ключ строки, почему нельзя, или <c>null</c>.</summary>
        public string TakeOff(double altitude, double? heading, double speed)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || !vessel.Landed || vessel.srfSpeed > 5.0)
            {
                return "planeNotLanded";
            }
            List<ModuleEngines> jets = Jets(vessel);
            if (jets.Count == 0)
            {
                return "planeNoJets";
            }
            // 2026-12-15: после посадки самолёт стоял в 2134 м от порога, до конца полосы оставалось метров 350, взлёт ушёл на
            // траву и ударил хвостом. Разбегу нужно 450-500 м, а длины полосы игра не отдаёт, поэтому отказ только когда
            // самолёт далеко от порога и смотрит дальше от него.
            PlaneRunway behind = Home;
            if (behind != null && behind.Body == vessel.mainBody)
            {
                double passed, aside, up;
                behind.Locate(vessel, out passed, out aside, out up);
                if (passed > RunwayLeft && Math.Abs(aside) < 100.0 && Math.Abs(PlaneFlight.Turn(Read(vessel).Heading, behind.Heading)) < 30.0)
                {
                    return "planeRunwayEnd";
                }
            }
            foreach (ModuleEngines engine in jets)
            {
                if (!engine.EngineIgnited)
                {
                    engine.Activate();
                }
            }
            // Курс до отрыва - полосы, его пилот берёт сам; заданный - после набора безопасной высоты.
            PlaneState state = Read(vessel);
            // Полоса, на которую «Сесть» вернёт без щелчков (2026-12-15): порог - где стоял самолёт, курс - куда смотрел нос.
            // Если рядом полоса космодрома, ось берём у неё: самолёт мог стоять под углом, и держать надо ось (2026-12-15,
            // журнал автора: стоял на 93,5° при оси 90°, ушёл на траву).
            CelestialBody body = vessel.mainBody;
            string where;
            _axis = FindRunway(vessel, state.Heading, out where);
            if (_axis == null)
            {
                Log("ось полосы не найдена: " + where);
            }
            Home = _axis != null ? _axis
                : body.pqsController != null
                    ? new PlaneRunway(body, vessel.latitude, vessel.longitude,
                        body.Radius + body.TerrainAltitude(vessel.latitude, vessel.longitude, !body.ocean), state.Heading)
                    : null;
            Begin(vessel, PlaneFlight.TakeOff(altitude, heading ?? state.Heading, speed, _axis != null ? _axis.Heading : (double?)null));
            _takeoff = true;
            if (_axis != null)
            {
                double along, across, height;
                _axis.Locate(vessel, out along, out across, out height);
                Log(string.Format(CultureInfo.InvariantCulture,
                    "ось полосы {0}: курс {1:0.0}°, нос {2:0.0}°, от оси вбок {3:0.0} м", where, _axis.Heading, state.Heading, across));
            }
            vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
            Log(string.Format(CultureInfo.InvariantCulture,
                "взлёт: высота {0:0} м, курс {1:0}°, скорость {2:0} м/с; двигателей {3}, масса {4:0.00} т{5}",
                altitude, _flight.TargetHeading, speed, jets.Count, vessel.totalMass, Describe(jets)));
            return null;
        }

        /// <summary>
        /// «Лететь по точкам» (2026-12-16): с земли сначала взлёт, в воздухе - сразу. Высота и скорость - из полей, пустые -
        /// «как сейчас». Ключ строки, почему нельзя, или <c>null</c>.
        /// </summary>
        public string FlyRoute(double? altitude, double? speed, IList<RoverPoint> route)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            string refusal;
            if (vessel != null && vessel.Landed && _flight == null)
            {
                refusal = altitude == null || speed == null ? "planeBadValue" : TakeOff(altitude.Value, null, speed.Value);
            }
            else
            {
                if (_flight != null && _flight.Stage == PlaneStage.Fly)
                {
                    // Не через Hold: в наборе после взлёта он фиксирует нынешнюю высоту, а маршруту нужна заданная.
                    _takeoff = false;
                    _flight.Set(altitude ?? _flight.TargetAltitude, _flight.TargetHeading, speed ?? _flight.TargetSpeed);
                    refusal = null;
                }
                else
                {
                    refusal = Hold(altitude, null, speed);
                }
            }
            if (refusal != null)
            {
                return refusal;
            }
            _flight.Fly(route);
            _passed = 0;
            Log(string.Format(CultureInfo.InvariantCulture, "по точкам: {0}, высота {1:0} м, скорость {2:0} м/с", route.Count,
                _flight.TargetAltitude, _flight.TargetSpeed));
            CheckGround(vessel, route);
            return null;
        }

        /// <summary>Список точек поправили на ходу.</summary>
        public void SetRoute(IList<RoverPoint> route)
        {
            if (!Routing)
            {
                return;
            }
            _flight.Fly(route);
            _passed = 0;
            Log("по точкам: список изменён, точек " + route.Count);
            if (route.Count > 0)
            {
                CheckGround(_vessel, route);
            }
        }

        private bool _raised, _steep, _blocked;

        private void CheckGround(Vessel vessel, IList<RoverPoint> route)
        {
            CelestialBody body = vessel.mainBody;
            HighGround = null;
            if (body.pqsController == null)
            {
                return;
            }
            double highest = PlaneRoute.Highest(vessel.latitude, vessel.longitude, route, body.Radius,
                (latitude, longitude) => body.TerrainAltitude(latitude, longitude, !body.ocean));
            if (highest + PlaneRoute.Clearance > _flight.TargetAltitude)
            {
                HighGround = highest;
                Log(string.Format(CultureInfo.InvariantCulture, "по точкам: рельеф под маршрутом до {0:0} м, высота {1:0} м",
                    highest, _flight.TargetAltitude));
            }
        }

        public bool Routing
        {
            get { return _flight != null && _flight.Stage != PlaneStage.Land && _flight.Routing; }
        }

        /// <summary>Набор после взлёта ещё идёт: «Удерживать» сейчас зафиксирует нынешнюю высоту.</summary>
        public bool Climbing
        {
            get
            {
                return _takeoff && _flight != null && _flight.Stage == PlaneStage.Fly
                    && _vessel.altitude < _flight.TargetAltitude - ClimbDone;
            }
        }

        public bool Circling
        {
            get { return Routing && _flight.Circling; }
        }

        /// <summary>Пройдено точек с тех пор, как маршрут отдан автопилоту.</summary>
        public int Passed
        {
            get { return Routing ? _flight.Passed : 0; }
        }

        public double PointAway
        {
            get { return Routing ? _flight.PointAway : 0.0; }
        }

        /// <summary>Высота, до которой рельеф впереди поднял заданную, м; 0 - не поднял.</summary>
        public double TerrainFloor
        {
            get { return _flight != null ? _flight.TerrainFloor : 0.0; }
        }

        public bool TerrainSteep
        {
            get { return _flight != null && _flight.TerrainSteep; }
        }

        /// <summary>С этой стороны на полосу не сесть: препятствие в глиссаде.</summary>
        public bool ApproachBlocked
        {
            get { return _flight != null && _flight.ApproachBlocked; }
        }

        /// <summary>В журнал - только когда просмотр вперёд начал или перестал вмешиваться.</summary>
        private void LogTerrain()
        {
            bool raised = _flight.TerrainFloor > 0.0, steep = _flight.TerrainSteep;
            if (!_flight.ApproachBlocked)
            {
                _blocked = false;
            }
            else if (!_blocked)
            {
                _blocked = true;
                Log("заход закрыт: препятствие у полосы, ухожу на второй круг");
            }
            if (raised != _raised)
            {
                _raised = raised;
                Log(raised
                    ? string.Format(CultureInfo.InvariantCulture, "впереди рельеф: держу {0:0} м вместо {1:0} м",
                        _flight.TerrainFloor, _flight.TargetAltitude)
                    : "впереди рельеф пройден: снова заданная высота");
            }
            if (steep != _steep)
            {
                _steep = steep;
                if (steep)
                {
                    Log("впереди склон круче, чем самолёт сейчас набирает");
                }
            }
        }

        /// <summary>Высота рельефа под маршрутом, если она ближе запаса к высоте полёта; иначе <c>null</c>.</summary>
        public double? HighGround { get; private set; }

        /// <summary>Держать в воздухе или назначить новые цели на ходу; пустое - как сейчас.</summary>
        public string Hold(double? altitude, double? heading, double? speed)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.LandedOrSplashed)
            {
                return _flight != null ? "planeRollingBusy" : "planeNotFlying";
            }
            if (Jets(vessel).Count == 0)
            {
                return "planeNoJets";
            }
            PlaneState state = Read(vessel);
            bool climbing = _takeoff && _flight != null && _flight.Stage == PlaneStage.Fly
                && state.Altitude < _flight.TargetAltitude - ClimbDone;
            double toAltitude = climbing ? state.Altitude : altitude ?? (_flight != null ? _flight.TargetAltitude : state.Altitude);
            _takeoff = false;
            double toHeading = heading ?? (_flight != null ? _flight.TargetHeading : state.Heading);
            double toSpeed = speed ?? (_flight != null ? _flight.TargetSpeed : state.Speed);
            if (_flight == null)
            {
                Begin(vessel, PlaneFlight.Hold(toAltitude, toHeading, toSpeed, vessel.ctrlState.mainThrottle));
            }
            else if (_flight.Stage == PlaneStage.Land)
            {
                // «Удерживать» во время посадки - отказ от неё: уход вверх на заданные значения.
                _flight = PlaneFlight.Hold(toAltitude, toHeading, toSpeed, _throttle);
            }
            else
            {
                _flight.Set(toAltitude, toHeading, toSpeed);
            }
            Log(string.Format(CultureInfo.InvariantCulture, "держать: высота {0:0} м, курс {1:0}°, скорость {2:0} м/с",
                toAltitude, _flight.TargetHeading, toSpeed));
            return null;
        }

        /// <summary>
        /// Посадка на полосу (2026-12-15): начать в воздухе откуда угодно, самолёт сам выйдет на ось, снизится по глиссаде,
        /// выровняет, сядет и остановится. Ключ строки, почему нельзя, или <c>null</c>.
        /// </summary>
        public string Land(PlaneRunway runway, double speed)
        {
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel == null || vessel.LandedOrSplashed)
            {
                return "planeLandOnGround";
            }
            if (runway == null || runway.Body != vessel.mainBody)
            {
                return "planeNoRunway";
            }
            if (runway.Length < PlaneRunway.LeastLength)
            {
                return "planeRunwayShort";
            }
            if (Jets(vessel).Count == 0)
            {
                return "planeNoJets";
            }
            PlaneFlight flight = PlaneFlight.Land(runway.Heading, speed, _flight != null ? _throttle : vessel.ctrlState.mainThrottle);
            _runway = runway;
            if (_flight == null)
            {
                Begin(vessel, flight);
            }
            else
            {
                _flight = flight;
            }
            double along, across, height;
            runway.Locate(vessel, out along, out across, out height);
            Log(string.Format(CultureInfo.InvariantCulture,
                "посадка: полоса курс {0:0.0}°, длина {1:0} м, порог {2:0.0000}° {3:0.0000}°; скорость захода {4:0} м/с; сейчас {5:0} м от порога, {6:0} м вбок, {7:0} м над ним",
                runway.Heading, runway.Length, runway.ThresholdLatitude, runway.ThresholdLongitude, speed, along, across, height));
            return null;
        }

        /// <summary>
        /// Ось полосы космодрома под самолётом: у ближней точки появления (в пределах 3 км) берутся горизонтальные
        /// направления её вперёд и вправо, какое из них вдоль полосы, а какое поперёк, не известно (соглашения игры по
        /// файлам не проверить), поэтому берётся то, что ближе к носу самолёта и не дальше 25° от него, в сторону носа.
        /// </summary>
        private static PlaneRunway FindRunway(Vessel vessel, double nose, out string where)
        {
            where = null;
            CelestialBody body = vessel.mainBody;
            PSystemSetup setup = PSystemSetup.Instance;
            if (setup == null || body.pqsController == null)
            {
                return null;
            }
            Vector3d here = vessel.CoMD;
            double nearest = 3000.0;
            PlaneRunway found = null;
            var seen = new StringBuilder();
            foreach (LaunchSite site in setup.LaunchSites)
            {
                if (site == null || site.spawnPoints == null)
                {
                    continue;
                }
                // 2026-12-15: в полёте у точек появления нет объектов сцены, а у площадки бывает пустое Body: журнал автора
                // показал «точек в 10 км нет» на самом космодроме. Положение берём по широте и долготе точки, а Body - по
                // имени площадки, направление - у объекта, если он есть, иначе по имени полосы.
                CelestialBody siteBody = site.Body ?? setup.GetLaunchSiteBody(site.name);
                foreach (LaunchSite.SpawnPoint spawn in site.spawnPoints)
                {
                    if (spawn == null)
                    {
                        continue;
                    }
                    Transform transform = spawn.GetSpawnPointTransform();
                    Vector3d at;
                    if (transform != null)
                    {
                        at = transform.position;
                    }
                    else if (spawn.latlonaltSet)
                    {
                        at = body.GetWorldSurfacePosition(spawn.latitude, spawn.longitude, spawn.altitude);
                    }
                    else
                    {
                        seen.Append(site.name).Append('/').Append(spawn.name).Append(": ни объекта, ни координат; ");
                        continue;
                    }
                    double distance = (at - here).magnitude;
                    if (seen.Length < 600)
                    {
                        seen.Append(site.name).Append('/').Append(spawn.name)
                            .Append(siteBody == body ? "" : " (другое тело)")
                            .Append(transform != null ? " объект" : " координаты")
                            .Append(' ').Append(distance.ToString("0", CultureInfo.InvariantCulture)).Append(" м; ");
                    }
                    if (siteBody != body || distance >= nearest)
                    {
                        continue;
                    }
                    Vector3d up = (at - body.position).normalized;
                    Vector3d north = Vector3d.Exclude(up, (Vector3d)body.transform.up).normalized;
                    Vector3d east = Vector3d.Cross(up, north);
                    double best = 25.0, axis = double.NaN;
                    if (transform != null)
                    {
                        foreach (Vector3 direction in new[] { transform.forward, transform.right })
                        {
                            Vector3d flat = Vector3d.Exclude(up, (Vector3d)direction);
                            if (flat.magnitude < 0.5)
                            {
                                continue;
                            }
                            double course = (Degrees(Math.Atan2(Vector3d.Dot(flat, east), Vector3d.Dot(flat, north))) + 360.0) % 360.0;
                            if (Math.Abs(PlaneFlight.Turn(nose, course)) > 90.0)
                            {
                                course = (course + 180.0) % 360.0;
                            }
                            double off = Math.Abs(PlaneFlight.Turn(nose, course));
                            if (off < best)
                            {
                                best = off;
                                axis = course;
                            }
                        }
                    }
                    else if (Runwayish(site.name) || Runwayish(spawn.name))
                    {
                        // Объекта нет, а полоса космодрома идёт с востока на запад (09/27): ось - ближайший к носу из 90° и 270°.
                        double east90 = Math.Abs(PlaneFlight.Turn(nose, 90.0)), west270 = Math.Abs(PlaneFlight.Turn(nose, 270.0));
                        if (Math.Min(east90, west270) < best)
                        {
                            axis = east90 <= west270 ? 90.0 : 270.0;
                        }
                    }
                    if (double.IsNaN(axis))
                    {
                        continue;
                    }
                    double latitude, longitude, altitude;
                    body.GetLatLonAlt(at, out latitude, out longitude, out altitude);
                    nearest = distance;
                    where = site.name + "/" + spawn.name + ", " + distance.ToString("0", CultureInfo.InvariantCulture) + " м"
                        + (transform != null ? "" : ", по координатам");
                    found = new PlaneRunway(body, latitude, longitude, (at - body.position).magnitude, axis);
                }
            }
            // 2026-12-16: полосы KSC среди дополнительных космодромов нет, она в сооружениях космического центра. Из-за
            // этого ось не находилась и бралась по носу.
            PSystemSetup.SpaceCenterFacility runway = setup.GetSpaceCenterFacility("Runway");
            if (runway != null && runway.hostBody == body && runway.spawnPoints != null)
            {
                foreach (PSystemSetup.SpaceCenterFacility.SpawnPoint spawn in runway.spawnPoints)
                {
                    if (spawn == null)
                    {
                        continue;
                    }
                    Transform transform = spawn.GetSpawnPointTransform();
                    double latitude = spawn.latitude, longitude = spawn.longitude, altitude = spawn.altitude;
                    if (transform != null)
                    {
                        body.GetLatLonAlt(transform.position, out latitude, out longitude, out altitude);
                    }
                    Vector3d at = transform != null ? (Vector3d)transform.position
                        : body.GetWorldSurfacePosition(latitude, longitude, altitude);
                    double distance = (at - here).magnitude;
                    if (distance >= nearest)
                    {
                        continue;
                    }
                    double? axis = KscRunway.Heading(body.Radius, latitude, longitude, nose);
                    if (axis == null)
                    {
                        continue;
                    }
                    nearest = distance;
                    where = "Runway/" + spawn.name + ", " + distance.ToString("0", CultureInfo.InvariantCulture) + " м";
                    found = new PlaneRunway(body, latitude, longitude, (at - body.position).magnitude, axis.Value);
                }
            }
            if (found == null)
            {
                where = string.Format(CultureInfo.InvariantCulture, "{0}нос {1:0.0}°", seen.Length > 0 ? seen.ToString() : "площадок нет; ", nose);
            }
            return found;
        }

        private static bool Runwayish(string name)
        {
            return name != null && (name.IndexOf("runway", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("airfield", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("island", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>Полоса, с которой взлетел автопилот в этой игре; <c>null</c> - не взлетал.</summary>
        public PlaneRunway Home { get; private set; }

        /// <summary>Сцена сменилась: полоса взлёта относилась к прежнему аппарату.</summary>
        public void ForgetHome()
        {
            Home = null;
        }

        /// <summary>Фаза посадки, если идёт; иначе <c>null</c>.</summary>
        public LandPhase? Phase
        {
            get { return _flight != null && _flight.Stage == PlaneStage.Land ? _flight.Phase : (LandPhase?)null; }
        }

        /// <summary>Вдоль полосы от порога («-» до него), вбок, над порогом - для строки состояния, м.</summary>
        public double Along { get; private set; }

        public double Across { get; private set; }

        public double Above { get; private set; }

        public double ApproachSpeed
        {
            get { return _flight != null ? _flight.TargetSpeed : 0.0; }
        }

        public double RunwayHeading
        {
            get { return _flight != null ? _flight.TargetHeading : 0.0; }
        }

        private void Begin(Vessel vessel, PlaneFlight flight)
        {
            _flight = flight;
            _vessel = vessel;
            _torque.Reset();
            _gearUp = _gearDown = _brakes = false;
            _raised = _steep = _blocked = false;
            _logAt = _engineAt = double.NegativeInfinity;
            _throttle = vessel.ctrlState.mainThrottle;
            _sas = vessel.ActionGroups[KSPActionGroup.SAS];
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            Outcome = null;
            vessel.OnFlyByWire += Drive;
        }

        /// <summary>«Остановить»: на разбеге - газ в ноль и тормоза, в воздухе - отдать управление с тем же газом и SAS.</summary>
        public void Stop()
        {
            Release("planeReleased", "отключён");
        }

        public void Run()
        {
            if (_flight != null && (_vessel == null || _vessel != FlightGlobals.ActiveVessel))
            {
                Release("planeReleased", "брошен");
            }
            else if (_flight != null && _flight.Stage == PlaneStage.Aborted)
            {
                Release("planeAborted", "разбег прекращён: увело с курса полосы");
            }
            else if (_flight != null && _flight.Stage == PlaneStage.Landed)
            {
                Release("planeLanded", "сел и остановился");
            }
            else if (_flight != null && _flight.Stage == PlaneStage.Land && TimeWarp.CurrentRateIndex > 0
                && TimeWarp.WarpMode == TimeWarp.Modes.LOW && _vessel.radarAltitude < WarpOffHeight)
            {
                // 2026-12-15: заход шёл при физическом ускорении 4x (шаг физики 0,08 с), самолёт разбился на касании; связана ли
                // авария с ускорением, журнал не говорит, но грубый шаг физики на скорости 87 м/с ей не помогает.
                TimeWarp.SetRate(0, true, true);
                Log("ускорение времени выключено перед посадкой");
            }
        }

        private void Release(string outcome, string log)
        {
            if (_flight == null)
            {
                return;
            }
            _flight = null;
            Vessel vessel = _vessel;
            _vessel = null;
            Outcome = outcome;
            Log(log);
            if (vessel == null)
            {
                return;
            }
            vessel.OnFlyByWire -= Drive;
            bool ground = vessel.LandedOrSplashed;
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, ground ? _sas : true);
            if (ground)
            {
                vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            }
            // Без этого после отключения вернулся бы газ, стоявший у игрока до автопилота.
            float throttle = ground ? 0f : _throttle;
            vessel.ctrlState.mainThrottle = throttle;
            if (vessel == FlightGlobals.ActiveVessel)
            {
                FlightInputHandler.state.mainThrottle = throttle;
            }
        }

        private void Drive(FlightCtrlState state)
        {
            if (_flight == null || _vessel == null)
            {
                return;
            }
            PlaneState plane = Read(_vessel);
            bool roll = Manual(state.roll, state.rollTrim), pitch = Manual(state.pitch, state.pitchTrim),
                yaw = Manual(state.yaw, state.yawTrim);
            _flight.Forget(roll, pitch, yaw);
            if (_flight.Stage == PlaneStage.Roll)
            {
                Relight();
            }
            if (_flight.Stage == PlaneStage.Roll && _axis != null)
            {
                double along, across, height;
                _axis.Locate(_vessel, out along, out across, out height);
                plane.RunwayAcross = across;
            }
            if (_flight.Stage == PlaneStage.Land && _runway != null)
            {
                double along, across, height;
                _runway.Locate(_vessel, out along, out across, out height);
                plane.RunwayAlong = along;
                plane.RunwayAcross = across;
                plane.RunwayHeight = height;
                Along = along;
                Across = across;
                Above = height;
            }
            CelestialBody body = _vessel.mainBody;
            if (_flight.Terrain == null && body.pqsController != null)
            {
                _flight.Terrain = (latitude, longitude) => body.TerrainAltitude(latitude, longitude, !body.ocean);
            }
            PlaneCommand command = _flight.Step(plane, TimeWarp.fixedDeltaTime);
            LogTerrain();
            if (Routing && _flight.Passed != _passed)
            {
                _passed = _flight.Passed;
                Log("по точкам: пройдено " + _passed);
            }
            if (_flight.Stage == PlaneStage.Aborted)
            {
                state.mainThrottle = 0f;
                return;
            }
            if (!roll)
            {
                state.roll = (float)command.Roll;
            }
            if (!pitch)
            {
                state.pitch = (float)command.Pitch;
            }
            if (!yaw)
            {
                state.yaw = (float)command.Yaw;
            }
            _throttle = (float)command.Throttle;
            state.mainThrottle = _throttle;
            FlightInputHandler.state.mainThrottle = _throttle;
            bool onWheels = _flight.Stage == PlaneStage.Roll || _flight.Stage == PlaneStage.Land && _flight.Phase == LandPhase.Rollout;
            if (onWheels && !Manual(state.wheelSteer, state.wheelSteerTrim))
            {
                // У игры «+» - влево (RoverPilot).
                state.wheelSteer = (float)-command.Steer - state.wheelSteerTrim;
            }
            if (command.GearUp && !_gearUp)
            {
                _gearUp = true;
                _gearDown = false;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, false);
                Log("шасси убрано");
            }
            if (command.GearDown && !_gearDown)
            {
                _gearDown = true;
                _gearUp = false;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Gear, true);
                Log("шасси выпущено");
            }
            if (command.Brake != _brakes)
            {
                _brakes = command.Brake;
                _vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, _brakes);
                Log(_brakes ? "тормоза включены" : "тормоза отпущены");
            }
            Write(plane, command);
        }

        /// <summary>
        /// На разбеге раз в секунду включает выключившийся двигатель (2026-12-15: у самолёта автора из двух двигателей горел
        /// один, второй зажёгся только на скорости, и нос уходил с полосы).
        /// </summary>
        private void Relight()
        {
            double time = Planetarium.GetUniversalTime();
            if (time < _engineAt)
            {
                return;
            }
            _engineAt = time + 1.0;
            foreach (ModuleEngines engine in Jets(_vessel))
            {
                if (!engine.EngineIgnited)
                {
                    engine.Activate();
                    Log("двигатель включён снова:" + Describe(new List<ModuleEngines> { engine }));
                }
            }
        }

        private static bool Manual(float input, float trim)
        {
            return Mathf.Abs(input - trim) >= ManualInput;
        }

        /// <summary>
        /// Реактивные двигатели в нынешнем режиме. 2026-12-15: у `turboJet` (Whiplash) два модуля `ModuleEnginesFX`, «Dry» и
        /// «Wet», под `MultiModeEngine`; на самолёте автора с двумя такими считалось «двигателей 4», и включались оба режима
        /// каждого сразу. Берём только тот, что выбран (`runningPrimary`).
        /// </summary>
        private static List<ModuleEngines> Jets(Vessel vessel)
        {
            List<ModuleEngines> engines = vessel.FindPartModulesImplementing<ModuleEngines>();
            engines.RemoveAll(e =>
            {
                if (e.engineType != EngineType.Turbine)
                {
                    return true;
                }
                MultiModeEngine mode = e.part.FindModuleImplementing<MultiModeEngine>();
                return mode != null && e != (mode.runningPrimary ? mode.PrimaryEngine : mode.SecondaryEngine);
            });
            return engines;
        }

        /// <summary>Строка журнала о двигателях: у каждого часть, режим, включён ли, горит ли, тяга и срыв.</summary>
        private static string Describe(List<ModuleEngines> jets)
        {
            var text = new System.Text.StringBuilder();
            foreach (ModuleEngines engine in jets)
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, " [{0} {1}: {2}, тяга {3:0.0} из {4:0.0} кН{5}]",
                    engine.part.partInfo.name, engine.engineID, engine.EngineIgnited ? "включён" : "выключен",
                    engine.finalThrust, engine.maxThrust, engine.flameout ? ", срыв пламени" : string.Empty));
            }
            return text.ToString();
        }

        private PlaneState Read(Vessel vessel)
        {
            Transform reference = vessel.ReferenceTransform;
            Vector3 up = (vessel.CoMD - vessel.mainBody.position).normalized;
            Vector3 north = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up).normalized;
            Vector3 east = Vector3.Cross(up, north);
            Vector3 nose = reference.up, belly = reference.forward, right = reference.right;
            Vector3 velocity = vessel.srf_velocity;
            double speed = velocity.magnitude;
            Vec3 torque = _torque.Torque(vessel);
            Vector3 inertia = vessel.MOI;
            Vector3 rate = vessel.angularVelocity;
            var state = new PlaneState
            {
                Speed = speed,
                Altitude = vessel.altitude,
                Radar = vessel.radarAltitude,
                Heading = (Degrees(Math.Atan2(Vector3.Dot(nose, east), Vector3.Dot(nose, north))) + 360.0) % 360.0,
                Pitch = Degrees(Math.Asin(Mathf.Clamp(Vector3.Dot(nose, up), -1f, 1f))),
                Bank = Degrees(Math.Atan2(-Vector3.Dot(right, up), -Vector3.Dot(belly, up))),
                RollRate = -rate.y,
                PitchRate = -rate.x,
                YawRate = -rate.z,
                RollAccel = inertia.y > 0f ? torque.Y / inertia.y : 0.0,
                PitchAccel = inertia.x > 0f ? torque.X / inertia.x : 0.0,
                YawAccel = inertia.z > 0f ? torque.Z / inertia.z : 0.0,
                Landed = vessel.Landed,
                Gravity = vessel.graviticAcceleration.magnitude,
                Latitude = vessel.latitude,
                Longitude = vessel.longitude,
                BodyRadius = vessel.mainBody.Radius,
            };
            // Стоя на месте скорости нет, и углы от неё - шум.
            if (speed > 1.0)
            {
                state.Climb = Degrees(Math.Asin(Mathf.Clamp(Vector3.Dot(velocity, up) / (float)speed, -1f, 1f)));
                state.Attack = Degrees(Math.Atan2(Vector3.Dot(velocity, belly), Vector3.Dot(velocity, nose)));
                state.Slip = Degrees(Math.Atan2(Vector3.Dot(velocity, right), Vector3.Dot(velocity, nose)));
            }
            Altitude = state.Altitude;
            Heading = state.Heading;
            Speed = state.Speed;
            return state;
        }

        private static double Degrees(double radians)
        {
            return radians * 180.0 / Math.PI;
        }

        private void Write(PlaneState s, PlaneCommand c)
        {
            double time = Planetarium.GetUniversalTime();
            if (!DebugMode.On || time < _logAt)
            {
                return;
            }
            _logAt = time + 1.0;
            Log(string.Format(CultureInfo.InvariantCulture,
                "{0}: v {1:0.0} h {2:0} над землёй {3:0}, наклон {4:0.0} (нужен {5:0.0}), атака {6:0.0}, скольжение {7:0.0}, "
                + "тангаж {8:0.0}, крен {9:0.0} (нужен {10:0.0}), курс {11:0.0}; вращение {12:0.00} {13:0.00} {14:0.00}, "
                + "по силам {15:0.00} {16:0.00} {17:0.00}; рули {18:0.00} {19:0.00} {20:0.00}, газ {21:0.00}, колесо {22:0.00}; двигатели{23}",
                _flight.Stage, s.Speed, s.Altitude, s.Radar, s.Climb, _flight.WantClimb, s.Attack, s.Slip, s.Pitch, s.Bank,
                _flight.WantBank, s.Heading, s.RollRate, s.PitchRate, s.YawRate, s.RollAccel, s.PitchAccel, s.YawAccel,
                c.Roll, c.Pitch, c.Yaw, c.Throttle, c.Steer, Describe(Jets(_vessel)))
                + (_flight.Stage == PlaneStage.Land
                    ? string.Format(CultureInfo.InvariantCulture, "; посадка {0}: от порога {1:0} вбок {2:0} над порогом {3:0}, глиссада {4:0}, снижение {5:0.0} м/с",
                        _flight.Phase, s.RunwayAlong, s.RunwayAcross, s.RunwayHeight, _flight.GlideHeight, -_vessel.verticalSpeed)
                    : string.Empty));
        }

        private static void Log(string message)
        {
            Debug.Log(Tag + ": " + message);
        }
    }
}
