using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Spacecrafts;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Δv судна для подсказки: стоковая там, где игра её знает, наша оценка -
    /// везде остальном. Сама формула - в домене (<c>DeltaV.Vacuum</c>), здесь
    /// только сбор данных из игры.
    /// <para>
    /// Три источника, потому что у судна три состояния:
    /// активное - стоковый калькулятор, он учитывает ступени;
    /// загруженное рядом - живые детали, снимок в сохранении у него устарел;
    /// выгруженное - снимок деталей, ничего другого у него нет.
    /// </para>
    /// </summary>
    internal static class DeltaVBridge
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static DeltaVEstimate Estimate(Vessel v)
        {
            // Стоковый калькулятор считается только для активного судна. У
            // соседнего загруженного VesselDeltaV тоже есть, но им никто не
            // управляет и число в нём не обновляется.
            if (v.loaded && v == FlightGlobals.ActiveVessel
                && v.VesselDeltaV != null && v.VesselDeltaV.IsReady)
            {
                return new DeltaVEstimate
                {
                    Dv = Clean(v.VesselDeltaV.TotalDeltaVVac),
                    Source = DeltaVSource.Stock,
                };
            }

            double dry = 0.0;
            var onboard = new List<ResourceAmount>();
            var engines = new List<EngineSpec>();

            if (v.loaded)
            {
                FromParts(v, ref dry, onboard, engines);
            }
            else if (v.protoVessel != null)
            {
                FromSnapshot(v.protoVessel, ref dry, onboard, engines);
            }

            return DeltaV.Vacuum(dry, onboard, engines, PhysicsGlobals.GravitationalAcceleration);
        }

        /// <summary>Загруженное судно: живые детали. <c>Part.mass</c> - сухая масса.</summary>
        private static void FromParts(Vessel v, ref double dry, List<ResourceAmount> onboard,
            List<EngineSpec> engines)
        {
            if (v.parts == null)
            {
                return;
            }

            foreach (Part part in v.parts)
            {
                if (part == null)
                {
                    continue;
                }

                dry += part.mass;
                foreach (PartResource res in part.Resources)
                {
                    onboard.Add(new ResourceAmount
                    {
                        Name = res.resourceName,
                        Units = res.amount,
                        Density = res.info != null ? res.info.density : 0.0,
                    });
                }

                foreach (ModuleEngines engine in part.FindModulesImplementing<ModuleEngines>())
                {
                    engines.Add(Spec(engine, engine.thrustPercentage));
                }
            }
        }

        /// <summary>
        /// Выгруженное судно: снимок деталей из сохранения. Двигатель берётся из
        /// образца детали (<c>partInfo.partPrefab</c>) - там кривая импульса и
        /// топливо, - а ограничитель тяги из снимка модуля: его игрок мог
        /// выставить на этом экземпляре.
        /// </summary>
        private static void FromSnapshot(ProtoVessel proto, ref double dry,
            List<ResourceAmount> onboard, List<EngineSpec> engines)
        {
            if (proto.protoPartSnapshots == null)
            {
                return;
            }

            foreach (ProtoPartSnapshot pps in proto.protoPartSnapshots)
            {
                if (pps == null)
                {
                    continue;
                }

                dry += pps.mass;
                if (pps.resources != null)
                {
                    foreach (ProtoPartResourceSnapshot res in pps.resources)
                    {
                        onboard.Add(new ResourceAmount
                        {
                            Name = res.resourceName,
                            Units = res.amount,
                            Density = res.definition != null ? res.definition.density : 0.0,
                        });
                    }
                }

                Part prefab = pps.partInfo != null ? pps.partInfo.partPrefab : null;
                if (prefab == null)
                {
                    continue;
                }

                // У детали может быть несколько двигателей одного класса
                // (RAPIER - два режима). Снимок модуля сопоставляется с образцом
                // по имени модуля и порядковому номеру среди одноимённых.
                var seen = new Dictionary<string, int>();
                foreach (ModuleEngines engine in prefab.FindModulesImplementing<ModuleEngines>())
                {
                    int nth;
                    seen.TryGetValue(engine.moduleName, out nth);
                    seen[engine.moduleName] = nth + 1;
                    engines.Add(Spec(engine, Limiter(pps, engine.moduleName, nth)));
                }
            }
        }

        /// <summary>Ограничитель тяги из снимка модуля, в процентах. Нет - 100.</summary>
        private static float Limiter(ProtoPartSnapshot pps, string moduleName, int nth)
        {
            if (pps.modules == null)
            {
                return 100f;
            }

            int index = 0;
            foreach (ProtoPartModuleSnapshot module in pps.modules)
            {
                if (module == null || module.moduleName != moduleName)
                {
                    continue;
                }
                if (index++ != nth)
                {
                    continue;
                }

                float value;
                string raw = module.moduleValues != null
                    ? module.moduleValues.GetValue("thrustPercentage")
                    : null;
                // Инвариантная культура: сохранение пишется с точкой, а на
                // русской локали разбор по умолчанию ждёт запятую.
                return float.TryParse(raw, NumberStyles.Float, Inv, out value) ? value : 100f;
            }
            return 100f;
        }

        private static EngineSpec Spec(ModuleEngines engine, float limiterPercent)
        {
            var spec = new EngineSpec
            {
                ThrustVac = engine.maxThrust * limiterPercent / 100.0,
                // Вакуумный импульс - значение кривой при нулевом давлении.
                IspVac = engine.atmosphereCurve != null ? engine.atmosphereCurve.Evaluate(0f) : 0.0,
                Propellants = new List<PropellantSpec>(),
            };

            if (engine.propellants != null)
            {
                foreach (Propellant p in engine.propellants)
                {
                    spec.Propellants.Add(new PropellantSpec
                    {
                        Name = p.name,
                        Ratio = p.ratio,
                        IgnoreForIsp = p.ignoreForIsp,
                        Density = Density(p),
                    });
                }
            }
            return spec;
        }

        /// <summary>
        /// Плотность компонента - от двигателя, а не из бортовых запасов: если
        /// окислителя на борту нет вовсе, домен должен знать, что он весит, а
        /// не принять его за безмассовое электричество.
        /// </summary>
        private static double Density(Propellant p)
        {
            if (p.resourceDef != null)
            {
                return p.resourceDef.density;
            }

            PartResourceDefinition def = PartResourceLibrary.Instance != null
                ? PartResourceLibrary.Instance.GetDefinition(p.name)
                : null;
            return def != null ? def.density : 0.0;
        }

        private static double Clean(double value)
        {
            return double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : value;
        }
    }
}
