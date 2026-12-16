using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Domain.PathFinder;
using Newtonsoft.Json.Linq;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Сверка реализации на C# с эталонными векторами из shared/vectors.json -
    /// тем же файлом, который читают проверки сайта.
    /// <para>
    /// Векторы закрепляют СТРУКТУРУ: имена узлов, состав рёбер,
    /// последовательность шагов. Значения Δv не закрепляются - плагин считает
    /// их через <c>Orbit</c> самой игры, и поля *Reference в файле приведены
    /// справочно.
    /// </para>
    /// <para>
    /// Формат вывода намеренно совпадает с проверками сайта.
    /// </para>
    /// </summary>
    internal static partial class PathFinderChecks
    {
        private static int _passed;
        private static int _failed;
        private static int _pending;

        public static int Run()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("Сверка с эталонными векторами");
            Console.WriteLine(new string('=', 70));

            string path = FindVectors();
            if (path == null)
            {
                Console.WriteLine("  ✗ shared/vectors.json не найден.");
                Console.WriteLine("    Сгенерировать в репозитории KerbPathFinder: cd site && npm run gen:vectors,");
                Console.WriteLine("    затем скопировать shared/vectors.json сюда.");
                return 2;
            }

            JObject vectors = JObject.Parse(File.ReadAllText(path));
            Console.WriteLine("Файл: " + path);
            Console.WriteLine("Версия контракта: " + vectors["version"]);
            Console.WriteLine(new string('-', 70));

            CheckNodeIdFormat(vectors);
            CheckManeuverNames(vectors);
            CheckGraphs(vectors);
            CheckRoutes(vectors);
            CheckPlaneChangeChoice();
            CheckSiblingAerobraking(vectors);
            CheckWindows(vectors);
            CheckSiblingWindows(vectors);
            CheckMoonPlanRows(vectors);
            CheckMoonList(vectors);
            CheckDirectEdge(vectors);
            CheckNoThirdPlanet(vectors);
            CheckStages();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));

            return _failed == 0 ? 0 : 1;
        }

        /// <summary>
        /// Ищет файл, поднимаясь вверх от каталога сборки. Относительный путь
        /// сюда не годится: он зависит от конфигурации и целевой платформы.
        /// </summary>
        private static string FindVectors()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, "shared", "vectors.json");
                if (File.Exists(candidate))
                {
                    return candidate;
                }
                dir = dir.Parent;
            }
            return null;
        }

        // -------------------------------------------------------------------

        /// <summary>
        /// Каждый узел из векторов должен разбираться и собираться обратно
        /// в ту же строку. Именно здесь расхождение и вылезло: TypeScript
        /// строит хаб как «system:transfer», а C# строил «*transfer:intercept».
        /// </summary>
        private static void CheckNodeIdFormat(JObject vectors)
        {
            Console.WriteLine("Имена узлов:");

            var names = new SortedSet<string>();
            foreach (JProperty pack in vectors["graphs"].Children<JProperty>())
            {
                foreach (JToken node in pack.Value["nodes"])
                {
                    names.Add(node.ToString());
                }
            }

            int bad = 0;
            foreach (string name in names)
            {
                string[] parts = name.Split(':');
                if (parts.Length != 2)
                {
                    Fail("узел «" + name + "»: ожидался вид «тело:состояние»");
                    bad++;
                    continue;
                }

                NodeKind kind;
                if (!TryParseKind(parts[1], out kind))
                {
                    Fail("узел «" + name + "»: неизвестное состояние «" + parts[1] + "»");
                    bad++;
                    continue;
                }

                string round = new NodeId(parts[0], kind).ToString();
                if (round != name)
                {
                    Fail("узел «" + name + "»: C# собирает его как «" + round + "»");
                    bad++;
                }
            }

            if (bad == 0)
            {
                Pass(string.Format("все {0} имён узлов собираются один в один", names.Count));
            }
        }

        /// <summary>
        /// Названия манёвров в шагах должны разбираться в ManeuverKind:
        /// иначе таблица маршрута в плагине окажется с пустыми строками.
        /// </summary>
        private static void CheckManeuverNames(JObject vectors)
        {
            Console.WriteLine("Названия манёвров:");

            var kinds = new SortedSet<string>();
            foreach (JToken route in vectors["routes"])
            {
                foreach (JToken step in route["steps"])
                {
                    kinds.Add(step["kind"].ToString());
                }
            }

            int bad = 0;
            foreach (string kind in kinds)
            {
                ManeuverKind parsed;
                if (!TryParseManeuver(kind, out parsed))
                {
                    Fail("манёвр «" + kind + "» не разбирается в ManeuverKind");
                    bad++;
                }
            }

            if (bad == 0)
            {
                Pass(string.Format("все {0} видов манёвров известны: {1}",
                    kinds.Count, string.Join(", ", kinds.ToArray())));
            }
        }

        /// <summary>
        /// Строит граф из той же оснастки, что и TypeScript, и сверяет
        /// структуру: состав узлов и все свойства рёбер, кроме значений Δv.
        /// </summary>
        private static void CheckGraphs(JObject vectors)
        {
            Console.WriteLine("Построение графа:");

            foreach (JProperty pack in vectors["graphs"].Children<JProperty>())
            {
                string packId = pack.Name;
                var expected = (JObject)pack.Value;

                var bodies = new FixtureBodySet(
                    (JArray)vectors["bodies"][packId], "kerbin");
                var dv = new FixtureDeltaVSource((JArray)expected["edges"]);

                Graph graph = GraphBuilder.Build(bodies, dv);

                CompareCount(packId + ": узлов", graph.Nodes.Count,
                    expected["nodeCount"].Value<int>());
                CompareCount(packId + ": рёбер", graph.Edges.Count,
                    expected["edgeCount"].Value<int>());
                CompareNodes(packId, graph, expected);
                CompareEdges(packId, graph, expected);
            }
        }

        private static void CompareCount(string what, int actual, int expected)
        {
            if (actual == expected) Pass(what + ": " + actual);
            else Fail(string.Format("{0}: ожидалось {1}, получено {2}",
                what, expected, actual));
        }

        private static void CompareNodes(string packId, Graph graph, JObject expected)
        {
            var ours = new SortedSet<string>();
            foreach (NodeId n in graph.Nodes) ours.Add(n.ToString());

            var theirs = new SortedSet<string>();
            foreach (JToken n in expected["nodes"]) theirs.Add(n.ToString());

            var missing = new List<string>(theirs);
            missing.RemoveAll(ours.Contains);
            var extra = new List<string>(ours);
            extra.RemoveAll(theirs.Contains);

            if (missing.Count == 0 && extra.Count == 0)
            {
                Pass(packId + ": состав узлов совпадает");
                return;
            }
            foreach (string m in Head(missing, 5)) Fail(packId + ": узел «" + m + "» не построен");
            foreach (string e in Head(extra, 5)) Fail(packId + ": узел «" + e + "» лишний");
        }

        private static void CompareEdges(string packId, Graph graph, JObject expected)
        {
            var theirs = new Dictionary<string, JObject>();
            foreach (JToken t in expected["edges"])
            {
                var e = (JObject)t;
                theirs[e["id"].ToString()] = e;
            }

            var ours = new Dictionary<string, Edge>();
            foreach (Edge e in graph.Edges) ours[e.Id] = e;

            int problems = 0;

            foreach (var pair in theirs)
            {
                Edge mine;
                if (!ours.TryGetValue(pair.Key, out mine))
                {
                    if (problems++ < 5) Fail(packId + ": ребро «" + pair.Key + "» не построено");
                    continue;
                }

                foreach (string diff in DiffEdge(mine, pair.Value))
                {
                    if (problems++ < 5) Fail(packId + ": " + pair.Key + " - " + diff);
                }
            }

            foreach (var pair in ours)
            {
                if (!theirs.ContainsKey(pair.Key) && problems++ < 5)
                {
                    Fail(packId + ": ребро «" + pair.Key + "» лишнее");
                }
            }

            if (problems == 0) Pass(packId + ": состав рёбер совпадает");
            else if (problems > 5) Console.WriteLine("    … и ещё " + (problems - 5));
        }

        /// <summary>
        /// Сравнивает свойства ребра. Значения Δv намеренно НЕ сравниваются:
        /// в игре они придут из Orbit и будут другими.
        /// </summary>
        private static IEnumerable<string> DiffEdge(Edge mine, JObject theirs)
        {
            if (mine.A.ToString() != theirs["a"].ToString())
                yield return "конец a: ожидался " + theirs["a"] + ", получен " + mine.A;
            if (mine.B.ToString() != theirs["b"].ToString())
                yield return "конец b: ожидался " + theirs["b"] + ", получен " + mine.B;
            if (Slug(mine.Up) != theirs["up"].ToString())
                yield return "манёвр вверх: ожидался " + theirs["up"] + ", получен " + Slug(mine.Up);
            if (Slug(mine.Down) != theirs["down"].ToString())
                yield return "манёвр вниз: ожидался " + theirs["down"] + ", получен " + Slug(mine.Down);
            if (mine.BodyId != theirs["body"].ToString())
                yield return "тело: ожидалось " + theirs["body"] + ", получено " + mine.BodyId;
            if (mine.AerobrakeableDown != theirs["aerobrakeableDown"].Value<bool>())
                yield return "аэроторможение: ожидалось " + theirs["aerobrakeableDown"]
                             + ", получено " + mine.AerobrakeableDown;
            if ((mine.PlaneChange > 0.0) != theirs["hasPlaneChange"].Value<bool>())
                yield return "коррекция плоскости: ожидалась " + theirs["hasPlaneChange"]
                             + ", получена " + (mine.PlaneChange > 0.0);
            if (mine.Composite != theirs["composite"].Value<bool>())
                yield return "составное: ожидалось " + theirs["composite"]
                             + ", получено " + mine.Composite;
            if (mine.Approximate != theirs["approximate"].Value<bool>())
                yield return "приближение: ожидалось " + theirs["approximate"]
                             + ", получено " + mine.Approximate;
        }

        /// <summary>PlaneChange → «plane-change», как в JSON.</summary>
        private static string Slug(ManeuverKind kind)
        {
            switch (kind)
            {
                case ManeuverKind.PlaneChange: return "plane-change";
                case ManeuverKind.OrbitRaise: return "orbit-raise";
                default: return kind.ToString().ToLowerInvariant();
            }
        }

        private static IEnumerable<string> Head(List<string> items, int count)
        {
            for (int i = 0; i < items.Count && i < count; i++) yield return items[i];
        }

        /// <summary>
        /// Строит маршруты и сверяет последовательность шагов. Значения Δv
        /// не сравниваются - в игре они придут из Orbit и будут другими.
        /// </summary>
        private static void CheckRoutes(JObject vectors)
        {
            Console.WriteLine("Поиск маршрута:");

            var graphs = new Dictionary<string, Graph>();

            foreach (JToken token in vectors["routes"])
            {
                var expected = (JObject)token;
                string packId = expected["pack"].ToString();

                Graph graph;
                if (!graphs.TryGetValue(packId, out graph))
                {
                    var bodies = new FixtureBodySet(
                        (JArray)vectors["bodies"][packId], "kerbin");
                    var dv = new FixtureDeltaVSource(
                        (JArray)vectors["graphs"][packId]["edges"]);
                    graph = GraphBuilder.Build(bodies, dv);
                    graphs[packId] = graph;
                }

                var opts = new RouteOptions();
                JToken aero = expected["options"]["aerobraking"];
                JToken back = expected["options"]["returnTrip"];
                if (aero != null) opts.Aerobraking = aero.Value<bool>();
                if (back != null) opts.ReturnTrip = back.Value<bool>();

                Route route = RouteFinder.Find(
                    graph,
                    ParseNode(expected["from"].ToString()),
                    ParseNode(expected["to"].ToString()),
                    opts);

                string name = expected["name"].ToString();

                if (route == null)
                {
                    Fail(name + ": маршрут не построен");
                    continue;
                }

                CompareSteps(name, route, (JArray)expected["steps"]);

                if (route.Approximate != expected["approximate"].Value<bool>())
                {
                    Fail(string.Format("{0}: пометка приближения - ожидалась {1}, получена {2}",
                        name, expected["approximate"], route.Approximate));
                }
            }
        }

        private static void CompareSteps(string name, Route route, JArray expected)
        {
            if (route.Steps.Count != expected.Count)
            {
                Fail(string.Format("{0}: шагов ожидалось {1}, получено {2}",
                    name, expected.Count, route.Steps.Count));
            }

            int limit = Math.Min(route.Steps.Count, expected.Count);
            int problems = 0;

            for (int i = 0; i < limit; i++)
            {
                Step mine = route.Steps[i];
                var theirs = (JObject)expected[i];

                var diffs = new List<string>();
                if (Slug(mine.Kind) != theirs["kind"].ToString())
                    diffs.Add("манёвр " + theirs["kind"] + " → " + Slug(mine.Kind));
                if (mine.EdgeId != theirs["edgeId"].ToString())
                    diffs.Add("ребро " + theirs["edgeId"] + " → " + mine.EdgeId);
                if (mine.BodyId != theirs["body"].ToString())
                    diffs.Add("тело " + theirs["body"] + " → " + mine.BodyId);
                if (mine.Aerobraked != theirs["aerobraked"].Value<bool>())
                    diffs.Add("аэроторможение " + theirs["aerobraked"] + " → " + mine.Aerobraked);
                if (mine.IsReturn != theirs["isReturn"].Value<bool>())
                    diffs.Add("возврат " + theirs["isReturn"] + " → " + mine.IsReturn);
                if ((mine.DvMax > mine.Dv) != theirs["isRange"].Value<bool>())
                    diffs.Add("диапазон " + theirs["isRange"] + " → " + (mine.DvMax > mine.Dv));

                if (diffs.Count > 0 && problems++ < 3)
                {
                    Fail(string.Format("{0}: шаг {1} - {2}",
                        name, i, string.Join("; ", diffs.ToArray())));
                }
            }

            if (problems == 0 && route.Steps.Count == expected.Count)
            {
                Pass(string.Format("{0}: {1} шагов совпадают", name, route.Steps.Count));
            }
        }

        private static NodeId ParseNode(string text)
        {
            string[] parts = text.Split(':');
            NodeKind kind;
            TryParseKind(parts[1], out kind);
            return new NodeId(parts[0], kind);
        }

        // -------------------------------------------------------------------

        private static bool TryParseKind(string text, out NodeKind kind)
        {
            foreach (NodeKind k in Enum.GetValues(typeof(NodeKind)))
            {
                if (string.Equals(k.ToString(), text, StringComparison.OrdinalIgnoreCase))
                {
                    kind = k;
                    return true;
                }
            }
            kind = NodeKind.Surface;
            return false;
        }

        private static bool TryParseManeuver(string text, out ManeuverKind kind)
        {
            // В JSON вид манёвра пишется через дефис: plane-change.
            string normalised = text.Replace("-", string.Empty);
            foreach (ManeuverKind k in Enum.GetValues(typeof(ManeuverKind)))
            {
                if (string.Equals(k.ToString(), normalised,
                        StringComparison.OrdinalIgnoreCase))
                {
                    kind = k;
                    return true;
                }
            }
            kind = ManeuverKind.Transfer;
            return false;
        }

        /// <summary>
        /// Прямой перелёт между спутниками тормозит атмосферой цели (2026-12-16).
        /// Прежде захват на нём был платным и с галочкой: Боп → Лейт уходил
        /// крюком через вытянутую орбиту Джула за 1 830 и выглядел дороже, чем
        /// без аэроторможения (1 416). Пол → Лейт - тот же случай; числа стоковой
        /// оснастки: по 742 на каждом конце, наклонение до 315.
        /// </summary>
        private static void CheckSiblingAerobraking(JObject vectors)
        {
            Console.WriteLine("Аэроторможение на прямом перелёте между спутниками:");
            var aero = new RouteOptions { Aerobraking = true, ReturnTrip = false };
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };

            foreach (string pack in new[] { "stock", "opm" })
            {
                var bodies = new FixtureBodySet((JArray)vectors["bodies"][pack], "kerbin");
                Graph graph = GraphBuilder.Build(bodies,
                    new FixtureDeltaVSource((JArray)vectors["graphs"][pack]["edges"]));

                if (pack == "stock")
                {
                    ExpectSteps("Боп → Лейт: прямо, без захода на Пол",
                        RouteFinder.Find(graph, ParseNode("bop:low"), ParseNode("laythe:low"), aero),
                        "Ejection bop 708", "PlaneChange laythe 0-1081", "Capture laythe aero 708");
                    ExpectSteps("Пол → Лейт: прямо, захват атмосферой",
                        RouteFinder.Find(graph, ParseNode("pol:low"), ParseNode("laythe:low"), aero),
                        "Ejection pol 742", "PlaneChange laythe 0-315", "Capture laythe aero 742");
                    ExpectSteps("Пол → Лейт без галочки: захват двигателем",
                        RouteFinder.Find(graph, ParseNode("pol:low"), ParseNode("laythe:low"), plain),
                        "Ejection pol 742", "PlaneChange laythe 0-315", "Capture laythe 742");
                    ExpectSteps("Лейт → Пол: воздуха у цели нет, захват двигателем",
                        RouteFinder.Find(graph, ParseNode("laythe:low"), ParseNode("pol:low"), aero),
                        "Ejection laythe 742", "PlaneChange pol 0-315", "Capture pol 742");
                }

                if (pack == "opm")
                {
                    // Тал - спутник Вала, а не Урлума: прямой перелёт Польта → Вал
                    // ему не «третий спутник».
                    Expect("Польта → Тал: через Вал прямым перелётом, м/с",
                        RouteFinder.Find(graph, ParseNode("polta:low"), ParseNode("tal:low"), aero).TotalMax, 1583.0);
                }

                var dearer = new List<string>();
                List<NodeId> lows = graph.Nodes.Where(n => n.Kind == NodeKind.Low).ToList();
                foreach (NodeId from in lows)
                {
                    foreach (NodeId to in lows)
                    {
                        if (from.Equals(to)) continue;
                        Route with = RouteFinder.Find(graph, from, to, aero);
                        Route without = RouteFinder.Find(graph, from, to, plain);
                        if (with != null && without != null && with.TotalMin > without.TotalMin + 0.5)
                        {
                            dearer.Add(from.BodyId + " → " + to.BodyId);
                        }
                    }
                }

                if (dearer.Count == 0) Pass(pack + ": с аэроторможением ни одна пара не дороже, чем без него");
                else Fail(pack + ": с аэроторможением дороже " + string.Join(", ", dearer.ToArray()));
            }
        }

        /// <summary>
        /// Коррекция наклонения внутри системы планеты входит в выбор пути
        /// (2026-10-29). Оснастка повторяет Сарнус OPM с числами из игры: к
        /// Овоку напрямую 940 + 482 и коррекция до 110; через Текто 150,
        /// торможение о её атмосферу и перелёт 1 252 - на 20 м/с дешевле, но
        /// коррекции 840 у Текто (9,4°) и 660 на перелёте.
        /// </summary>
        private static void CheckPlaneChangeChoice()
        {
            Console.WriteLine("Выбор пути с коррекцией наклонения:");
            var aero = new RouteOptions { Aerobraking = true, ReturnTrip = false };

            Graph inclined = SarnusGraph(840.0, 660.0);
            Route direct = RouteFinder.Find(inclined, ParseNode("kerbin:low"), ParseNode("ovok:low"), aero);
            ExpectSteps("Кербин → Овок: напрямую, а не через Текто", direct,
                "Ejection kerbin 950", "Transfer sarnus 1700", "Capture sarnus aero 1000",
                "Ejection sarnus 940", "PlaneChange ovok 0-110", "Capture ovok 482");

            // Без наклонения у Текто тот же крюк честно дешевле - его и выбрать.
            Graph flat = SarnusGraph(0.0, 0.0);
            Route viaTekto = RouteFinder.Find(flat, ParseNode("kerbin:low"), ParseNode("ovok:low"), aero);
            Expect("Кербин → Овок без наклонения у Текто: через Текто",
                viaTekto.Steps.Any(s => s.BodyId == "tekto") ? 1.0 : 0.0, 1.0);
        }

        /// <summary>Кербин и Сарнус со спутниками Овок и Текто - в формате оснастки векторов.</summary>
        private static Graph SarnusGraph(double tektoPlaneChange, double siblingPlaneChange)
        {
            var bodies = new JArray
            {
                FixtureJson("sun", null, 0.0, 0.0, new JObject()),
                FixtureJson("kerbin", "sun", 70000.0, 13.6e9, new JObject { { "lowToElliptical", 950.0 } }),
                FixtureJson("sarnus", "sun", 580000.0, 125.8e9, new JObject
                {
                    { "lowToElliptical", 5000.0 }, { "ellipticalToIntercept", 1000.0 },
                    { "toKerbolTransfer", 1700.0 }, { "planeChange", 0.0 },
                }),
                FixtureJson("ovok", "sarnus", 0.0, 12.17e6, new JObject
                {
                    { "lowToIntercept", 482.0 }, { "interceptToParentElliptical", 940.0 }, { "planeChange", 110.0 },
                }),
                FixtureJson("tekto", "sarnus", 95000.0, 97.36e6, new JObject
                {
                    { "lowToIntercept", 400.0 }, { "interceptToParentElliptical", 150.0 },
                    { "planeChange", tektoPlaneChange },
                }),
            };
            var edges = new JArray
            {
                new JObject
                {
                    { "id", "ovok:low->tekto:low" }, { "composite", true }, { "dvReference", 1252.0 },
                    { "planeChangeReference", siblingPlaneChange }, { "approximate", false },
                },
            };
            return GraphBuilder.Build(new FixtureBodySet(bodies, "kerbin"), new FixtureDeltaVSource(edges));
        }

        private static JObject FixtureJson(string id, string parent, double atmosphere, double semiMajorAxis, JObject dv)
        {
            return new JObject
            {
                { "id", id }, { "name", id },
                { "parent", parent != null ? (JToken)parent : JValue.CreateNull() }, { "radius", 100000.0 },
                { "atmosphereHeight", atmosphere }, { "semiMajorAxis", semiMajorAxis },
                { "inclination", 0.0 }, { "eccentricity", 0.0 }, { "canLand", false }, { "dv", dv },
            };
        }

        /// <summary>
        /// Перелёт между планетами по окну запуска (2026-10-26): отлёт и
        /// перелёт карты Δv - одной строкой разгона, цены разгона и торможения
        /// - у окна. Окна подставные: здесь проверяется сборка маршрута, поиск
        /// окна - в проверках окон запуска. Числа карты - стоковой оснастки:
        /// отлёт с Кербина 950, перелёт к Дюне 130, коррекция 0–10, захват 250 и
        /// скругление 360; у Джула низкая ↔ эллиптическая 2 810.
        /// </summary>
        private static void CheckWindows(JObject vectors)
        {
            Console.WriteLine("Перелёт по окну запуска:");
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));

            // Окна подставные. К Дюне - как первое окно стоковой системы:
            // разгон 1 071, торможение 655; отлёт на 1 000-й секунде, в пути 5 000.
            var windows = new Dictionary<string, LaunchWindow>
            {
                { "kerbin>duna", new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 1071.0, ArrivalDv = 655.0 } },
                { "duna>kerbin", new LaunchWindow { Departure = 9000.0, FlightTime = 4000.0, DepartureDv = 1100.0, ArrivalDv = 1500.0 } },
                { "jool>kerbin", new LaunchWindow { Departure = 2000.0, FlightTime = 9000.0, DepartureDv = 3000.0, ArrivalDv = 1200.0 } },
                { "kerbin>moho", new LaunchWindow { Departure = 3000.0, FlightTime = 2000.0, DepartureDv = 2843.0, ArrivalDv = 1963.0 } },
                { "duna>dres", new LaunchWindow { Departure = 4000.0, FlightTime = 8000.0, DepartureDv = 1500.0, ArrivalDv = 1300.0 } },
            };
            var asked = new List<string>();
            WindowLookup found = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                asked.Add(from + ">" + to + "@" + notBefore.ToString(System.Globalization.CultureInfo.InvariantCulture));
                windows.TryGetValue(from + ">" + to, out window);
                return true;
            };
            WindowLookup searching = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                window = null;
                return false;
            };
            var legs = new List<WindowLeg>();
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };

            // Кербин → Дюна: разгон окна одной строкой, коррекции нет - она в
            // разгоне, захват - торможение окна без скругления: 655 − 360 = 295.
            Route toDuna = RouteFinder.Find(graph, ParseNode("kerbin:low"), ParseNode("duna:low"), plain);
            Route byWindow = TransferWindows.Apply(toDuna, graph, 0.0, found, legs);
            ExpectSteps("Кербин → Дюна по окну", byWindow,
                "TransferBurn kerbin 1071", "PlaneChange duna 0", "Capture duna 295", "Circularize duna 360");
            Expect("Кербин → Дюна по окну: итог - цена окна, м/с", byWindow.TotalMax, 1726.0);
            Expect("Кербин → Дюна: участок один, по окну",
                legs.Count == 1 && legs[0].Source == LegSource.Window && legs[0].First ? 1.0 : 0.0, 1.0);

            // Окно ещё ищется: строка та же, разгон - сумма карты 950 + 130,
            // коррекция и захват - как были.
            Route waiting = TransferWindows.Apply(toDuna, graph, 0.0, searching, legs);
            ExpectSteps("Кербин → Дюна, окно ищется", waiting,
                "TransferBurn kerbin 1080", "PlaneChange duna 0-10", "Capture duna 250", "Circularize duna 360");
            Expect("Кербин → Дюна, окно ищется: участок ждёт",
                legs.Count == 1 && legs[0].Source == LegSource.Pending ? 1.0 : 0.0, 1.0);

            // Туда и обратно с аэроторможением. Обратное окно - от прилёта:
            // 1 000 + 5 000 = 6 000. Торможение у Дюны и у Кербина - атмосферой,
            // цена до неё - от окна.
            var both = new RouteOptions { Aerobraking = true, ReturnTrip = true };
            Route roundTrip = RouteFinder.Find(graph, ParseNode("kerbin:low"), ParseNode("duna:low"), both);
            asked.Clear();
            Route roundByWindow = TransferWindows.Apply(roundTrip, graph, 0.0, found, legs);
            ExpectSteps("туда и обратно по окнам", roundByWindow,
                "TransferBurn kerbin 1071", "PlaneChange duna 0", "Capture duna aero 295", "Circularize duna aero 360",
                "TransferBurn duna 1100", "Circularize kerbin aero 1500");
            Expect("обратное окно ищется от прилёта по первому",
                asked.Count == 2 && asked[1] == "duna>kerbin@6000" ? 1.0 : 0.0, 1.0);

            // С Лайта домой: Джул покидают с эллиптической орбиты - пришли со
            // спутника, - и её доля разгона уже оплачена: 3 000 − 2 810 = 190.
            Route fromLaythe = RouteFinder.Find(graph, ParseNode("laythe:low"), ParseNode("kerbin:low"), plain);
            ExpectSteps("Лайт → Кербин по окну", TransferWindows.Apply(fromLaythe, graph, 0.0, found, legs),
                "Ejection laythe 1070", "Capture jool 930", "TransferBurn jool 190", "Circularize kerbin 1200");

            // К Мохо атмосферы нет: захват одной строкой - всё торможение окна.
            Route toMoho = RouteFinder.Find(graph, ParseNode("kerbin:low"), ParseNode("moho:low"), plain);
            ExpectSteps("Кербин → Мохо по окну", TransferWindows.Apply(toMoho, graph, 0.0, found, legs),
                "TransferBurn kerbin 2843", "PlaneChange moho 0", "Capture moho 1963");

            // Между планетами минуя дом карта Δv переходы не описывает -
            // пометка «приближённо». По окну она снимается.
            Route dunaDres = RouteFinder.Find(graph, ParseNode("duna:low"), ParseNode("dres:low"), plain);
            Route dunaDresByWindow = TransferWindows.Apply(dunaDres, graph, 0.0, found, legs);
            ExpectSteps("Дюна → Дрес по окну", dunaDresByWindow,
                "TransferBurn duna 1500", "PlaneChange dres 0", "Capture dres 1300");
            Expect("Дюна → Дрес: карта - приближённо, окно - нет",
                dunaDres.Approximate && !dunaDresByWindow.Approximate ? 1.0 : 0.0, 1.0);

            // Внутри одной системы окон нет - маршрут прежний.
            Route toMun = RouteFinder.Find(graph, ParseNode("kerbin:low"), ParseNode("mun:low"), plain);
            Expect("Кербин → Муна: межпланетных участков нет, маршрут прежний",
                TransferWindows.Apply(toMun, graph, 0.0, found, legs) == toMun && legs.Count == 0 ? 1.0 : 0.0, 1.0);
        }

        /// <summary>
        /// Прямой перелёт между спутниками одной планеты - по окну пары (2026-12-16). Карта стока: Муна → Минмус
        /// 164 и 164, Лейт → Валл 588 и 588; подставные окна другие, чтобы было видно, откуда число.
        /// </summary>
        private static void CheckSiblingWindows(JObject vectors)
        {
            Console.WriteLine("Перелёт между спутниками по окну:");
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            var windows = new Dictionary<string, LaunchWindow>
            {
                { "mun>minmus", new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 221.0, ArrivalDv = 150.0 } },
                { "minmus>mun", new LaunchWindow { Departure = 9000.0, FlightTime = 4000.0, DepartureDv = 130.0, ArrivalDv = 300.0 } },
                { "laythe>vall", new LaunchWindow { Departure = 2000.0, FlightTime = 9000.0, DepartureDv = 800.0, ArrivalDv = 500.0 } },
                { "vall>laythe", new LaunchWindow { Departure = 2000.0, FlightTime = 9000.0, DepartureDv = 700.0, ArrivalDv = 900.0 } },
            };
            var asked = new List<string>();
            WindowLookup found = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                asked.Add(from + ">" + to + "@" + notBefore.ToString(System.Globalization.CultureInfo.InvariantCulture));
                windows.TryGetValue(from + ">" + to, out window);
                return true;
            };
            WindowLookup searching = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                window = null;
                return false;
            };
            var legs = new List<WindowLeg>();
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };
            var aero = new RouteOptions { Aerobraking = true, ReturnTrip = false };

            Route toMinmus = RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("minmus:low"), plain);
            ExpectSteps("Муна → Минмус по окну", TransferWindows.Apply(toMinmus, graph, 0.0, found, legs),
                "TransferBurn mun 221", "PlaneChange minmus 0", "Capture minmus 150");
            ExpectSteps("Муна → Минмус, окно ищется: числа карты", TransferWindows.Apply(toMinmus, graph, 0.0, searching, legs),
                "TransferBurn mun 164", "PlaneChange minmus 0-72", "Capture minmus 164");

            // Туда и обратно: обратное окно ищется после прилёта, 1 000 + 5 000.
            asked.Clear();
            Route round = RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("minmus:low"),
                new RouteOptions { Aerobraking = false, ReturnTrip = true });
            ExpectSteps("Муна → Минмус и обратно", TransferWindows.Apply(round, graph, 0.0, found, legs),
                "TransferBurn mun 221", "PlaneChange minmus 0", "Capture minmus 150",
                "TransferBurn minmus 130", "PlaneChange mun 0", "Capture mun 300");
            Expect("  обратное окно - после прилёта", asked.Contains("minmus>mun@6000") ? 1.0 : 0.0, 1.0);

            // У Лейта атмосфера: захват по окну берёт она.
            ExpectSteps("Лейт → Валл по окну",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("laythe:low"), ParseNode("vall:low"), aero), graph, 0.0, found, legs),
                "TransferBurn laythe 800", "Capture vall 500");
            ExpectSteps("Валл → Лейт по окну, аэроторможение",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("vall:low"), ParseNode("laythe:low"), aero), graph, 0.0, found, legs),
                "TransferBurn vall 700", "Capture laythe aero 900");
            ExpectSteps("Валл → Лейт по окну без аэроторможения",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("vall:low"), ParseNode("laythe:low"), plain), graph, 0.0, found, legs),
                "TransferBurn vall 700", "Capture laythe 900");

            // Мохо → Боп карта ведёт через низкую орбиту Пола: этот скачок игрок не заказывал, окна у него нет.
            asked.Clear();
            TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("moho:low"), ParseNode("bop:low"), plain), graph, 0.0, found, legs);
            Expect("Мохо → Боп: пролётный скачок Пол → Боп без окна", asked.Exists(a => a.StartsWith("pol>bop")) ? 0.0 : 1.0, 1.0);
        }

        /// <summary>
        /// Отлёт со спутника по плану в тех же строках (2026-12-16). План подставной: разгоны 250 и 90, захват 700
        /// против 800 у окна. Сумма обязана сойтись с ценой Kerb Window Finder (<see cref="MoonPrice.Apply"/>).
        /// </summary>
        private static void CheckMoonPlanRows(JObject vectors)
        {
            Console.WriteLine("Отлёт со спутника по плану:");
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            var window = new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 1000.0, ArrivalDv = 800.0 };
            WindowLookup found = (string from, string to, double notBefore, out LaunchWindow w) =>
            {
                w = window;
                return true;
            };
            var plan = new MoonDeparturePlan
            {
                TwoNodes = true, DeltaV = new Vec3(250.0, 0.0, 0.0), SecondDv = 90.0, CaptureDv = 700.0,
            };
            var legs = new List<WindowLeg>();
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };

            Route mun = TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("duna:low"), plain),
                graph, 0.0, found, legs);
            List<MoonStart> starts = MoonPrice.Starts(mun, legs, graph.Bodies);
            Expect("Муна → Дюна: один отлёт со спутника", starts.Count, 1.0);
            Route planned = MoonPrice.InRows(mun, starts[0], plan);
            ExpectSteps("  числа плана в строках", planned,
                "Ejection mun 250", "TransferBurn kerbin 90", "PlaneChange duna 0", "Capture duna 340", "Circularize duna 360");

            foreach (string moon in new[] { "mun", "ike", "gilly", "laythe" })
            {
                string to = moon == "mun" ? "duna" : "kerbin";
                Route map = TransferWindows.Apply(RouteFinder.Find(graph, ParseNode(moon + ":low"), ParseNode(to + ":low"), plain),
                    graph, 0.0, found, legs);
                Route rows = MoonPrice.InRows(map, MoonPrice.Starts(map, legs, graph.Bodies)[0], plan);
                Expect("  " + moon + " → " + to + ": всего как у Window Finder",
                    rows.TotalMin, MoonPrice.Apply(map, plan, window, to).TotalMin);
                Expect("  " + moon + " → " + to + ": строки те же", rows.Steps.Count, map.Steps.Count);
            }

            var round = new RouteOptions { Aerobraking = true, ReturnTrip = true };
            Route both = TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("kerbin:surface"), ParseNode("laythe:low"), round),
                graph, 0.0, found, legs);
            starts = MoonPrice.Starts(both, legs, graph.Bodies);
            Expect("Кербин → Лейт и обратно: отлёт с Лейта на обратном пути",
                starts.Count == 1 && starts[0].MoonId == "laythe" && both.Steps[starts[0].Burn].IsReturn ? 1.0 : 0.0, 1.0);
            Expect("  захват у Кербина в атмосфере остаётся нулём",
                MoonPrice.InRows(both, starts[0], plan).TotalMin - both.TotalMin,
                250.0 + 90.0 - Between(both, starts[0]));
        }

        private static double Between(Route route, MoonStart start)
        {
            double sum = 0.0;
            for (int i = start.Moon; i <= start.Burn; i++)
            {
                sum += route.Steps[i].Kind == ManeuverKind.Ascent ? 0.0 : route.Steps[i].Dv;
            }
            return sum;
        }

        /// <summary>
        /// Строки списка со спутника (2026-11-04). Автор на Айке: «нету окон… наверное
        /// окна главного тела системы». Строка старта говорит «Старт: Айк», значит и
        /// цена - от низкой орбиты Айка, тем же маршрутом, что «Всего» в форме, а не
        /// цена окна от низкой орбиты Дюны.
        /// <para>
        /// Окно подставное, у всех пар одно: разгон 3 500, торможение 3 000, сумма
        /// 6 500. Числа карты - стоковой оснастки: отлёт с Айка 180, захват у Дюны на
        /// вытянутую 30, у Дюны низкая ↔ вытянутая 360; с Гилли 410 и 60, у Евы 1 330;
        /// с Муны 310 и 860 до низкой орбиты Кербина; с Лейта 1 070 и 930, у Джула
        /// 2 810.
        /// </para>
        /// </summary>
        private static void CheckMoonList(JObject vectors)
        {
            Console.WriteLine("Цена строк списка со спутника:");
            var window = new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 3500.0, ArrivalDv = 3000.0 };
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            Dictionary<string, LaunchBody> system = LaunchSystem(bodies);

            // 180 + 30 + (3 500 − 360) + 3 000 = 6 350: на 150 дешевле цены окна от Дюны.
            ExpectRow("Айк → Мохо: от низкой орбиты Айка", graph, system, "ike", "moho", window, 6350.0);
            ExpectSteps("  шаги: как у Kerb Path Finder", Priced(graph, system, "ike", "moho", window),
                "Ejection ike 180", "Capture duna 30", "TransferBurn duna 3140", "PlaneChange moho 0", "Capture moho 3000");
            // К Кербину: 180 + 30 + 3 140 + 3 000. Торможение окна - скруглением, захвата нет.
            ExpectRow("Айк → Кербин: то же", graph, system, "ike", "kerbin", window, 6350.0);
            // Карта ведёт к Дресу прямым ребром, а цена та же, что у остальных строк Айка. Прежде
            // аппарат скруглялся у Дюны и разгонялся заново: на 2 × 360 дороже, 7 070.
            ExpectRow("Айк → Дрес: прямое ребро, цена как у соседних строк", graph, system, "ike", "dres", window, 6350.0);

            // 410 + 60 + (3 500 − 1 330) + 3 000 = 5 640.
            ExpectRow("Гилли → Мохо: от низкой орбиты Гилли", graph, system, "gilly", "moho", window, 5640.0);
            // 310 + (3 500 − 860) + 3 000 = 5 950. Прежде через низкую орбиту Кербина: 310 + 860 + 3 500 + 3 000 = 7 670.
            ExpectRow("Муна → Мохо: от низкой орбиты Муны", graph, system, "mun", "moho", window, 5950.0);
            // 1 070 + 930 + (3 500 − 2 810) + 3 000 = 5 690.
            ExpectRow("Лейт → Мохо: от низкой орбиты Лейта", graph, system, "laythe", "moho", window, 5690.0);

            // Сосед и обычная планета - прежняя цена окна: 3 500 + 3 000.
            ExpectRow("Муна → Минмус: своё окно, цена прежняя", graph, system, "mun", "minmus", window, 6500.0);
            ExpectRow("Лейт → Валл: своё окно, цена прежняя", graph, system, "laythe", "vall", window, 6500.0);
            ExpectRow("Кербин → Мохо: планета, цена прежняя", graph, system, "kerbin", "moho", window, 6500.0);

            // Переключатель «Показать окна от Кербина» (2026-11-04). Включён - цена окна, 3 500 + 3 000, как у
            // строки с самого Кербина, а не цена маршрута со спутника. Выключен - числа те же, что выше.
            ExpectRow("Айк, переключатель включён: Мохо как с Кербина", graph, system,
                HomeWindows.Origin("ike", "kerbin", true), "moho", window, 6500.0);
            ExpectRow("Айк, выключен: как было", graph, system,
                HomeWindows.Origin("ike", "kerbin", false), "moho", window, 6350.0);
            ExpectRow("Муна, включён: Мохо как с Кербина", graph, system,
                HomeWindows.Origin("mun", "kerbin", true), "moho", window, 6500.0);
            ExpectRow("Муна, выключен: как было", graph, system,
                HomeWindows.Origin("mun", "kerbin", false), "moho", window, 5950.0);
            ExpectRow("Кербин, включён: ничего не меняет", graph, system,
                HomeWindows.Origin("kerbin", "kerbin", true), "moho", window, 6500.0);

            // Пара, где спутник - только цель: форма считала её так и раньше.
            Expect("Кербин → Айк: маршрут нужен",
                TransferWindows.NeedsChain(TransferRoute.Resolve(system, "kerbin", "ike"), "kerbin", "ike") ? 1.0 : 0.0, 1.0);
            Expect("Кербин → Муна: окна нет, маршрут не нужен",
                TransferWindows.NeedsChain(TransferRoute.Resolve(system, "kerbin", "mun"), "kerbin", "mun") ? 1.0 : 0.0, 0.0);

            // Кнопка «Куда» даёт ту же пару, что и строка, и ещё тела не из списка. Спутник
            // другой планеты: 180 + 30 + 3 140, захват у Джула на вытянутую 3 000 − 2 810 =
            // 190, переход к Лейту 930, захват 1 070 - итого 5 540.
            Route toLaythe = Priced(graph, system, "ike", "laythe", window);
            Expect("Айк → Лейт кнопкой «Куда»: тем же маршрутом",
                toLaythe != null ? toLaythe.TotalMin : double.NaN, 5540.0);
            Expect("Айк → Дюна кнопкой «Куда»: окно не нужно",
                TransferRoute.Resolve(system, "ike", "duna").Kind == RouteKind.Nested ? 1.0 : 0.0, 1.0);

            // Маршрута нет или в нём нет перелёта между планетами - цены маршрута нет,
            // и вкладка прямо называет, откуда считано.
            TransferRoute toMoho = TransferRoute.Resolve(system, "ike", "moho");
            Expect("тела нет на карте - маршрута нет",
                TransferWindows.ChainRoute(graph, "ike", "gael") == null ? 1.0 : 0.0, 1.0);
            Expect("нет маршрута - нет и цены по нему",
                TransferWindows.ByWindow(null, graph, toMoho, window) == null ? 1.0 : 0.0, 1.0);
            Expect("прямой перелёт между спутниками - тоже по окну пары",
                TransferWindows.ByWindow(TransferWindows.ChainRoute(graph, "mun", "minmus"), graph,
                    TransferRoute.Resolve(system, "mun", "minmus"), window) != null ? 1.0 : 0.0, 1.0);

            // Сток: 9 спутников, у каждого 6 других планет. OPM: 21 спутник и 9 других
            // планет. У Tal - ещё две строки: соседи спутника Wal, вокруг которого он обращается.
            CheckMoonRows("стоковая система", vectors, "stock", window, 54, 0);
            CheckMoonRows("Outer Planets Mod", vectors, "opm", window, 189, 2);
            Console.WriteLine();
        }

        /// <summary>
        /// У каждого спутника пака - строки всех планет, у каждой цена маршрутом и без
        /// диапазона: столбец Δv шириной 100 px его не вместил бы. Диапазон дала бы
        /// коррекция наклонения, а её платят только по пути вверх, к спутнику: со
        /// спутника к планете идут вниз, а между планетами поворот - в разгоне окна.
        /// <para>
        /// Строки к соседям спутника, вокруг которого обращается тело (Tal → Polta), перелёта между планетами не
        /// содержат, цены по окну у них нет: остаётся цена окна с пометкой, откуда она.
        /// </para>
        /// </summary>
        private static void CheckMoonRows(string pack, JObject vectors, string packId, LaunchWindow window,
            int planetRows, int nestedRows)
        {
            var bodies = new FixtureBodySet((JArray)vectors["bodies"][packId], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"][packId]["edges"]));
            Dictionary<string, LaunchBody> system = LaunchSystem(bodies);

            int toPlanets = 0, nested = 0, bad = 0;
            string firstBad = null;
            foreach (IBodyData body in bodies.Bodies)
            {
                if (body.ParentId == null || body.ParentId == bodies.Root.Id)
                {
                    continue;
                }
                foreach (string target in TransferRoute.ListTargets(system, body.Id))
                {
                    TransferRoute pair = TransferRoute.Resolve(system, body.Id, target);
                    if (!TransferWindows.NeedsChain(pair, body.Id, target))
                    {
                        continue;
                    }

                    Route priced = Priced(graph, system, body.Id, target, window);
                    bool right;
                    if (pair.Center.Id == bodies.Root.Id)
                    {
                        toPlanets++;
                        right = priced != null && priced.TotalMax <= priced.TotalMin;
                    }
                    else
                    {
                        nested++;
                        right = priced == null;
                    }
                    if (!right)
                    {
                        bad++;
                        firstBad = firstBad ?? body.Id + " → " + target;
                    }
                }
            }
            Expect(pack + ": строк со спутника к планетам", toPlanets, planetRows);
            Expect(pack + ": строк к соседям планеты-спутника", nested, nestedRows);
            Expect(pack + ": цена у всех как обещано" + (firstBad != null ? " (не так у " + firstBad + ")" : ""), bad, 0.0);
        }

        /// <summary>
        /// Прямое ребро карты между планетами идёт с низкой орбиты на низкую (2026-11-04). Прежде
        /// аппарат со спутника скруглялся у своей планеты и разгонялся заново на всю цену окна:
        /// Айк → Дрес стоил на 2 × 360 дороже соседних строк Айка, спутник Сарнуса - на 2 × 1 540.
        /// Так же и прибытие к спутнику: торможение на низкую и снова разгон на вытянутую.
        /// <para>
        /// Окна подставные. Числа карты - стоковой оснастки: отлёт с Айка 180, с вытянутой орбиты
        /// Дюны к Айку 30, у Дюны низкая ↔ вытянутая 360, у Джула 2 810, с Лейта 1 070 и 930. Разбивки
        /// прямого ребра оснастка не несёт: Дюна ↔ Дрес 1 531 пополам, 765,5 и 765,5, коррекция 0 – 765.
        /// </para>
        /// </summary>
        private static void CheckDirectEdge(JObject vectors)
        {
            Console.WriteLine("Прямое ребро без лишнего захода на низкую орбиту:");
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));

            var windows = new Dictionary<string, LaunchWindow>
            {
                { "duna>dres", new LaunchWindow { Departure = 4000.0, FlightTime = 8000.0, DepartureDv = 1500.0, ArrivalDv = 1300.0 } },
                { "dres>duna", new LaunchWindow { Departure = 9000.0, FlightTime = 7000.0, DepartureDv = 1200.0, ArrivalDv = 1500.0 } },
                { "kerbin>duna", new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 1071.0, ArrivalDv = 655.0 } },
                { "kerbin>jool", new LaunchWindow { Departure = 1000.0, FlightTime = 9000.0, DepartureDv = 2000.0, ArrivalDv = 3200.0 } },
                { "jool>kerbin", new LaunchWindow { Departure = 2000.0, FlightTime = 9000.0, DepartureDv = 3000.0, ArrivalDv = 1200.0 } },
            };
            WindowLookup found = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                windows.TryGetValue(from + ">" + to, out window);
                return true;
            };
            WindowLookup searching = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                window = null;
                return false;
            };
            var legs = new List<WindowLeg>();
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };
            var aero = new RouteOptions { Aerobraking = true, ReturnTrip = false };

            // Отлёт. 180 + 30 + (1 500 − 360) + 1 300 = 2 650; прежде 3 370: скругление 360 и разгон 1 500.
            Route ikeDres = RouteFinder.Find(graph, ParseNode("ike:low"), ParseNode("dres:low"), plain);
            Route ikeDresByWindow = TransferWindows.Apply(ikeDres, graph, 0.0, found, legs);
            ExpectSteps("Айк → Дрес по окну", ikeDresByWindow,
                "Ejection ike 180", "Capture duna 30", "TransferBurn duna 1140", "PlaneChange dres 0", "Capture dres 1300");
            Expect("Айк → Дрес: итог, м/с", ikeDresByWindow.TotalMax, 2650.0);
            Expect("Айк → Дрес: разгон - с вытянутой орбиты Дюны",
                FirstOf(ikeDresByWindow, ManeuverKind.TransferBurn).From.Equals(ParseNode("duna:elliptical")) ? 1.0 : 0.0, 1.0);

            // Окна ещё нет: строки те же, разгон - по карте без той же доли, 765,5 − 360.
            ExpectSteps("Айк → Дрес, окно ищется: те же строки", TransferWindows.Apply(ikeDres, graph, 0.0, searching, legs),
                "Ejection ike 180", "Capture duna 30", "TransferBurn duna 406", "PlaneChange dres 0-765", "Capture dres 766");

            // Прибытие. Торможение окна - на вытянутую: 1 500 − 360. Итог 1 200 + 1 140 + 30 + 180 = 2 550,
            // прежде 3 270: торможение на низкую 1 500 и снова разгон на вытянутую 360.
            Route dresIke = RouteFinder.Find(graph, ParseNode("dres:low"), ParseNode("ike:low"), plain);
            Route dresIkeByWindow = TransferWindows.Apply(dresIke, graph, 0.0, found, legs);
            ExpectSteps("Дрес → Айк по окну", dresIkeByWindow,
                "TransferBurn dres 1200", "PlaneChange duna 0", "Capture duna 1140", "Ejection duna 30", "Capture ike 180");
            Expect("Дрес → Айк: захват - на вытянутую орбиту Дюны",
                FirstOf(dresIkeByWindow, ManeuverKind.Capture).To.Equals(ParseNode("duna:elliptical")) ? 1.0 : 0.0, 1.0);
            ExpectSteps("Дрес → Айк, окно ищется: те же строки", TransferWindows.Apply(dresIke, graph, 0.0, searching, legs),
                "TransferBurn dres 766", "PlaneChange duna 0-765", "Capture duna 406", "Ejection duna 30", "Capture ike 180");

            // Туда и обратно: обе стороны каждого перелёта, строки обратного пути помечены им.
            var both = new RouteOptions { Aerobraking = false, ReturnTrip = true };
            ExpectSteps("Дрес → Айк и обратно", TransferWindows.Apply(
                    RouteFinder.Find(graph, ParseNode("dres:low"), ParseNode("ike:low"), both), graph, 0.0, found, legs),
                "TransferBurn dres 1200", "PlaneChange duna 0", "Capture duna 1140", "Ejection duna 30", "Capture ike 180",
                "Ejection ike 180", "Capture duna 30", "TransferBurn duna 1140", "PlaneChange dres 0", "Capture dres 1300");

            // Остановка на низкой орбите Дюны заказана игроком: скругление и полный разгон остаются.
            ExpectSteps("Айк → Дюна → Дрес: остановка на низкой орбите, скругление заказано", TransferWindows.Apply(
                    RouteFinder.Find(graph, new[] { ParseNode("ike:low"), ParseNode("duna:low"), ParseNode("dres:low") }, plain),
                    graph, 0.0, found, legs),
                "Ejection ike 180", "Capture duna 30", "Circularize duna 360", "TransferBurn duna 1500", "PlaneChange dres 0", "Capture dres 1300");
            ExpectSteps("Дрес → Дюна → Айк: то же на прибытии", TransferWindows.Apply(
                    RouteFinder.Find(graph, new[] { ParseNode("dres:low"), ParseNode("duna:low"), ParseNode("ike:low") }, plain),
                    graph, 0.0, found, legs),
                "TransferBurn dres 1200", "PlaneChange duna 0", "Capture duna 1500", "Ejection duna 360", "Ejection duna 30", "Capture ike 180");

            // С аэроторможением. Уход со спутника и разгон с вытянутой орбиты - один импульс по ходу в
            // перицентре, атмосфера его не заменит: захват у планеты платный. Прежде на пути через
            // межпланетное пространство он был бесплатным: Лейт → Кербин занижен на 930.
            ExpectSteps("Айк → Дрес с аэроторможением: цена как без него",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("ike:low"), ParseNode("dres:low"), aero), graph, 0.0, found, legs),
                "Ejection ike 180", "Capture duna 30", "TransferBurn duna 1140", "PlaneChange dres 0", "Capture dres 1300");
            ExpectSteps("Лейт → Кербин с аэроторможением: захват у Джула платный",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("laythe:low"), ParseNode("kerbin:low"), aero), graph, 0.0, found, legs),
                "Ejection laythe 1070", "Capture jool 930", "TransferBurn jool 190", "Circularize kerbin aero 1200");
            ExpectSteps("Лейт → Кербин с аэроторможением, окно ищется: тоже платный",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("laythe:low"), ParseNode("kerbin:low"), aero), graph, 0.0, searching, legs),
                "Ejection laythe 1070", "Capture jool 930", "TransferBurn jool 1140", "Circularize kerbin aero 950");

            // Атмосфера там, где она гасит скорость, остаётся бесплатной: подход по гиперболе и спуск на низкую орбиту.
            ExpectSteps("Кербин → Лейт с аэроторможением: захват у Джула по гиперболе бесплатный",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("kerbin:low"), ParseNode("laythe:low"), aero), graph, 0.0, found, legs),
                "TransferBurn kerbin 2000", "PlaneChange jool 0", "Capture jool aero 390", "Ejection jool 930", "Capture laythe aero 1070");
            ExpectSteps("Лейт → Джул с аэроторможением: разгона нет, спуск бесплатный",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("laythe:low"), ParseNode("jool:low"), aero), graph, 0.0, found, legs),
                "Ejection laythe 1070", "Capture jool aero 930", "Circularize jool aero 2810");
            ExpectSteps("Айк → Дюна → Дрес с аэроторможением: на низкую орбиту атмосферой, разгон полный", TransferWindows.Apply(
                    RouteFinder.Find(graph, new[] { ParseNode("ike:low"), ParseNode("duna:low"), ParseNode("dres:low") }, aero),
                    graph, 0.0, found, legs),
                "Ejection ike 180", "Capture duna aero 30", "Circularize duna aero 360", "TransferBurn duna 1500", "PlaneChange dres 0", "Capture dres 1300");

            // Два перелёта подряд: прилёт к Дюне - по гиперболе, у него своя цена по окну. С 2026-12-07 сам
            // Кербин → Дрес к Дюне не заходит (CheckNoThirdPlanet), поэтому остановку у неё задаёт игрок.
            ExpectSteps("Кербин → Дюна → Дрес с аэроторможением: два окна подряд",
                TransferWindows.Apply(RouteFinder.Find(graph,
                    new[] { ParseNode("kerbin:low"), ParseNode("duna:low"), ParseNode("dres:low") }, aero), graph, 0.0, found, legs),
                "TransferBurn kerbin 1071", "PlaneChange duna 0", "Capture duna aero 295", "Circularize duna aero 360",
                "TransferBurn duna 1500", "PlaneChange dres 0", "Capture dres 1300");

            // Цель с атмосферой: прямое ребро тормозит ей, как и путь через межпланетное пространство.
            // Прежде галочка здесь ни на что не влияла: Дрес → Дюна платил все 1 500.
            ExpectSteps("Дрес → Дюна с аэроторможением: торможение атмосферой",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("dres:low"), ParseNode("duna:low"), aero), graph, 0.0, found, legs),
                "TransferBurn dres 1200", "PlaneChange duna 0", "Capture duna aero 1500");
            ExpectSteps("Дрес → Дюна с аэроторможением, окно ищется: тоже атмосферой",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("dres:low"), ParseNode("duna:low"), aero), graph, 0.0, searching, legs),
                "TransferBurn dres 766", "PlaneChange duna 0-765", "Capture duna aero 766");
            ExpectSteps("Дрес → Дюна без аэроторможения: двигателем",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("dres:low"), ParseNode("duna:low"), plain), graph, 0.0, found, legs),
                "TransferBurn dres 1200", "PlaneChange duna 0", "Capture duna 1500");
            ExpectSteps("Дрес → Айк с аэроторможением: атмосферой на вытянутую орбиту",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("dres:low"), ParseNode("ike:low"), aero), graph, 0.0, found, legs),
                "TransferBurn dres 1200", "PlaneChange duna 0", "Capture duna aero 1140", "Ejection duna 30", "Capture ike 180");
            ExpectSteps("Дюна → Дрес с аэроторможением: у Дреса атмосферы нет",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("duna:low"), ParseNode("dres:low"), aero), graph, 0.0, found, legs),
                "TransferBurn duna 1500", "PlaneChange dres 0", "Capture dres 1300");

            CheckDirectEdgeRows("стоковая система", vectors, "stock");
            CheckDirectEdgeRows("Outer Planets Mod", vectors, "opm");
            CheckLowLinkedMoons(vectors);
            Console.WriteLine();
        }

        /// <summary>
        /// Муна, Минмус и Карен связаны на карте сразу с низкой орбитой планеты (2026-11-04). Прежде аппарат
        /// тормозил на неё и разгонялся заново на всю цену окна: Муна → Мохо стоил на 2 × 860 дороже. После
        /// ухода со спутника он и так проходит низкую высоту на 860 м/с быстрее круговой скорости, поэтому
        /// импульс в перицентре - разгон окна минус 860, а строки захвата нет. На прилёте к такому спутнику то
        /// же: торможение окна минус переход.
        /// <para>
        /// Окна подставные. Числа карты - оснастки: отлёт с Муны 310, Кербин ↔ Муна 860; отлёт с Минмуса 160,
        /// Кербин ↔ Минмус 930; низкая ↔ вытянутая у Кербина 950, перелёт к Мохо 760, отлёт с Мохо 2 410;
        /// отлёт с Карен 100, Плоцк ↔ Карен 230.
        /// </para>
        /// </summary>
        private static void CheckLowLinkedMoons(JObject vectors)
        {
            var bodies = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph graph = GraphBuilder.Build(bodies,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            var windows = new Dictionary<string, LaunchWindow>
            {
                { "kerbin>moho", new LaunchWindow { Departure = 3000.0, FlightTime = 2000.0, DepartureDv = 2843.0, ArrivalDv = 1963.0 } },
                { "moho>kerbin", new LaunchWindow { Departure = 6000.0, FlightTime = 2000.0, DepartureDv = 3000.0, ArrivalDv = 1500.0 } },
            };
            WindowLookup found = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                windows.TryGetValue(from + ">" + to, out window);
                return true;
            };
            WindowLookup searching = (string from, string to, double notBefore, out LaunchWindow window) =>
            {
                window = null;
                return false;
            };
            var legs = new List<WindowLeg>();
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };
            var aero = new RouteOptions { Aerobraking = true, ReturnTrip = false };

            // Отлёт: 310 + (2 843 − 860) + 1 963 = 4 256; прежде 5 976.
            Route munMoho = TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("moho:low"), plain), graph, 0.0, found, legs);
            ExpectSteps("Муна → Мохо по окну", munMoho,
                "Ejection mun 310", "TransferBurn kerbin 1983", "PlaneChange moho 0", "Capture moho 1963");
            Expect("Муна → Мохо: итог, м/с", munMoho.TotalMax, 4256.0);
            Expect("Муна → Мохо: разгон - с вытянутой орбиты Кербина",
                FirstOf(munMoho, ManeuverKind.TransferBurn).From.Equals(ParseNode("kerbin:elliptical")) ? 1.0 : 0.0, 1.0);
            // Окна нет: по карте 950 + 760 − 860.
            ExpectSteps("Муна → Мохо, окно ищется: те же строки",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("moho:low"), plain), graph, 0.0, searching, legs),
                "Ejection mun 310", "TransferBurn kerbin 850", "PlaneChange moho 0-2520", "Capture moho 2410");
            // Импульс по ходу атмосфера не заменит: цена та же, что без галочки.
            ExpectSteps("Муна → Мохо с аэроторможением: цена как без него",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("moho:low"), aero), graph, 0.0, found, legs),
                "Ejection mun 310", "TransferBurn kerbin 1983", "PlaneChange moho 0", "Capture moho 1963");

            // Прилёт: 3 000 + (1 500 − 860) + 310 = 3 950; прежде 5 670: скругление 1 500 и снова переход 860.
            Route mohoMun = TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("moho:low"), ParseNode("mun:low"), plain), graph, 0.0, found, legs);
            ExpectSteps("Мохо → Муна по окну: торможение на вытянутую, без перехода", mohoMun,
                "TransferBurn moho 3000", "Capture kerbin 640", "Capture mun 310");
            Expect("Мохо → Муна: торможение сразу на переход к Муне",
                FirstOf(mohoMun, ManeuverKind.Capture).To.Equals(ParseNode("mun:intercept")) ? 1.0 : 0.0, 1.0);
            ExpectSteps("Мохо → Муна, окно ищется: те же строки",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("moho:low"), ParseNode("mun:low"), plain), graph, 0.0, searching, legs),
                "TransferBurn moho 3170", "Capture kerbin 90", "Capture mun 310");
            ExpectSteps("Мохо → Муна с аэроторможением: торможение атмосферой",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("moho:low"), ParseNode("mun:low"), aero), graph, 0.0, found, legs),
                "TransferBurn moho 3000", "Capture kerbin aero 640", "Capture mun 310");
            // У Минмуса коррекция наклонения остаётся: её платят у него самого, а не у Кербина. 1 500 − 930.
            ExpectSteps("Мохо → Минмус: коррекция у Минмуса остаётся",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("moho:low"), ParseNode("minmus:low"), plain), graph, 0.0, found, legs),
                "TransferBurn moho 3000", "Capture kerbin 570", "PlaneChange minmus 0-340", "Capture minmus 160");

            ExpectSteps("Муна → Мохо и обратно: обе стороны",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("moho:low"),
                    new RouteOptions { Aerobraking = false, ReturnTrip = true }), graph, 0.0, found, legs),
                "Ejection mun 310", "TransferBurn kerbin 1983", "PlaneChange moho 0", "Capture moho 1963",
                "TransferBurn moho 3000", "Capture kerbin 640", "Capture mun 310");

            // Низкую орбиту заказал игрок - остановкой или целью: там и захват, и полный разгон.
            ExpectSteps("Муна → Кербин → Мохо: остановка на низкой орбите, захват заказан", TransferWindows.Apply(
                    RouteFinder.Find(graph, new[] { ParseNode("mun:low"), ParseNode("kerbin:low"), ParseNode("moho:low") }, plain),
                    graph, 0.0, found, legs),
                "Ejection mun 310", "Capture kerbin 860", "TransferBurn kerbin 2843", "PlaneChange moho 0", "Capture moho 1963");
            ExpectSteps("Мохо → Кербин → Муна: то же на прибытии", TransferWindows.Apply(
                    RouteFinder.Find(graph, new[] { ParseNode("moho:low"), ParseNode("kerbin:low"), ParseNode("mun:low") }, plain),
                    graph, 0.0, found, legs),
                "TransferBurn moho 3000", "Circularize kerbin 1500", "Ejection kerbin 860", "Capture mun 310");
            ExpectSteps("Муна → Кербин: перелёта нет, маршрут прежний",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("mun:low"), ParseNode("kerbin:low"), plain), graph, 0.0, found, legs),
                "Ejection mun 310", "Capture kerbin 860");
            ExpectSteps("Кербин → Муна: перелёта нет, маршрут прежний",
                TransferWindows.Apply(RouteFinder.Find(graph, ParseNode("kerbin:low"), ParseNode("mun:low"), plain), graph, 0.0, found, legs),
                "Ejection kerbin 860", "Capture mun 310");

            // Карен у Плоцка в OPM: и прямое ребро, и путь через межпланетное пространство.
            var opm = new FixtureBodySet((JArray)vectors["bodies"]["opm"], "kerbin");
            Graph opmGraph = GraphBuilder.Build(opm, new FixtureDeltaVSource((JArray)vectors["graphs"]["opm"]["edges"]));
            var one = new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 3500.0, ArrivalDv = 3000.0 };
            WindowLookup always = (string from, string to, double notBefore, out LaunchWindow w) =>
            {
                w = one;
                return true;
            };
            ExpectSteps("Карен → Сарнус: прямое ребро, разгон минус 230",
                TransferWindows.Apply(RouteFinder.Find(opmGraph, ParseNode("karen:low"), ParseNode("sarnus:low"), plain), opmGraph, 0.0, always, legs),
                "Ejection karen 100", "TransferBurn plock 3270", "PlaneChange sarnus 0", "Capture sarnus 3000");
            ExpectSteps("Сарнус → Карен: прямое ребро, торможение минус 230",
                TransferWindows.Apply(RouteFinder.Find(opmGraph, ParseNode("sarnus:low"), ParseNode("karen:low"), plain), opmGraph, 0.0, always, legs),
                "TransferBurn sarnus 3500", "PlaneChange plock 0", "Capture plock 2770", "Capture karen 100");
            ExpectSteps("Карен → Кербин: через межпланетное пространство, разгон минус 230",
                TransferWindows.Apply(RouteFinder.Find(opmGraph, ParseNode("karen:low"), ParseNode("kerbin:low"), plain), opmGraph, 0.0, always, legs),
                "Ejection karen 100", "TransferBurn plock 3270", "Circularize kerbin 3000");
        }

        /// <summary>
        /// Все пары тел пака. По окну цена не зависит от ветки карты, а состав строк - от окна. До
        /// правки 2026-11-04 цена у прямого ребра расходилась со спутника и к спутнику: 1 строка в
        /// стоке и 44 в OPM шли через скругление перед разгоном.
        /// </summary>
        private static void CheckDirectEdgeRows(string pack, JObject vectors, string packId)
        {
            var bodies = new FixtureBodySet((JArray)vectors["bodies"][packId], "kerbin");
            var source = new FixtureDeltaVSource((JArray)vectors["graphs"][packId]["edges"]);
            Graph graph = GraphBuilder.Build(bodies, source);
            Graph throughHub = GraphBuilder.Build(bodies, new NoDirectPlanetEdges(source, bodies.Root.Id));

            var window = new LaunchWindow { Departure = 1000.0, FlightTime = 5000.0, DepartureDv = 3500.0, ArrivalDv = 3000.0 };
            WindowLookup found = (string from, string to, double notBefore, out LaunchWindow w) =>
            {
                w = window;
                return true;
            };
            WindowLookup searching = (string from, string to, double notBefore, out LaunchWindow w) =>
            {
                w = null;
                return false;
            };
            var plain = new RouteOptions { Aerobraking = false, ReturnTrip = false };
            var aero = new RouteOptions { Aerobraking = true, ReturnTrip = false };
            var legs = new List<WindowLeg>();

            int compared = 0, branchDiffers = 0, circularized = 0, shapeDiffers = 0;
            int comparedAero = 0, branchDiffersAero = 0;
            string firstBranch = null, firstCircularized = null, firstShape = null, firstBranchAero = null;
            foreach (IBodyData a in bodies.Bodies)
            {
                foreach (IBodyData b in bodies.Bodies)
                {
                    if (a.ParentId == null || b.ParentId == null || a.Id == b.Id)
                    {
                        continue;
                    }
                    NodeId from = new NodeId(a.Id, NodeKind.Low), to = new NodeId(b.Id, NodeKind.Low);

                    Route direct = RouteFinder.Find(graph, from, to, plain);
                    Route hub = RouteFinder.Find(throughHub, from, to, plain);
                    if (direct != null && hub != null)
                    {
                        Route priced = TransferWindows.Apply(direct, graph, 0.0, found, legs);
                        bool byWindow = legs.Count == 1 && legs[0].Source == LegSource.Window;
                        double hubCost = TransferWindows.Apply(hub, throughHub, 0.0, found, legs).TotalMin;
                        if (byWindow && direct.Steps.Count != hub.Steps.Count)
                        {
                            compared++;
                            if (Math.Abs(priced.TotalMin - hubCost) > 0.5)
                            {
                                branchDiffers++;
                                firstBranch = firstBranch ?? a.Id + " → " + b.Id;
                            }
                        }
                        for (int i = 0; i + 1 < priced.Steps.Count; i++)
                        {
                            bool circularizes = priced.Steps[i].Kind == ManeuverKind.Circularize
                                || priced.Steps[i].Kind == ManeuverKind.Capture && priced.Steps[i].To.HasValue
                                    && priced.Steps[i].To.Value.Kind == NodeKind.Low;
                            if (circularizes && priced.Steps[i + 1].Kind == ManeuverKind.TransferBurn)
                            {
                                circularized++;
                                firstCircularized = firstCircularized ?? a.Id + " → " + b.Id;
                            }
                        }
                    }

                    // С галочкой: только перелёты одним окном - два окна подряд карта выбирает сама.
                    Route directAero = RouteFinder.Find(graph, from, to, aero);
                    Route hubAero = RouteFinder.Find(throughHub, from, to, aero);
                    if (directAero != null && hubAero != null && directAero.Steps.Count != hubAero.Steps.Count)
                    {
                        Route pricedAero = TransferWindows.Apply(directAero, graph, 0.0, found, legs);
                        bool oneWindow = legs.Count == 1 && legs[0].Source == LegSource.Window;
                        double hubAeroCost = TransferWindows.Apply(hubAero, throughHub, 0.0, found, legs).TotalMin;
                        if (oneWindow && legs.Count == 1)
                        {
                            comparedAero++;
                            if (Math.Abs(pricedAero.TotalMin - hubAeroCost) > 0.5)
                            {
                                branchDiffersAero++;
                                firstBranchAero = firstBranchAero ?? a.Id + " → " + b.Id;
                            }
                        }
                    }

                    foreach (RouteOptions options in new[] { plain, aero })
                    {
                        Route route = RouteFinder.Find(graph, from, to, options);
                        if (route != null && Shape(TransferWindows.Apply(route, graph, 0.0, found, legs))
                            != Shape(TransferWindows.Apply(route, graph, 0.0, searching, legs)))
                        {
                            shapeDiffers++;
                            firstShape = firstShape ?? a.Id + " → " + b.Id;
                        }
                    }
                }
            }

            Expect(pack + ": есть пары, где карта выбрала прямое ребро", compared > 0 ? 1.0 : 0.0, 1.0);
            Expect(pack + ": по окну цена не зависит от ветки карты, пар " + compared
                + (firstBranch != null ? " (не так у " + firstBranch + ")" : ""), branchDiffers, 0.0);
            Expect(pack + ": с аэроторможением тоже, пар " + comparedAero
                + (firstBranchAero != null ? " (не так у " + firstBranchAero + ")" : ""), branchDiffersAero, 0.0);
            Expect(pack + ": нигде нет скругления перед разгоном"
                + (firstCircularized != null ? " (есть у " + firstCircularized + ")" : ""), circularized, 0.0);
            Expect(pack + ": состав строк от окна не зависит"
                + (firstShape != null ? " (зависит у " + firstShape + ")" : ""), shapeDiffers, 0.0);
        }

        /// <summary>
        /// Маршрут без остановок не заходит к третьей планете (2026-12-07). Прямое ребро Дюна ↔ Дрес -
        /// точный переход Хомана, а путь Кербин → Дрес через межпланетное пространство идёт по числам карты Δv
        /// с запасом: захват у Дреса 1 290. Кербин → Дюна с бесплатным аэроторможением и дальше прямым ребром
        /// выходил на 100 м/с дешевле, и Дейкстра вела игрока к Дюне ждать окно 2 года ради этих 100 м/с.
        /// Внутри системы одной планеты крюк остаётся: Кербин → Илу в OPM идёт через Текто по векторам сайта.
        /// </summary>
        private static void CheckNoThirdPlanet(JObject vectors)
        {
            Console.WriteLine("Маршрут без остановок не заходит к третьей планете:");
            foreach (string packId in new[] { "stock", "opm" })
            {
                var bodies = new FixtureBodySet((JArray)vectors["bodies"][packId], "kerbin");
                Graph graph = GraphBuilder.Build(bodies,
                    new FixtureDeltaVSource((JArray)vectors["graphs"][packId]["edges"]));
                string rootId = bodies.Root.Id;

                int routes = 0, detours = 0;
                string firstDetour = null;
                foreach (IBodyData a in bodies.Bodies)
                {
                    foreach (IBodyData b in bodies.Bodies)
                    {
                        if (a.ParentId == null || b.ParentId == null || a.Id == b.Id)
                        {
                            continue;
                        }
                        var allowed = new HashSet<string> { PlanetOf(bodies, a.Id), PlanetOf(bodies, b.Id) };
                        foreach (bool aerobraking in new[] { false, true })
                        {
                            Route route = RouteFinder.Find(graph, new NodeId(a.Id, NodeKind.Low), new NodeId(b.Id, NodeKind.Low),
                                new RouteOptions { Aerobraking = aerobraking, ReturnTrip = true });
                            if (route == null)
                            {
                                continue;
                            }
                            routes++;
                            foreach (Step s in route.Steps)
                            {
                                if (s.BodyId != rootId && !allowed.Contains(PlanetOf(bodies, s.BodyId)))
                                {
                                    detours++;
                                    firstDetour = firstDetour ?? a.Id + " → " + b.Id + (aerobraking ? " с аэро" : "")
                                        + " через " + s.BodyId;
                                    break;
                                }
                            }
                        }
                    }
                }
                Expect(packId + ": маршрутов " + routes + ", с третьей планетой"
                    + (firstDetour != null ? " (например " + firstDetour + ")" : ""), detours, 0.0);
            }

            var stock = new FixtureBodySet((JArray)vectors["bodies"]["stock"], "kerbin");
            Graph stockGraph = GraphBuilder.Build(stock,
                new FixtureDeltaVSource((JArray)vectors["graphs"]["stock"]["edges"]));
            ExpectSteps("Кербин → Дрес с аэроторможением: через межпланетное пространство",
                RouteFinder.Find(stockGraph, ParseNode("kerbin:low"), ParseNode("dres:low"),
                    new RouteOptions { Aerobraking = true, ReturnTrip = false }),
                "Ejection kerbin 950", "Transfer dres 610", "PlaneChange dres 0-1010", "Capture dres 1290");
            Console.WriteLine();
        }

        /// <summary>Планета, в чьей системе тело: сама планета или родитель спутника.</summary>
        private static string PlanetOf(IBodySet bodies, string id)
        {
            IBodyData body = bodies.ById(id);
            while (body != null && body.ParentId != null && body.ParentId != bodies.Root.Id)
            {
                body = bodies.ById(body.ParentId);
            }
            return body != null ? body.Id : id;
        }

        private static Step FirstOf(Route route, ManeuverKind kind)
        {
            return route.Steps.First(s => s.Kind == kind);
        }

        private static string Shape(Route route)
        {
            var parts = new List<string>();
            foreach (Step s in route.Steps)
            {
                parts.Add(s.Kind + ":" + s.BodyId);
            }
            return string.Join("|", parts);
        }

        /// <summary>Карта без прямых рёбер между планетами: остаётся только путь через межпланетное пространство.</summary>
        private sealed class NoDirectPlanetEdges : IDeltaVSource
        {
            private readonly IDeltaVSource _inner;
            private readonly string _rootId;

            public NoDirectPlanetEdges(IDeltaVSource inner, string rootId)
            {
                _inner = inner;
                _rootId = rootId;
            }

            public double? GroundToLow(IBodyData body) { return _inner.GroundToLow(body); }
            public double? LowToElliptical(IBodyData body) { return _inner.LowToElliptical(body); }
            public double? EllipticalToIntercept(IBodyData body) { return _inner.EllipticalToIntercept(body); }
            public double? LowToIntercept(IBodyData body) { return _inner.LowToIntercept(body); }
            public double? ToSynchronous(IBodyData body) { return _inner.ToSynchronous(body); }
            public double? InterceptToParentLow(IBodyData moon) { return _inner.InterceptToParentLow(moon); }
            public double? InterceptToParentElliptical(IBodyData moon) { return _inner.InterceptToParentElliptical(moon); }
            public double? ToTransferHub(IBodyData planet) { return _inner.ToTransferHub(planet); }
            public double PlaneChange(IBodyData body) { return _inner.PlaneChange(body); }

            public SiblingTransfer SiblingTransfer(IBodyData a, IBodyData b)
            {
                return a.ParentId == _rootId ? null : _inner.SiblingTransfer(a, b);
            }
        }

        /// <summary>Тела оснастки как тела поиска окон: родитель и полуось - порядок строк идёт по ней.</summary>
        private static Dictionary<string, LaunchBody> LaunchSystem(FixtureBodySet bodies)
        {
            var system = new Dictionary<string, LaunchBody>();
            foreach (IBodyData body in bodies.Bodies)
            {
                system[body.Id] = new LaunchBody
                {
                    Id = body.Id, ParentId = body.ParentId,
                    Orbit = body.ParentId == null ? null : new KeplerOrbit { SemiMajorAxis = body.SemiMajorAxis },
                };
            }
            return system;
        }

        /// <summary>Маршрут строки по окну; <c>null</c> - цены по нему нет.</summary>
        private static Route Priced(Graph graph, Dictionary<string, LaunchBody> system, string origin, string target,
            LaunchWindow window)
        {
            return TransferWindows.ByWindow(TransferWindows.ChainRoute(graph, origin, target), graph,
                TransferRoute.Resolve(system, origin, target), window);
        }

        /// <summary>
        /// Строка есть в списке «откуда», и её цена - как ожидалось. Выбор между
        /// маршрутом и ценой окна - тот же, что у вкладки.
        /// </summary>
        private static void ExpectRow(string what, Graph graph, Dictionary<string, LaunchBody> system,
            string origin, string target, LaunchWindow window, double expected)
        {
            if (!TransferRoute.ListTargets(system, origin).Contains(target))
            {
                Fail(what + ": строки нет в списке");
                return;
            }

            TransferRoute pair = TransferRoute.Resolve(system, origin, target);
            double cost;
            if (TransferWindows.NeedsChain(pair, origin, target))
            {
                Route priced = Priced(graph, system, origin, target, window);
                cost = priced != null ? priced.TotalMin : double.NaN;
            }
            else
            {
                cost = window.Cost;
            }
            Expect(what, cost, expected);
        }

        /// <summary>Шаги маршрута строками «Вид тело цена», «0-10» - диапазон, «aero» - аэроторможение.</summary>
        private static void ExpectSteps(string what, Route route, params string[] expected)
        {
            if (route == null)
            {
                Fail(what + ": маршрута нет");
                return;
            }

            var actual = new List<string>();
            foreach (Step s in route.Steps)
            {
                string dv = s.Aerobraked
                    ? "aero " + Math.Round(s.DvBeforeAerobraking)
                    : s.DvMax > s.Dv
                        ? Math.Round(s.Dv) + "-" + Math.Round(s.DvMax)
                        : Math.Round(s.Dv).ToString(System.Globalization.CultureInfo.InvariantCulture);
                actual.Add(s.Kind + " " + s.BodyId + " " + dv);
            }

            string got = string.Join(" | ", actual);
            string want = string.Join(" | ", expected);
            if (got == want)
            {
                Pass(what);
            }
            else
            {
                Fail(what + ": ожидалось " + want + ", получено " + got);
            }
        }

        private static void Expect(string what, double actual, double expected)
        {
            if (Math.Abs(actual - expected) < 0.5)
            {
                Pass(what);
            }
            else
            {
                Fail(string.Format("{0}: ожидалось {1}, получено {2}", what, expected, actual));
            }
        }

        private static void Pass(string what)
        {
            _passed++;
            Console.WriteLine("  ✓ " + what);
        }

        private static void Fail(string what)
        {
            _failed++;
            Console.WriteLine("  ✗ " + what);
        }

        private static void Pending(string what)
        {
            _pending++;
            Console.WriteLine("  … " + what);
        }
    }
}
