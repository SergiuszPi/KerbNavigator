using System;
using System.Globalization;
using KerbNavigator.Domain.Launch;
using KerbNavigator.Domain.Maneuvers;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Форма «Переход к другой планете» у спутника (2026-11-04, снимок автора). Айк → Кербин, узел построен
    /// на 459 м/с, а в форме - окно с низкой орбиты Дюны, «Всего 1 707», и «старт с тела Айк добавит выход с его
    /// орбиты». Числа узла - со снимка, торможение 1 058 - строка окна там же; остальные выбраны так, чтобы
    /// чужой план от узла отличался.
    /// </summary>
    internal static partial class ManeuverChecks
    {
        private const double FormNow = 1000.0;
        private const double FormBurn = 5000.0;
        private const double FormSecond = 9000.0;
        private const double FormArrival = 90000.0;
        private static readonly Guid FormVessel = Guid.NewGuid();

        private static void CheckMoonForm()
        {
            Console.WriteLine("Форма у спутника:");
            CheckMoonFormAuthor();
            CheckMoonFormFresh();
            CheckMoonFormPlaced();
            CheckMoonFormOne();
            CheckMoonFormTwo();
            CheckMoonFormForgotten();
            CheckMoonFormOthers();
            CheckMoonCheaper();
        }

        private static MoonDeparturePlan FormPlanOne()
        {
            return new MoonDeparturePlan
            {
                BurnTime = FormBurn, DeltaV = new Vec3(459.0, 0.0, 0.0), CaptureDv = 1058.0, Arrival = FormArrival,
            };
        }

        private static MoonDeparturePlan FormPlanTwo()
        {
            return new MoonDeparturePlan
            {
                TwoNodes = true, BurnTime = FormBurn, DeltaV = new Vec3(160.0, 0.0, 0.0), SecondDv = 1043.0,
                SecondTime = FormSecond, SecondAround = FormSecond - 100.0, CaptureDv = 1000.0, Arrival = FormArrival,
            };
        }

        /// <summary>Другой план от той же орбиты: посчитанный заново, с другим моментом и импульсом.</summary>
        private static MoonDeparturePlan FormFresh()
        {
            return new MoonDeparturePlan
            {
                BurnTime = FormBurn + 777.0, DeltaV = new Vec3(470.0, 0.0, 0.0), CaptureDv = 1060.0, Arrival = FormArrival,
            };
        }

        private static MoonFormFacts FormFacts(MoonDeparturePlan placed, string blocker, bool stands)
        {
            return new MoonFormFacts
            {
                Blocker = blocker, AtMoon = true, Vessel = FormVessel, Body = "ike", Route = "duna>kerbin", Planet = "duna",
                WindowReady = true, FromMoon = true, NodeStands = stands, Now = FormNow,
                Placement = placed == null
                    ? null
                    : new MoonPlacement { Plan = placed, Vessel = FormVessel, Route = "duna>kerbin", Moon = "ike" },
            };
        }

        /// <summary>Аппарат вышел из сферы спутника: он вокруг планеты, «Откуда» пошло за ним.</summary>
        private static MoonFormFacts FormAtPlanet(MoonDeparturePlan placed, string blocker, double now)
        {
            MoonFormFacts facts = FormFacts(placed, blocker, false);
            facts.AtMoon = false;
            facts.Body = "duna";
            facts.FromMoon = false;
            facts.Now = now;
            return facts;
        }

        private static MoonFormView FormView(MoonFormFacts facts)
        {
            return MoonForm.View(facts, FormFresh(), EjectionTrouble.None);
        }

        /// <summary>Импульс первого узла плана; плана нет - <c>NaN</c>, и строка красная, а не исключение на весь раздел.</summary>
        private static double FormDv(MoonFormView view)
        {
            return view.Plan != null ? view.Plan.DeltaV.Length : double.NaN;
        }

        private static void FormSame(string title, MoonFormView view, MoonFormPhase phase, string blocker, string note)
        {
            Same(title + ": что на форме", view.Phase, phase);
            Same("  почему кнопка бледна", view.Blocker, blocker);
            Same("  пометка", view.Note, note);
        }

        /// <summary>
        /// Снимок автора. На старом коде здесь окно и <c>ejectNote</c>: <c>Blocker</c> вернул <c>buildNodes</c>, план
        /// не считался. Числа - самого узла, заново не считаются, и план от другой орбиты их не подменит.
        /// </summary>
        private static void CheckMoonFormAuthor()
        {
            MoonDeparturePlan placed = FormPlanOne();
            MoonFormFacts facts = FormFacts(placed, MoonForm.BuildNodes, true);
            MoonFormView view = FormView(facts);

            FormSame("Айк → Кербин, узел 459 м/с стоит", view, MoonFormPhase.Placed, MoonForm.BuildNodes, MoonForm.NoteOne);
            True("  заново не считается", MoonForm.PhaseOf(facts) != MoonFormPhase.Fresh);
            True("  числа построенного узла, а не посчитанные заново", ReferenceEquals(view.Plan, placed));
            True("  строки «Со спутника» и «Узел через»", view.Lines && view.NodeIn);
            Near("  «Со спутника»: 459, как в надписи «Узел построен»", FormDv(view), 459.0, 1e-9);
            Near("  «Всего со спутника»: 459 + 1 058, а не 1 707 окна", view.Plan != null ? view.Plan.Total : double.NaN, 1517.0, 1e-9);
            Near("  «Узел через»: тот же момент", view.Plan != null ? view.Plan.BurnTime : double.NaN, FormBurn, 1e-9);
        }

        /// <summary>Узлов нет или они чужие: план от настоящей орбиты, то, что поставит кнопка.</summary>
        private static void CheckMoonFormFresh()
        {
            MoonFormFacts facts = FormFacts(null, null, false);
            MoonFormView view = FormView(facts);
            FormSame("Узлов нет", view, MoonFormPhase.Fresh, null, MoonForm.NoteOne);
            True("  пора посчитать план", MoonForm.PhaseOf(facts) == MoonFormPhase.Fresh);
            True("  числа нового плана", view.Lines && view.NodeIn && Math.Abs(FormDv(view) - 470.0) < 1e-9);

            view = MoonForm.View(FormFacts(null, null, false), new MoonDeparturePlan { TwoNodes = true, BurnTime = FormBurn }, EjectionTrouble.None);
            Same("Два узла: их пометка", view.Note, MoonForm.NoteTwo);

            // После перезапуска игры поставленного плана нет, а узел стоит: снова было бы окно и «добавит выход».
            facts = FormFacts(null, MoonForm.BuildNodes, false);
            view = FormView(facts);
            FormSame("Чужой узел или перезапуск игры", view, MoonFormPhase.Fresh, MoonForm.BuildNodes, MoonForm.NoteOne);
            True("  то, что кнопка поставит, когда узлы удалят", view.Lines && Math.Abs(FormDv(view) - 470.0) < 1e-9);

            view = MoonForm.View(FormFacts(null, null, false), null, EjectionTrouble.Plane);
            FormSame("Плана нет: с этой орбиты не выйти", view, MoonFormPhase.None, MoonForm.BuildPlane, MoonForm.NoteEject);
            view = MoonForm.View(FormFacts(null, null, false), null, EjectionTrouble.None);
            FormSame("Плана нет: не сошлось", view, MoonFormPhase.None, MoonForm.BuildFailed, MoonForm.NoteEject);
            view = MoonForm.View(FormFacts(null, MoonForm.BuildNodes, false), null, EjectionTrouble.Plane);
            FormSame("Плана нет и узел стоит: сначала узлы", view, MoonFormPhase.None, MoonForm.BuildNodes, MoonForm.NoteEject);
            True("  строк плана нет", !view.Lines && view.Plan == null);

            facts = FormFacts(null, null, false);
            facts.WindowReady = false;
            view = FormView(facts);
            FormSame("Окно ещё считается", view, MoonFormPhase.None, MoonForm.BuildWait, MoonForm.NoteEject);
        }

        /// <summary>Узел стоит при любой орбите: идёт разгон, пропущен, окно закрылось. Сам он ещё тот же.</summary>
        private static void CheckMoonFormPlaced()
        {
            MoonDeparturePlan placed = FormPlanTwo();
            MoonFormView view = FormView(FormFacts(placed, MoonForm.BuildNodes, true));
            FormSame("Первый из двух стоит", view, MoonFormPhase.Placed, MoonForm.BuildNodes, MoonForm.NoteTwo);
            True("  числа построенного", ReferenceEquals(view.Plan, placed) && view.Lines && view.NodeIn);

            placed = FormPlanOne();
            view = FormView(FormFacts(placed, MoonForm.BuildLeaving, true));
            FormSame("Разгон идёт, орбита уже незамкнута", view, MoonFormPhase.Placed, MoonForm.BuildNodes, MoonForm.NoteOne);
            True("  числа построенного", ReferenceEquals(view.Plan, placed) && view.Lines);

            MoonFormFacts facts = FormFacts(placed, MoonForm.BuildNodes, true);
            facts.Now = FormBurn + 1.0;
            view = FormView(facts);
            FormSame("Момент прошёл, узел ещё стоит", view, MoonFormPhase.Placed, MoonForm.BuildNodes, MoonForm.NoteOne);
            True("  «Узел через» больше нет, остальные строки есть", view.Lines && !view.NodeIn);

            facts = FormFacts(placed, MoonForm.BuildNodes, true);
            facts.WindowReady = false;
            view = FormView(facts);
            Same("Окно закрылось: кнопка ждёт окно", view.Blocker, MoonForm.BuildWait);
            True("  узел показан, ему окно не нужно", view.Phase == MoonFormPhase.Placed && ReferenceEquals(view.Plan, placed));
        }

        /// <summary>
        /// Один узел от постройки до конца. На старом коде после него «когда выйдет, нажмите ещё раз», хотя
        /// второго узла нет и кнопка за сферой будет бледна.
        /// </summary>
        private static void CheckMoonFormOne()
        {
            MoonDeparturePlan placed = FormPlanOne();
            MoonFormFacts facts = FormFacts(placed, MoonForm.BuildLeaving, false);
            MoonFormView view = FormView(facts);
            FormSame("Один узел выполнен, аппарат в сфере", view, MoonFormPhase.OneDone, MoonForm.BuildLeavingOne, MoonForm.NoteEject);
            True("  строк выполненного плана нет", !view.Lines && view.Plan == null);
            True("  план ещё нужен: иначе не отличить от неизвестной орбиты", !view.Forget);

            view = FormView(FormAtPlanet(placed, MoonForm.BuildOrbit, FormBurn + 100.0));
            FormSame("Вышел из сферы", view, MoonFormPhase.None, MoonForm.BuildOrbit, null);
            True("  план забыт, строк нет", view.Forget && !view.Lines && view.Plan == null);

            view = FormView(FormFacts(null, MoonForm.BuildLeaving, false));
            FormSame("Незамкнутая орбита, плана нет: ничего не обещать", view, MoonFormPhase.None, MoonForm.BuildOrbit, MoonForm.NoteEject);
        }

        /// <summary>Два узла от постройки до второго.</summary>
        private static void CheckMoonFormTwo()
        {
            MoonDeparturePlan placed = FormPlanTwo();
            MoonFormView view = FormView(FormFacts(placed, MoonForm.BuildLeaving, false));
            FormSame("Первый выполнен, аппарат в сфере", view, MoonFormPhase.FirstDone, MoonForm.BuildLeaving, MoonForm.NoteTwo);
            True("  план ещё в силе: узлы и всего, срока первого нет", ReferenceEquals(view.Plan, placed) && view.Lines && !view.NodeIn);
            True("  не забыт", !view.Forget);

            view = FormView(FormAtPlanet(placed, null, FormBurn + 100.0));
            FormSame("Вышел из сферы", view, MoonFormPhase.Second, null, MoonForm.NoteSecond);
            True("  кнопке - этот план, строк спутника нет", ReferenceEquals(view.Plan, placed) && !view.Lines && !view.Forget);

            MoonFormFacts facts = FormAtPlanet(placed, null, FormBurn + 100.0);
            facts.FromMoon = true;
            view = FormView(facts);
            FormSame("  «Откуда» вернули на спутник: пометка та же, «выход с орбиты» позади", view, MoonFormPhase.Second, null, MoonForm.NoteSecond);

            view = FormView(FormAtPlanet(placed, null, FormSecond + 1.0));
            FormSame("Перицентр пройден: срока в пометке нет, кнопка от плана", view, MoonFormPhase.Second, null, null);
            True("  не забыт", !view.Forget && ReferenceEquals(view.Plan, placed));

            view = FormView(FormAtPlanet(placed, MoonForm.BuildNodes, FormSecond - 100.0));
            FormSame("Узел на планете стоит: пометки нет", view, MoonFormPhase.Second, MoonForm.BuildNodes, null);
        }

        /// <summary>Старый план нигде не остаётся.</summary>
        private static void CheckMoonFormForgotten()
        {
            foreach (MoonDeparturePlan placed in new[] { FormPlanOne(), FormPlanTwo() })
            {
                string name = placed.TwoNodes ? "два узла: " : "один узел: ";

                MoonFormFacts facts = FormFacts(placed, null, false);
                MoonFormView view = FormView(facts);
                FormSame(name + "узлы удалены", view, MoonFormPhase.Fresh, null, MoonForm.NoteOne);
                True("  забыт, числа заново", view.Forget && !ReferenceEquals(view.Plan, placed)
                    && Math.Abs(FormDv(view) - 470.0) < 1e-9);
                True("  пора посчитать новый", MoonForm.PhaseOf(facts) == MoonFormPhase.Fresh);

                view = FormView(FormFacts(placed, MoonForm.BuildNodes, false));
                True(name + "узел поправлен руками: забыт, а узел теперь чужой", view.Forget && view.Phase == MoonFormPhase.Fresh
                    && !ReferenceEquals(view.Plan, placed) && view.Blocker == MoonForm.BuildNodes);

                view = FormView(FormFacts(placed, MoonForm.BuildOrbit, false));
                FormSame(name + "сел или падает, узла нет", view, MoonFormPhase.None, MoonForm.BuildOrbit, MoonForm.NoteEject);
                True("  забыт, строк нет", view.Forget && !view.Lines);

                facts = FormFacts(placed, null, false);
                facts.Body = "gilly";
                view = FormView(facts);
                True(name + "другой спутник: забыт, план от него", view.Forget && view.Phase == MoonFormPhase.Fresh
                    && !ReferenceEquals(view.Plan, placed));

                facts = FormAtPlanet(placed, "buildBody", FormBurn + 100.0);
                facts.Body = "sun";
                view = FormView(facts);
                FormSame(name + "вне системы планеты", view, MoonFormPhase.None, "buildBody", null);
                True("  забыт", view.Forget);

                view = FormView(FormAtPlanet(placed, null, FormArrival));
                True(name + "прибытие плана прошло: забыт, кнопка от окна", view.Forget && view.Phase == MoonFormPhase.None
                    && view.Blocker == null && view.Note == null);

                view = FormView(FormAtPlanet(placed, null, FormBurn - 1.0));
                True(name + "вышел из сферы раньше момента плана: улетел без него", view.Forget && view.Phase == MoonFormPhase.None
                    && view.Note == null);
            }
        }

        /// <summary>Другой аппарат, другой перелёт и то, что к спутнику не относится.</summary>
        private static void CheckMoonFormOthers()
        {
            MoonDeparturePlan placed = FormPlanOne();

            MoonFormFacts facts = FormFacts(placed, MoonForm.BuildNodes, false);
            facts.Vessel = Guid.NewGuid();
            MoonFormView view = FormView(facts);
            True("Другой аппарат: план не его", !ReferenceEquals(view.Plan, placed) && view.Phase == MoonFormPhase.Fresh);
            True("  но не забыт: вернутся, а узел стоит", !view.Forget);

            facts = FormFacts(placed, null, false);
            facts.Route = "duna>eve";
            view = FormView(facts);
            True("Другая цель: план не её", !ReferenceEquals(view.Plan, placed) && view.Phase == MoonFormPhase.Fresh);
            True("  но не забыт", !view.Forget);

            facts = FormAtPlanet(null, null, FormNow);
            view = FormView(facts);
            FormSame("С планеты, спутник ни при чём", view, MoonFormPhase.None, null, null);
            True("  пересчитывать нечего", MoonForm.PhaseOf(facts) == MoonFormPhase.None);

            facts = FormAtPlanet(null, null, FormNow);
            facts.FromMoon = true;
            FormSame("С планеты, а «Откуда» - спутник", FormView(facts), MoonFormPhase.None, null, MoonForm.NoteEject);

            facts = FormAtPlanet(null, "buildBody", FormNow);
            facts.Body = "kerbin";
            facts.FromMoon = true;
            FormSame("Аппарат у чужого тела", FormView(facts), MoonFormPhase.None, "buildBody", MoonForm.NoteEject);

            facts = FormFacts(null, null, false);
            facts.FromMoon = false;
            FormSame("Спутник, «Откуда» - планета: план тот же", FormView(facts), MoonFormPhase.Fresh, null, MoonForm.NoteOne);
            facts = FormFacts(FormPlanOne(), MoonForm.BuildLeaving, false);
            facts.FromMoon = false;
            FormSame("  и после единственного узла окно не про спутник", FormView(facts), MoonFormPhase.OneDone, MoonForm.BuildLeavingOne, null);
        }

        /// <summary>
        /// Почему <c>ejectNote</c> больше не говорит «добавит выход с его орбиты»: со всех спутников стока
        /// к планетам план дешевле окна с низкой орбиты, а не дороже: от 142 м/с (Айк → Мохо) до 2 283 (Пол → Илу).
        /// Спутник уже высоко в поле планеты, и глубокого разгона с низкой орбиты ему не нужно.
        /// </summary>
        private static void CheckMoonCheaper()
        {
            int total = 0, cheaper = 0;
            double least = double.MaxValue, most = 0.0;
            string leastName = null, mostName = null, dearer = null;
            foreach (StockBody moon in Stock.Values)
            {
                if (moon.Parent == null)
                {
                    continue;
                }
                foreach (StockBody target in Stock.Values)
                {
                    if (target.Parent != null || target == moon.Parent)
                    {
                        continue;
                    }
                    string name = moon.Id + " → " + target.Id;
                    MoonDeparturePlan plan = PlanFor(moon, target, MoonLegFor(moon, target, 0.0, 0.0));
                    if (plan == null)
                    {
                        dearer = dearer ?? name + " (нет плана)";
                        continue;
                    }
                    total++;
                    double saving = StockWindows[moon.Parent.Id + ">" + target.Id].Cost - plan.Total;
                    if (saving > 0.0)
                    {
                        cheaper++;
                    }
                    else
                    {
                        dearer = dearer ?? name;
                    }
                    if (saving < least)
                    {
                        least = saving;
                        leastName = name;
                    }
                    if (saving > most)
                    {
                        most = saving;
                        mostName = name;
                    }
                }
            }
            Near("Планов со всех спутников стока ко всем планетам", total, 54.0, 0.5);
            True(string.Format(CultureInfo.InvariantCulture,
                    "  все дешевле окна с низкой орбиты: меньше всего на {0:0} ({1}), больше всего на {2:0} ({3}){4}",
                    least, leastName, most, mostName, dearer != null ? "; не так у " + dearer : ""),
                cheaper == total && total == 54);
        }
    }
}
