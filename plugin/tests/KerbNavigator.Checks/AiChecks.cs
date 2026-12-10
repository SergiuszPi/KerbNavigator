using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using KerbNavigator.Domain.Ai;
using KerbNavigator.Domain.Atlas;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки текста для ИИ-чата. Числа выдуманы: проверяется, что в текст попадает переданное, лишних разделов нет,
    /// а запятая русской локали в числа не пролезает.
    /// </summary>
    internal static class AiChecks
    {
        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Ai");
            Console.WriteLine(new string('=', 70));

            CultureInfo was = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            try
            {
                CheckQuestionOnly();
                CheckFull();
                CheckLanguages();
                CheckOwnCopy();
                CheckEndpoint();
                CheckRequest();
                CheckReply();
                CheckSettings();
                CheckChunks();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = was;
            }

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        private static void CheckQuestionOnly()
        {
            string text = AiPrompt.Build(new AiContext { Question = "  долечу ли до Дюны?  ", Language = AtlasLang.Russian });
            Has(text, "Вопрос: долечу ли до Дюны?\n", "вопрос без лишних пробелов");
            Has(text, "Отвечай по-русски.", "язык ответа");
            Lacks(text, "Корабль:", "без корабля раздела корабля нет");
            Lacks(text, "Маршрут ", "без маршрута раздела маршрута нет");
            Lacks(text, "пусковое окно", "без окна раздела окна нет");

            string empty = AiPrompt.Build(new AiContext());
            Has(empty, "(write your question here)", "пустой вопрос - место под него");
            Has(empty, "Answer in English.", "язык по умолчанию");
        }

        private static void CheckFull()
        {
            var ship = new AiShip
            {
                Situation = AiSituation.Orbiting, Body = "Kerbin", Apoapsis = 82000, Periapsis = 80500, Mass = 18.4, Crew = 1,
                Parachutes = 2, SolarPanels = 4, Antennas = 1, ElectricCharge = 400,
            };
            ship.Stages.Add(new AiStage { Number = 2, DvVacuum = 2100.4, DvSeaLevel = 1800, ThrustVacuum = 215, ThrustSeaLevel = 168, StartMass = 18.4 });
            ship.Stages.Add(new AiStage { Number = 1, DvVacuum = 1450, DvSeaLevel = 900, ThrustVacuum = 60, ThrustSeaLevel = 15, StartMass = 6.25 });

            var route = new AiRoute { From = "Кербин", To = "Дюна", ToSurface = true, TotalMin = 2510, TotalMax = 2520, ReturnTripMin = 4000, ReturnTripMax = 4000, Aerobraking = true };
            route.Steps.Add(new AiStep { Maneuver = "Отлётный манёвр", Body = "Кербин", Dv = 1060, DvMax = 1070 });

            var c = new AiContext
            {
                Language = AtlasLang.Russian, Ship = ship, BodyName = "Duna", Route = route,
                Window = new AiWindow { From = "Kerbin", To = "Duna", Wait = "47 d", FlightTime = "301 d", DepartureDv = 1062, ArrivalDv = 640 },
            };
            c.BodyFacts.Add("Radius: 320 km");

            string text = AiPrompt.Build(c);
            Has(text, "- на орбите (Kerbin)", "где корабль");
            Has(text, "апоцентр 82.0 км, перицентр 80.5 км", "орбита с точкой, а не запятой");
            Has(text, "масса 18.40 т", "масса с точкой");
            Has(text, "ступень 2: Δv 2100 м/с в вакууме, 1800 м/с на уровне моря; тяга 215 / 168 кН", "ступень");
            Has(text, "всего Δv 3550 м/с в вакууме", "сумма по ступеням: 2100.4 + 1450");
            Has(text, "Тело: Duna\n- Radius: 320 km", "тело и факты");
            Has(text, "Отлётный манёвр (Кербин): 1060 - 1070 м/с", "шаг с вилкой");
            Has(text, "всего туда и обратно: 4000 м/с", "равные границы - одно число");
            Has(text, "отлёт через 47 d, время в пути 301 d", "окно");

            ship.Stages.Clear();
            Has(AiPrompt.Build(c), "- Δv: игра не посчитала", "игра ещё не посчитала Δv");
        }

        /// <summary>У каждой строки десять языков и те же подстановки, что в английской: иначе упадёт только в игре.</summary>
        private static void CheckLanguages()
        {
            Has(AiPrompt.Build(new AiContext()), "(write your question here)", "английский по умолчанию");
            foreach (var pair in AiPrompt.Texts)
            {
                bool ok = pair.Value.Length == 10;
                for (int i = 0; ok && i < pair.Value.Length; i++)
                {
                    ok = pair.Value[i].Length > 0;
                    for (int n = 0; ok && n < 6; n++)
                    {
                        string slot = "{" + n + "}";
                        ok = pair.Value[i].Contains(slot) == pair.Value[0].Contains(slot);
                    }
                }
                Check(ok, "десять языков и подстановки: " + pair.Key);
            }
        }

        /// <summary>При закрытии панели стирается только свой текст в буфере обмена.</summary>
        private static void CheckOwnCopy()
        {
            Check(AiPrompt.IsOwnCopy("a\nb\n", "a\nb\n"), "свой текст стирается");
            Check(AiPrompt.IsOwnCopy("a\r\nb\r\n", "a\nb\n"), "переводы строк Windows - тот же текст");
            Check(!AiPrompt.IsOwnCopy("другое", "a\nb\n"), "скопированное игроком после не трогаем");
            Check(!AiPrompt.IsOwnCopy("другое", null), "не копировали - не трогаем");
        }

        private static void CheckEndpoint()
        {
            Same(AiService.Endpoint(" https://api.example.com "), "https://api.example.com/v1/chat/completions", "голый адрес - с /v1");
            Same(AiService.Endpoint("https://api.example.com/v1/"), "https://api.example.com/v1/chat/completions", "адрес с /v1");
            Same(AiService.Endpoint("https://example.com/api/v1/chat/completions"), "https://example.com/api/v1/chat/completions", "полный адрес не трогается");
            Same(AiService.Endpoint("https://example.com:8443/openai"), "https://example.com:8443/openai/chat/completions", "порт и путь");
            Same(AiService.Endpoint("http://api.example.com/v1"), null, "по http ключ не отправляется");
            Same(AiService.Endpoint("api.example.com"), null, "без https не принимается");
            Same(AiService.Endpoint("https://api.example.com@evil.example/v1"), null, "имя в адресе - отказ");
            Same(AiService.Endpoint(""), null, "пусто");
        }

        private static void CheckRequest()
        {
            string body = AiService.Body("m\"1", "строка\nс \\ и \u0001", false);
            Same(body, "{\"model\":\"m\\\"1\",\"messages\":[{\"role\":\"user\",\"content\":\"строка\\nс \\\\ и \\u0001\"}],\"max_tokens\":4000}", "тело запроса с экранированием");
            Has(AiService.Body("m", "q", true), "\"max_completion_tokens\":4000", "новое имя потолка");
            Has(AiPrompt.Build(new AiContext { PlainAnswer = true }), "without markdown", "для окна - без разметки");
            Lacks(AiPrompt.Build(new AiContext()), "markdown", "в копии этой строки нет");
        }

        private static void CheckReply()
        {
            AiReply r = AiService.Read(200, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\" Да,\\r\\nхватит \\u0394v \"},\"finish_reason\":\"stop\"}],\"usage\":{\"total_tokens\":12}}", null);
            Check(r.Outcome == AiOutcome.Answer && !r.Cut, "обычный ответ");
            Same(r.Text, "Да,\nхватит Δv", "текст ответа без возвратов каретки и крайних пробелов");

            r = AiService.Read(200, "{\"choices\":[{\"message\":{\"content\":[{\"type\":\"text\",\"text\":\"a\"},{\"type\":\"text\",\"text\":\"b\"}]},\"finish_reason\":\"length\"}]}", null);
            Check(r.Outcome == AiOutcome.Answer && r.Cut && r.Text == "ab", "ответ кусками и оборванный");

            r = AiService.Read(200, "{\"choices\":[{\"message\":{\"content\":null},\"finish_reason\":\"length\"}]}", null);
            Check(r.Outcome == AiOutcome.TooLong, "весь потолок ушёл на размышления");
            Check(AiService.Read(200, "<html>", null).Outcome == AiOutcome.Unreadable, "не JSON");

            r = AiService.Read(401, "{\"error\":{\"message\":\"Incorrect API key: sk-secret\"}}", null);
            Check(r.Outcome == AiOutcome.BadKey, "ключ не принят");
            Same(AiService.Hide(r.Detail, "sk-secret"), "Incorrect API key: ***", "ключ из текста ошибки прячется");
            Check(AiService.Read(429, "{}", null).Outcome == AiOutcome.Limit, "лимит");
            Check(AiService.Read(404, "{\"detail\":\"no such model\"}", null).Detail == "no such model", "подробность из detail");
            Check(AiService.Read(502, "bad gateway", null).Outcome == AiOutcome.Server, "сбой сервиса");
            Check(AiService.Read(302, "", "Redirect limit exceeded").Outcome == AiOutcome.Redirect, "переадресация");
            Check(AiService.Read(0, null, "Request timeout").Outcome == AiOutcome.Timeout, "долгий ответ");
            Check(AiService.Read(0, null, "Cannot resolve destination host").Outcome == AiOutcome.Network, "нет сети");

            r = AiService.Read(400, "{\"error\":{\"message\":\"'max_tokens' is not supported. Use 'max_completion_tokens' instead.\"}}", null);
            Check(AiService.WantsCompletionTokens(r), "повтор с новым именем потолка");
            Check(!AiService.WantsCompletionTokens(AiService.Read(400, "{\"error\":\"bad\"}", null)), "другая ошибка не повторяется");
        }

        private static void CheckSettings()
        {
            var s = new AiSettings { Address = "https://api.example.com/v1", Model = "m=1", Key = "sk-secret", Agreed = true };
            Lacks(s.ToText(), "sk-secret", "без «запомнить» ключа в файле нет");
            AiSettings back = AiSettings.Parse(s.ToText());
            Check(back.Address == s.Address && back.Model == "m=1" && back.Agreed && back.Key.Length == 0, "адрес с // и согласие читаются назад");

            s.Remember = true;
            back = AiSettings.Parse(s.ToText().Replace("\n", "\r\n"));
            Check(back.Remember && back.Key == "sk-secret", "с «запомнить» ключ читается");
            Check(AiSettings.Parse("мусор").Address.Length == 0, "испорченный файл - пустые поля");
        }

        private static void CheckChunks()
        {
            List<string> chunks = AiService.Chunks("aaaa\nbbbb cccc dddddddddddd", 6);
            Same(string.Join("|", chunks), "aaaa|bbbb|cccc|dddddd|dddddd", "по строкам, пробелам и насильно");
            Check(AiService.Chunks(null, 6).Count == 0, "нет текста - нет кусков");
        }

        private static void Same(string got, string want, string what)
        {
            Check(got == want, what + ": " + got);
        }

        private static void Has(string text, string part, string what)
        {
            Check(text.Contains(part), what);
        }

        private static void Lacks(string text, string part, string what)
        {
            Check(!text.Contains(part), what);
        }

        private static void Check(bool ok, string what)
        {
            if (ok)
            {
                _passed++;
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + what);
            }
        }
    }
}
