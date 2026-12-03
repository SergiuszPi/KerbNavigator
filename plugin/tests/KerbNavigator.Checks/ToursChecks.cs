using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Tours;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Проверки правила «туристы только рядом с домом». Тела - свои, с
    /// центральным телом в поле: как у игры, звезда ссылается сама на себя.
    /// </summary>
    internal static class ToursChecks
    {
        private sealed class Body
        {
            public readonly string Name;
            public Body Parent;

            public Body(string name, Body parent)
            {
                Name = name;
                Parent = parent;
            }

            public override string ToString()
            {
                return Name;
            }
        }

        private static readonly Func<Body, Body> Up = b => b.Parent;

        private static int _passed;
        private static int _failed;

        public static int Run()
        {
            Console.WriteLine("Проверки KerbNavigator.Domain.Tours");
            Console.WriteLine(new string('=', 70));

            CheckHomeSystem();
            CheckAbove();
            CheckTours();

            Console.WriteLine(new string('=', 70));
            Console.WriteLine(string.Format("Зелёных: {0}, красных: {1}", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }

        // Стоковая система в нужной части и выдуманный спутник Муны.
        private static readonly Body Sun = Star("Sun");
        private static readonly Body Kerbin = new Body("Kerbin", Sun);
        private static readonly Body Mun = new Body("Mun", Kerbin);
        private static readonly Body Minmus = new Body("Minmus", Kerbin);
        private static readonly Body Pebble = new Body("Pebble", Mun);
        private static readonly Body Duna = new Body("Duna", Sun);
        private static readonly Body Ike = new Body("Ike", Duna);
        private static readonly Body Moho = new Body("Moho", Sun);

        private static Body Star(string name)
        {
            var star = new Body(name, null);
            star.Parent = star;
            return star;
        }

        /// <summary>Посадка, полёт в атмосфере, суборбита - не пролёт и не орбита.</summary>
        private static TourTarget<Body> Visit(Body body)
        {
            return new TourTarget<Body>(body, false);
        }

        /// <summary>Пролёт или орбита.</summary>
        private static TourTarget<Body> Pass(Body body)
        {
            return new TourTarget<Body>(body, true);
        }

        private static void CheckHomeSystem()
        {
            Console.WriteLine("Система родной планеты:");
            True("сама родная планета", HomeTours.InHomeSystem(Kerbin, Kerbin, Up));
            True("Муна и Минмус", HomeTours.InHomeSystem(Mun, Kerbin, Up)
                                  && HomeTours.InHomeSystem(Minmus, Kerbin, Up));
            True("спутник спутника - тоже дома", HomeTours.InHomeSystem(Pebble, Kerbin, Up));
            True("Дюна не дома", !HomeTours.InHomeSystem(Duna, Kerbin, Up));
            True("Айк не дома: он спутник Дюны, а не Кербина", !HomeTours.InHomeSystem(Ike, Kerbin, Up));
            True("звезда не дома, и цепочка на ней кончается", !HomeTours.InHomeSystem(Sun, Kerbin, Up));
            True("тело без данных не дома", !HomeTours.InHomeSystem(null, Kerbin, Up));

            // Родная планета - спутник газового гиганта: дом - она и её
            // спутники, а сам гигант - уже чужая система.
            Body giant = new Body("Giant", Sun);
            Body home = new Body("Home", giant);
            Body moon = new Body("HomeMoon", home);
            True("родная планета-спутник: её спутник дома", HomeTours.InHomeSystem(moon, home, Up));
            True("родная планета-спутник: гигант не дома", !HomeTours.InHomeSystem(giant, home, Up));

            // Сломанный планетный пак: два тела ссылаются друг на друга.
            // Ответ «не дома», а главное - ответ есть, а не вечный цикл.
            Body a = new Body("A", null);
            Body b = new Body("B", a);
            a.Parent = b;
            True("петля центральных тел кончается ответом «не дома»", !HomeTours.InHomeSystem(a, Kerbin, Up));
        }

        private static void CheckAbove()
        {
            Console.WriteLine("Тело над родной планетой:");
            True("над Кербином - Кербол", ReferenceEquals(HomeTours.Above(Kerbin, Up), Sun));
            True("над звездой - никого: она сама себе центр", HomeTours.Above(Sun, Up) == null);

            Body giant = new Body("Giant", Sun);
            Body home = new Body("Home", giant);
            True("над планетой-спутником - гигант, а не звезда", ReferenceEquals(HomeTours.Above(home, Up), giant));

            True("Кербол - рядом: в тур его брать можно", HomeTours.Near(Sun, Kerbin, Up));
            True("Минмус - рядом", HomeTours.Near(Minmus, Kerbin, Up));
            True("Дюна - не рядом", !HomeTours.Near(Duna, Kerbin, Up));
            True("Айк - не рядом", !HomeTours.Near(Ike, Kerbin, Up));
        }

        private static void CheckTours()
        {
            Console.WriteLine("Туры:");
            True("посадка на Муну, орбита Минмуса, суборбита Кербина - годится",
                HomeTours.Fits(new[] { Visit(Mun), Pass(Minmus), Visit(Kerbin) }, Kerbin, Up));

            // Тот самый тур из первой просьбы 2026-10-30.
            True("Минмус, Айк и Мохо - снять",
                !HomeTours.Fits(new[] { Pass(Minmus), Pass(Ike), Pass(Moho) }, Kerbin, Up));
            True("одна дальняя цель среди домашних - снять",
                !HomeTours.Fits(new[] { Visit(Mun), Pass(Minmus), Pass(Duna) }, Kerbin, Up));

            // Вторая просьба: выйти из сферы влияния Кербина и вернуться.
            True("пролёт или орбита Кербола - годится: это выход из сферы влияния",
                HomeTours.Fits(new[] { Pass(Sun), Visit(Mun) }, Kerbin, Up));
            True("у Кербола не пролёт и не орбита - снять",
                !HomeTours.Fits(new[] { Visit(Sun) }, Kerbin, Up));
            True("пролёт Дюны - снять: это перелёт, а не выход из сферы",
                !HomeTours.Fits(new[] { Pass(Duna) }, Kerbin, Up));

            Body giant = new Body("Giant", Sun);
            Body home = new Body("Home", giant);
            True("дом - спутник гиганта: орбита гиганта годится, полёт в его атмосфере - нет",
                HomeTours.Fits(new[] { Pass(giant) }, home, Up)
                && !HomeTours.Fits(new[] { Visit(giant) }, home, Up));
            True("дом - спутник гиганта: звезда уже не рядом",
                !HomeTours.Fits(new[] { Pass(Sun) }, home, Up));

            True("без целей (перегрузки над Кербином) - годится",
                HomeTours.Fits(new List<TourTarget<Body>>(), Kerbin, Up));
        }

        private static void True(string title, bool condition)
        {
            Report(title, condition, "условие не выполнено");
        }

        private static void Report(string title, bool ok, string detail)
        {
            if (ok)
            {
                _passed++;
                Console.WriteLine("  ✓ " + title);
            }
            else
            {
                _failed++;
                Console.WriteLine("  ✗ " + title + ": " + detail);
            }
        }
    }
}
