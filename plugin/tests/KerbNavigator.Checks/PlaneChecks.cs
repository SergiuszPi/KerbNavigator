using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Самолёт (2026-12-11): взлёт, высота, курс и скорость на модели. Числа самолётов - не замеры, а разброс: вертлявый
    /// лёгкий, тяжёлый вялый и слабый по тяге. Автопилот их не знает и должен справиться со всеми.
    /// </summary>
    internal static class PlaneChecks
    {
        private const double Deg = Math.PI / 180.0;
        private const double Step = 0.02;
        private const double G = 9.81;

        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            _passed = 0;
            _failed = 0;
            Console.WriteLine("Самолёт:");
            CheckFlight("лёгкий", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 });
            CheckFlight("тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 });
            CheckFlight("вертлявый", new Plane { Control = 8.0, Stiff = 10.0, Damp = 4.0, Thrust = 12.0, Top = 400.0 });
            CheckFlight("слабая тяга", new Plane { Control = 2.0, Stiff = 3.0, Damp = 2.0, Thrust = 3.0, Top = 200.0 });
            CheckPull("тянет влево", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0, Pull = -0.035 });
            CheckPull("тянет вправо, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0, Pull = 0.03 });
            CheckLanding("посадка прямо, лёгкий", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 }, -14000.0, 0.0, 800.0, 90.0);
            CheckLanding("посадка сбоку, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 }, -12000.0, 1500.0, 600.0, 90.0);
            CheckLanding("посадка под углом, вертлявый", new Plane { Control = 8.0, Stiff = 10.0, Damp = 4.0, Thrust = 12.0, Top = 400.0 }, -10000.0, -800.0, 500.0, 60.0);
            CheckLanding("посадка с пролётом полосы, слабая тяга", new Plane { Control = 2.0, Stiff = 3.0, Damp = 2.0, Thrust = 3.0, Top = 200.0 }, 3000.0, 400.0, 500.0, 90.0);
            CheckLanding("посадка сверху, лёгкий", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 }, -9000.0, 300.0, 1500.0, 90.0);
            CheckLanding("уход со второго круга, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 }, -3200.0, 1500.0, 250.0, 90.0, true);
            // 2026-12-16, журнал автора: заход с 4 км сбоку, самолёт проскочил ось, коснулся в 28 м правее и остановился в
            // 19 м (полоса у края). Курс на ось не учитывал, что самолёт доворачивает с запаздыванием.
            var wide = new Plane { Control = 0.6, Stiff = 1.2, Damp = 0.8, Thrust = 5.0, Top = 280.0 };
            CheckLanding("посадка с заходом сбоку, ось без проскока", wide, -11100.0, -4073.0, 930.0, 60.0);
            True("посадка с заходом сбоку: касание не дальше 5 м от оси (было " + wide.TouchAcross.ToString("0.0") + ")",
                Math.Abs(wide.TouchAcross) < 5.0);
            True("посадка с заходом сбоку: остановка не дальше 3 м от оси (было " + wide.Across.ToString("0.0") + ")",
                Math.Abs(wide.Across) < 3.0);
            CheckAxis("стоянка под углом 3,5°, ось известна", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 }, 93.5, 0.0, true);
            CheckAxis("стоянка под углом -4° и снос на 10 м, ось известна", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 }, 86.0, 10.0, true);
            CheckKscRunway();
            CheckRoute("по точкам, лёгкий", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 });
            CheckRoute("по точкам, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 });
            CheckGround();
            CheckHill("гора впереди, лёгкий", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 });
            CheckHill("гора впереди, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 });
            CheckHill("гора впереди, слабая тяга", new Plane { Control = 2.0, Stiff = 3.0, Damp = 2.0, Thrust = 3.0, Top = 200.0 });
            CheckWall();
            CheckFarLanding(new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 });
            CheckNearThreshold("насыпь в 700 м до торца", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 }, -800.0, -600.0, 60.0, false);
            CheckNearThreshold("насыпь в 700 м, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 }, -800.0, -600.0, 60.0, false);
            CheckNearThreshold("стена 80 м у самого торца", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 }, -300.0, -150.0, 80.0, true);
            CheckHillOnFinal("холм под глиссадой, лёгкий", new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 });
            CheckHillOnFinal("холм под глиссадой, тяжёлый", new Plane { Control = 0.8, Stiff = 1.5, Damp = 1.0, Thrust = 5.0, Top = 250.0 });
            CheckAbort();
            CheckTurn();
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed;
        }

        /// <summary>
        /// Модель: подъёмная сила по углу атаки и квадрату скорости, рули - по напору, воздух возвращает нос к скорости,
        /// тяга с задержкой. Балансировка по тангажу не нулевая: воздух держит нос при <see cref="Trim"/>°.
        /// </summary>
        private sealed class Plane
        {
            public double Control, Stiff, Damp, Thrust, Top;
            public double Trim = 1.0;

            /// <summary>Рыскание на земле от неравной тяги при полном газе, рад/с: «+» - вправо.</summary>
            public double Pull;

            public double Speed, Altitude, Heading = 90.0, Bank, Climb, Attack, Slip;
            public double P, Q, R, Spool, Ground = 70.0;
            public bool Landed = true;

            /// <summary>
            /// Положение на местности от порога полосы, м (восток, север), и курс полосы: посадка. Касание земли - когда центр масс
            /// ниже 2 м над ней, а скорость вниз; <see cref="Sink"/> - с какой вертикальной скоростью коснулись, м/с.
            /// </summary>
            public double East, North, Runway = 90.0, Sink, TouchAlong, TouchAcross;
            public bool Touched, Crashed;
            private double _roll, _pitch, _yaw;

            public double Along
            {
                get { return East * Math.Sin(Runway * Deg) + North * Math.Cos(Runway * Deg); }
            }

            public double Across
            {
                get { return East * Math.Cos(Runway * Deg) - North * Math.Sin(Runway * Deg); }
            }

            private double Pressure
            {
                get { return Speed * Speed / (100.0 * 100.0); }
            }

            public PlaneState State()
            {
                double authority = Control * Math.Max(Pressure, 0.02);
                return new PlaneState
                {
                    Speed = Speed,
                    Altitude = Altitude,
                    Radar = Altitude - Ground,
                    Heading = Heading,
                    Pitch = Climb + Attack * Math.Cos(Bank * Deg),
                    Bank = Bank,
                    Climb = Climb,
                    Attack = Attack,
                    Slip = Slip,
                    RollRate = P,
                    PitchRate = Q,
                    YawRate = R,
                    RollAccel = authority * 2.0,
                    PitchAccel = authority,
                    YawAccel = authority * 0.5,
                    Landed = Landed,
                    Gravity = G,
                    RunwayAlong = Along,
                    RunwayAcross = Across,
                    RunwayHeight = Altitude - Ground,
                };
            }

            public void Move(PlaneCommand command, double dt)
            {
                // Приводы рулей и разгон турбины не мгновенные.
                _roll += (command.Roll - _roll) * dt / 0.15;
                _pitch += (command.Pitch - _pitch) * dt / 0.15;
                _yaw += (command.Yaw - _yaw) * dt / 0.15;
                Spool += (command.Throttle - Spool) * dt / 2.0;

                double authority = Control * Pressure;
                // 4° угла атаки несут самолёт на 100 м/с.
                double load = Pressure * Attack / 4.0;
                double drag = Thrust * Speed * Speed / (Top * Top) * (1.0 + 0.01 * Attack * Attack);
                double speed = Math.Max(Speed, 20.0);

                P += (authority * 2.0 * _roll - Damp * 2.0 * Math.Sqrt(Pressure) * P) * dt;
                Q += (authority * _pitch - Stiff * Pressure * (Attack - Trim) * Deg - Damp * Math.Sqrt(Pressure) * Q) * dt;
                R += (authority * 0.5 * _yaw + Stiff * Pressure * Slip * Deg - Damp * Math.Sqrt(Pressure) * R) * dt;

                if (Landed)
                {
                    // На колёсах: крена нет, нос не ниже стоянки (она 0°), курс ведёт носовое колесо.
                    Bank = 0.0;
                    P = 0.0;
                    // Колесо слабеет со скоростью, руль растёт с напором, а недостающий двигатель тянет нос в сторону Pull.
                    R = command.Steer * 0.2 * Math.Min(Speed, 25.0) / 25.0 / (1.0 + Speed / 60.0) + command.Yaw * 0.08 * Pressure
                        + Pull * Spool;
                    Slip = 0.0;
                    Attack += Q / Deg * dt;
                    if (Attack < 0.0)
                    {
                        Attack = 0.0;
                        Q = Math.Max(Q, 0.0);
                    }
                    Climb = 0.0;
                    Speed = Math.Max(0.0, Speed + (Thrust * Spool - drag - (command.Brake ? 5.0 : command.Throttle > 0.0 ? 0.2 : 1.0)) * dt);
                    Heading = (Heading + R / Deg * dt + 360.0) % 360.0;
                    East += Speed * Math.Sin(Heading * Deg) * dt;
                    North += Speed * Math.Cos(Heading * Deg) * dt;
                    Landed = !(load > 1.02);
                    return;
                }

                double bank = Bank * Deg, climb = Climb * Deg;
                double pathRate = G / speed * (load * Math.Cos(bank) - Math.Cos(climb));
                double turnRate = G / speed * load * Math.Sin(bank) / Math.Max(Math.Cos(climb), 0.5);
                Attack += (Q - G / speed * (load - Math.Cos(bank) * Math.Cos(climb))) / Deg * dt;
                Slip += (G / speed * Math.Sin(bank) * Math.Cos(climb) - R) / Deg * dt;
                Bank += P / Deg * dt;
                Climb += pathRate / Deg * dt;
                Heading = (Heading + turnRate / Deg * dt + 360.0) % 360.0;
                Speed += (Thrust * Spool - drag - G * Math.Sin(climb)) * dt;
                Altitude += Speed * Math.Sin(climb) * dt;
                East += Speed * Math.Cos(climb) * Math.Sin(Heading * Deg) * dt;
                North += Speed * Math.Cos(climb) * Math.Cos(Heading * Deg) * dt;
                if (Altitude - Ground <= 2.0 && Climb < 0.0)
                {
                    // Касание: колёса на земле, вертикальная скорость гасится.
                    if (!Touched)
                    {
                        Touched = true;
                        Sink = -Speed * Math.Sin(climb);
                        TouchAlong = Along;
                        TouchAcross = Across;
                    }
                    Altitude = Ground + 2.0;
                    Climb = 0.0;
                    Landed = true;
                    Bank = 0.0;
                    P = 0.0;
                }
            }
        }

        private sealed class Outcome
        {
            public double Attack, Bank, Lowest = double.MaxValue, Off, Path, Dip, OffAxis;
        }

        private static Outcome Fly(Plane plane, PlaneFlight flight, double seconds)
        {
            var seen = new Outcome();
            double topSpeed = 0.0;
            for (double t = 0.0; t < seconds; t += Step)
            {
                PlaneState state = plane.State();
                plane.Move(flight.Step(state, Step), Step);
                seen.Attack = Math.Max(seen.Attack, Math.Abs(plane.Attack));
                seen.Bank = Math.Max(seen.Bank, Math.Abs(plane.Bank));
                if (flight.Stage == PlaneStage.Fly && t < 40.0)
                {
                    seen.Path = Math.Max(seen.Path, plane.Climb);
                    seen.Dip = Math.Max(seen.Dip, Math.Max(0.0, topSpeed - plane.Speed));
                    topSpeed = Math.Max(topSpeed, plane.Speed);
                }
                if (flight.Stage == PlaneStage.Roll)
                {
                    seen.Off = Math.Max(seen.Off, Math.Abs(PlaneFlight.Turn(90.0, plane.Heading)));
                    seen.OffAxis = Math.Max(seen.OffAxis, Math.Abs(plane.Across));
                }
                if (flight.Stage == PlaneStage.Fly && t > 20.0)
                {
                    seen.Lowest = Math.Min(seen.Lowest, plane.Altitude - plane.Ground);
                }
            }
            return seen;
        }

        private static void CheckFlight(string name, Plane plane)
        {
            plane.Altitude = plane.Ground + 2.0;
            PlaneFlight flight = PlaneFlight.TakeOff(1000.0, 90.0, 150.0);
            Outcome seen = Fly(plane, flight, 180.0);
            True(name + ": взлетел", flight.Stage == PlaneStage.Fly && !plane.Landed);
            Near(name + ": высота после взлёта", plane.Altitude, 1000.0, 20.0);
            Near(name + ": скорость", plane.Speed, 150.0, 5.0);
            Near(name + ": курс полосы", PlaneFlight.Turn(90.0, plane.Heading), 0.0, 2.0);
            True(name + ": угол атаки при взлёте до 20° (был " + seen.Attack.ToString("0") + ")", seen.Attack < 20.0);
            // 2026-12-15: наклон траектории после отрыва не выше заданного потолка и скорость не проседает при наборе.
            True(name + ": наклон траектории после отрыва до 21° (был " + seen.Path.ToString("0.0") + ")", seen.Path < 21.0);
            True(name + ": скорость при наборе не проседает больше чем на 12 м/с (было " + seen.Dip.ToString("0.0") + ")", seen.Dip < 12.0);

            flight.Set(2500.0, 250.0, 180.0);
            seen = Fly(plane, flight, 240.0);
            Near(name + ": набор до 2500", plane.Altitude, 2500.0, 25.0);
            Near(name + ": разворот на 160°", PlaneFlight.Turn(250.0, plane.Heading), 0.0, 2.0);
            Near(name + ": скорость 180", plane.Speed, 180.0, 6.0);
            True(name + ": крен не больше 35° (был " + seen.Bank.ToString("0") + ")", seen.Bank < 35.0);
            True(name + ": угол атаки до 20°", seen.Attack < 20.0);

            flight.Set(800.0, 250.0, 120.0);
            seen = Fly(plane, flight, 240.0);
            Near(name + ": снижение до 800", plane.Altitude, 800.0, 25.0);
            Near(name + ": скорость 120", plane.Speed, 120.0, 6.0);
            True(name + ": не провалился ниже цели на 100 м", seen.Lowest > 800.0 - plane.Ground - 100.0);

            // Раскачки в конце нет: за 20 с высота и крен почти не меняются.
            double low = double.MaxValue, high = double.MinValue, wobble = 0.0;
            for (int i = 0; i < 20; i++)
            {
                Fly(plane, flight, 1.0);
                low = Math.Min(low, plane.Altitude);
                high = Math.Max(high, plane.Altitude);
                wobble = Math.Max(wobble, Math.Abs(plane.Q));
            }
            True(name + ": без раскачки по высоте (" + (high - low).ToString("0.0") + " м)", high - low < 5.0);
            True(name + ": без раскачки по тангажу", wobble < 0.02);
        }

        /// <summary>
        /// 2026-12-15: у самолёта автора из двух двигателей тянул один, нос уходил с полосы на градус в секунду и самолёт
        /// съехал на траву. Разбег с постоянным уводом: курс не дальше 8° от полосы и взлёт без отказа.
        /// </summary>
        private static void CheckPull(string name, Plane plane)
        {
            plane.Altitude = plane.Ground + 2.0;
            PlaneFlight flight = PlaneFlight.TakeOff(1000.0, 90.0, 150.0);
            Outcome seen = Fly(plane, flight, 120.0);
            True(name + ": взлетел, а не прекращён", flight.Stage == PlaneStage.Fly && !plane.Landed);
            True(name + ": на разбеге не дальше 8° от курса полосы (был " + seen.Off.ToString("0.0") + "°)", seen.Off < 8.0);
        }

        /// <summary>Нос увело с полосы - разбег прекращён, а не продолжен по траве.</summary>
        /// <summary>
        /// Посадка (2026-12-15): откуда ни начать в воздухе, самолёт выходит на ось полосы, идёт по глиссаде, выравнивается и
        /// останавливается на полосе. Полоса - на восток от порога, земля на 70 м.
        /// </summary>
        private static void CheckLanding(string name, Plane plane, double along, double across, double height, double heading,
            bool wantGoAround = false)
        {
            plane.Landed = false;
            plane.Runway = 90.0;
            plane.East = along;
            plane.North = -across;
            plane.Altitude = plane.Ground + height;
            plane.Speed = 150.0;
            plane.Heading = heading;
            plane.Attack = 1.8;
            plane.Spool = 0.5;
            PlaneFlight flight = PlaneFlight.Land(90.0, 90.0, 0.5);
            double maxAttack = 0.0, offAxis = 0.0, lowest = double.MaxValue, gearAt = double.NaN;
            bool goAround = false;
            double touchedAt = double.NaN, brakeAt = double.NaN;
            double t = 0.0;
            for (; t < 900.0 && flight.Stage == PlaneStage.Land; t += Step)
            {
                PlaneState state = plane.State();
                PlaneCommand command = flight.Step(state, Step);
                plane.Move(command, Step);
                maxAttack = Math.Max(maxAttack, plane.Attack);
                goAround = goAround || flight.Phase == LandPhase.GoAround;
                if (command.GearDown && double.IsNaN(gearAt))
                {
                    gearAt = plane.Along;
                }
                if (plane.Touched && double.IsNaN(touchedAt))
                {
                    touchedAt = t;
                }
                if (command.Brake && double.IsNaN(brakeAt))
                {
                    brakeAt = t;
                }
                if (plane.Touched)
                {
                    offAxis = Math.Max(offAxis, Math.Abs(plane.Across));
                }
                else
                {
                    lowest = Math.Min(lowest, plane.Altitude - plane.Ground);
                }
            }
            True(name + ": сел и остановился за " + t.ToString("0") + " с", flight.Stage == PlaneStage.Landed && plane.Landed);
            True(name + ": касание не жёстче 3 м/с (было " + plane.Sink.ToString("0.0") + ")", plane.Touched && plane.Sink < 3.0);
            True(name + ": коснулся в " + plane.TouchAlong.ToString("0") + " м за порогом, а надо 0-1500",
                plane.TouchAlong > 0.0 && plane.TouchAlong < 1500.0);
            True(name + ": на касании не дальше 15 м от оси (было " + plane.TouchAcross.ToString("0.0") + ")",
                Math.Abs(plane.TouchAcross) < 15.0);
            True(name + ": на пробеге не дальше 20 м от оси (было " + offAxis.ToString("0.0") + ")", offAxis < 20.0);
            True(name + ": остановился в " + plane.Along.ToString("0") + " м за порогом, до 2500", plane.Along < 2500.0);
            True(name + ": угол атаки до 16° (был " + maxAttack.ToString("0.0") + ")", maxAttack < 16.0);
            True(name + ": шасси выпущены до порога за " + (-gearAt).ToString("0") + " м", gearAt < -1000.0);
            // 2026-12-16: тормоза ждали 75 м/с, самолёт катился без них 9 с и 650 м.
            True(name + ": тормоза не позже 4 с после касания (через " + (brakeAt - touchedAt).ToString("0.0") + " с)",
                brakeAt - touchedAt < 4.0);
            True(name + (wantGoAround ? ": ушёл на второй круг" : ": обошёлся без второго круга"), goAround == wantGoAround);
        }

        /// <summary>
        /// 2026-12-15, журнал автора: самолёт стоял носом на 93,5° при оси полосы 90°, автопилот держал курс стоянки, ушёл
        /// вправо на траву и ударился о насыпь. Если ось известна (мост берёт её у космодрома), разбег идёт по ней и тянется
        /// к её середине: стоянка под углом 3,5° и снос на 10 м вбок не выводят за 12 м от оси (без оси на той же стоянке модель уходила на 38,6 м).
        /// </summary>
        private static void CheckAxis(string name, Plane plane, double heading, double across, bool knownAxis)
        {
            plane.Altitude = plane.Ground + 2.0;
            plane.Heading = heading;
            plane.Runway = 90.0;
            plane.North = -across;
            PlaneFlight flight = PlaneFlight.TakeOff(1000.0, 90.0, 150.0, knownAxis ? 90.0 : (double?)null);
            Outcome seen = Fly(plane, flight, 100.0);
            True(name + ": взлетел", flight.Stage == PlaneStage.Fly && !plane.Landed);
            True(name + ": на разбеге не дальше 12 м от оси (было " + seen.OffAxis.ToString("0.0") + ")", seen.OffAxis < 12.0);
        }

        /// <summary>
        /// Числа из журнала 2026-12-15: порог -0.0486° -74.7241°, нос 91,5°. Посадка держала 91,5° и к 1723 м от порога
        /// ушла на 33 м вбок - там в журнале начался крен: колесо сошло с полосы.
        /// </summary>
        private static void CheckKscRunway()
        {
            double? axis = KscRunway.Heading(600000.0, -0.0486, -74.7241, 91.5);
            True("полоса KSC: ось найдена", axis != null);
            if (axis == null)
            {
                return;
            }
            Near("полоса KSC: курс на восток", axis.Value, 90.4, 0.1);
            double drift = 1723.0 * Math.Tan((91.5 - axis.Value) * Math.PI / 180.0);
            Near("полоса KSC: увод по курсу носа к 1723 м", drift, 33.0, 2.0);
            Near("полоса KSC: с западного конца на запад не выходит, с восточного - 270",
                KscRunway.Heading(600000.0, -0.0502, -74.4909, 268.0) ?? 0.0, 270.4, 0.1);
            True("полоса KSC: поперёк оси - не берём", KscRunway.Heading(600000.0, -0.0486, -74.7241, 180.0) == null);
            True("полоса KSC: другое место - не она", KscRunway.Heading(600000.0, -0.0486, -74.6, 90.0) == null);
            True("полоса KSC: растянутый Кербин - не она", KscRunway.Heading(1600000.0, -0.0486, -74.7241, 90.0) == null);
        }

        /// <summary>
        /// Полёт по точкам (2026-12-16): поворот на 90° с опережением, точка позади и совсем близко (внутри круга
        /// разворота), круг над последней.
        /// </summary>
        private static void CheckRoute(string name, Plane plane)
        {
            const double radius = 600000.0;
            double metre = 180.0 / (Math.PI * radius);
            plane.Landed = false;
            plane.Altitude = 1000.0;
            plane.Speed = 150.0;
            plane.Heading = 90.0;
            plane.Attack = 1.8;
            plane.Spool = 0.5;
            // Точки в метрах (восток, север): прямо, налево на север, назад под боком и далеко на запад.
            double[,] at = { { 15000, 0 }, { 15000, 15000 }, { 14000, 13000 }, { -5000, 13000 } };
            var route = new List<RoverPoint>();
            for (int i = 0; i < at.GetLength(0); i++)
            {
                route.Add(new RoverPoint(at[i, 1] * metre, at[i, 0] * metre));
            }
            PlaneFlight flight = PlaneFlight.Hold(1000.0, 90.0, 150.0, 0.5);
            flight.Fly(route);
            var closest = new double[route.Count];
            for (int i = 0; i < closest.Length; i++)
            {
                closest[i] = double.MaxValue;
            }
            double circled = 0.0, near = double.MaxValue, far = 0.0;
            for (double t = 0.0; t < 900.0; t += Step)
            {
                PlaneState state = plane.State();
                state.Latitude = plane.North * metre;
                state.Longitude = plane.East * metre;
                state.BodyRadius = radius;
                plane.Move(flight.Step(state, Step), Step);
                for (int i = 0; i < closest.Length; i++)
                {
                    double east = plane.East - at[i, 0], north = plane.North - at[i, 1];
                    closest[i] = Math.Min(closest[i], Math.Sqrt(east * east + north * north));
                }
                if (flight.Circling)
                {
                    circled += Step;
                    if (circled > 100.0)
                    {
                        double east = plane.East - at[3, 0], north = plane.North - at[3, 1];
                        double away = Math.Sqrt(east * east + north * north);
                        near = Math.Min(near, away);
                        far = Math.Max(far, away);
                    }
                }
            }
            double turnRadius = PlaneFlight.TurnRadius(150.0, G);
            True(name + ": прошли три точки (было " + flight.Passed + ")", flight.Passed == 3);
            for (int i = 0; i < closest.Length; i++)
            {
                True(name + ": мимо точки " + (i + 1) + " не дальше радиуса разворота (было " + closest[i].ToString("0") + ")",
                    closest[i] < turnRadius * (i == 3 ? 1.6 : 1.0));
            }
            True(name + ": кружит над последней " + circled.ToString("0") + " с", circled > 200.0);
            True(name + ": круг от " + near.ToString("0") + " до " + far.ToString("0") + " м при радиусе "
                + turnRadius.ToString("0"), near > 0.7 * turnRadius && far < 2.2 * turnRadius);
            Near(name + ": высота на маршруте", plane.Altitude, 1000.0, 30.0);
            flight.Set(1000.0, 90.0, 150.0);
            True(name + ": «Удерживать» отменяет маршрут", !flight.Routing);
        }

        /// <summary>Рельеф под маршрутом: гора на втором отрезке должна найтись.</summary>
        private static void CheckGround()
        {
            const double radius = 600000.0;
            double metre = 180.0 / (Math.PI * radius);
            var route = new List<RoverPoint> { new RoverPoint(0.0, 10000 * metre), new RoverPoint(10000 * metre, 10000 * metre) };
            double highest = PlaneRoute.Highest(0.0, 0.0, route, radius,
                (latitude, longitude) => latitude > 4000 * metre && latitude < 6000 * metre ? 1800.0 : 70.0);
            Near("гора под маршрутом найдена", highest, 1800.0, 1.0);
        }

        /// <summary>
        /// 2026-12-16: гор впереди автопилот не видел, только высоту под собой (не круче 8°). Впереди на высоте 800 м гора
        /// 1500 м со склоном 10°: над ней надо пройти, а за ней вернуться на 800.
        /// </summary>
        private static void CheckHill(string name, Plane plane)
        {
            const double radius = 600000.0;
            double metre = 180.0 / (Math.PI * radius);
            double slope = Math.Tan(10.0 * Deg);
            Func<double, double> hill = east => Math.Max(70.0,
                Math.Min(1500.0, Math.Min(70.0 + (east - 15000.0) * slope, 70.0 + (38000.0 - east) * slope)));
            plane.Landed = false;
            plane.Altitude = 800.0;
            plane.Speed = 150.0;
            plane.Attack = 1.8;
            plane.Spool = 0.5;
            PlaneFlight flight = PlaneFlight.Hold(800.0, 90.0, 150.0, 0.5);
            flight.Terrain = (latitude, longitude) => hill(longitude / metre);
            double clearance = double.MaxValue, floor = 0.0;
            for (double t = 0.0; t < 420.0; t += Step)
            {
                PlaneState state = plane.State();
                state.Latitude = plane.North * metre;
                state.Longitude = plane.East * metre;
                state.BodyRadius = radius;
                state.Radar = plane.Altitude - hill(plane.East);
                plane.Move(flight.Step(state, Step), Step);
                clearance = Math.Min(clearance, plane.Altitude - hill(plane.East));
                floor = Math.Max(floor, flight.TerrainFloor);
            }
            True(name + ": прошли над горой не ниже 120 м (было " + clearance.ToString("0") + ")", clearance > 120.0);
            Near(name + ": сообщает высоту над горой", floor, 1700.0, 1.0);
            Near(name + ": за горой снова 800", plane.Altitude, 800.0, 30.0);
            True(name + ": за горой просмотр высоту не держит", flight.TerrainFloor == 0.0);
        }

        /// <summary>Стена 3000 м в 3 км: набрать нечем, автопилот должен об этом сказать.</summary>
        private static void CheckWall()
        {
            var plane = new Plane { Control = 3.0, Stiff = 6.0, Damp = 3.0, Thrust = 8.0, Top = 280.0 };
            plane.Landed = false;
            plane.Altitude = 800.0;
            plane.Speed = 150.0;
            plane.Attack = 1.8;
            PlaneFlight flight = PlaneFlight.Hold(800.0, 90.0, 150.0, 0.5);
            double metre = 180.0 / (Math.PI * 600000.0);
            flight.Terrain = (latitude, longitude) => longitude > 3000.0 * metre ? 3000.0 : 70.0;
            PlaneState state = plane.State();
            state.BodyRadius = 600000.0;
            flight.Step(state, Step);
            True("стена впереди: сказано, что набрать нечем", flight.TerrainSteep);
        }

        /// <summary>
        /// 2026-12-16, журнал автора: «Сесть» в 82 км от порога и 16 км сбоку, через 2 с уже «глиссада», ниже неё самолёт
        /// летел ровно на 1773 м без всякой проверки рельефа и врезался в холм в 70 км от порога.
        /// </summary>
        private static void CheckFarLanding(Plane plane)
        {
            Func<double, double> hill = along => along > -66000.0 && along < -60000.0 ? 1800.0 : 70.0;
            double clearance, finalAt;
            PlaneFlight flight = LandOver(plane, hill, -82000.0, -16000.0, 1500.0, 20.0, 1500.0, out clearance, out finalAt);
            True("дальняя посадка: глиссада не дальше 15 км от порога (с " + (-finalAt).ToString("0") + " м)", finalAt > -15100.0);
            True("дальняя посадка: над горой не ниже 100 м (было " + clearance.ToString("0") + ")", clearance > 100.0);
            True("дальняя посадка: сел", flight.Stage == PlaneStage.Landed && !plane.Crashed);
        }

        /// <summary>Холм 400 м над полосой в 6 км до порога: глиссада идёт в 40 м над ним.</summary>
        private static void CheckHillOnFinal(string name, Plane plane)
        {
            Func<double, double> hill = along => along > -6500.0 && along < -5500.0 ? 470.0 : 70.0;
            double clearance, finalAt;
            PlaneFlight flight = LandOver(plane, hill, -14000.0, 0.0, 800.0, 90.0, 900.0, out clearance, out finalAt);
            True(name + ": над холмом не ниже 60 м (было " + clearance.ToString("0") + ")", clearance > 60.0);
            True(name + ": сел", flight.Stage == PlaneStage.Landed && !plane.Crashed);
        }

        /// <summary>
        /// Препятствие ближе 1,5 км к торцу (2026-12-16): низкое самолёт перелетает и садится; такое, за которым не снизиться, -
        /// уходит на второй круг и говорит, что заход закрыт.
        /// </summary>
        private static void CheckNearThreshold(string name, Plane plane, double from, double to, double height, bool closed)
        {
            Func<double, double> hill = along => along > from && along < to ? 70.0 + height : 70.0;
            double clearance, finalAt;
            PlaneFlight flight = LandOver(plane, hill, -14000.0, 0.0, 800.0, 90.0, 600.0, out clearance, out finalAt);
            True(name + ": над ним не ниже 10 м (было " + clearance.ToString("0") + ")", clearance > 10.0 && !plane.Crashed);
            True(name + ": заход закрыт - " + closed, flight.ApproachBlocked == closed);
            True(name + (closed ? ": не садится" : ": сел"), (flight.Stage == PlaneStage.Landed) != closed);
        }

        /// <summary>Посадка над рельефом по расстоянию от порога; <paramref name="clearance"/> - наименьший запас над холмом.</summary>
        private static PlaneFlight LandOver(Plane plane, Func<double, double> hill, double along, double across, double height,
            double heading, double seconds, out double clearance, out double finalAt)
        {
            const double radius = 600000.0;
            double metre = 180.0 / (Math.PI * radius);
            plane.Landed = false;
            plane.East = along;
            plane.North = -across;
            plane.Altitude = plane.Ground + height;
            plane.Speed = 150.0;
            plane.Heading = heading;
            plane.Attack = 1.8;
            plane.Spool = 0.5;
            PlaneFlight flight = PlaneFlight.Land(90.0, 90.0, 0.5);
            flight.Terrain = (latitude, longitude) => hill(longitude / metre);
            clearance = double.MaxValue;
            finalAt = double.NaN;
            for (double t = 0.0; t < seconds && flight.Stage == PlaneStage.Land; t += Step)
            {
                PlaneState state = plane.State();
                state.Latitude = plane.North * metre;
                state.Longitude = plane.East * metre;
                state.BodyRadius = radius;
                state.Radar = plane.Altitude - hill(plane.East);
                plane.Move(flight.Step(state, Step), Step);
                if (flight.Phase == LandPhase.Final && double.IsNaN(finalAt))
                {
                    finalAt = plane.Along;
                }
                if (hill(plane.East) > plane.Ground)
                {
                    clearance = Math.Min(clearance, plane.Altitude - hill(plane.East));
                    plane.Crashed = plane.Crashed || plane.Altitude <= hill(plane.East);
                }
            }
            return flight;
        }

        private static void CheckAbort()
        {
            PlaneFlight flight = PlaneFlight.TakeOff(1000.0, 90.0, 150.0);
            var state = new PlaneState { Heading = 90.0, Landed = true, Speed = 20.0, Radar = 2.0, Gravity = G };
            flight.Step(state, Step);
            state.Heading = 120.0;
            PlaneCommand command = flight.Step(state, Step);
            True("увело с полосы - отказ и без газа", flight.Stage == PlaneStage.Aborted && command.Throttle == 0.0);
        }

        private static void CheckTurn()
        {
            Near("поворот через север вправо", PlaneFlight.Turn(350.0, 10.0), 20.0, 1e-9);
            Near("поворот через север влево", PlaneFlight.Turn(10.0, 350.0), -20.0, 1e-9);
        }

        private static void Near(string name, double got, double want, double within)
        {
            True(name + ": " + got.ToString("0.0") + " при " + want.ToString("0"), Math.Abs(got - want) <= within);
        }

        private static void True(string name, bool ok)
        {
            if (ok)
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + name);
            }
        }
    }
}
