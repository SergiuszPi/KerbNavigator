using System;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>Как лететь к другой планете - переключатель «Лететь» (2026-12-23).</summary>
    public enum TravelMode
    {
        /// <summary>Самый дешёвый перелёт, как было всегда.</summary>
        Economy = 0,

        /// <summary>Самый короткий за середину между экономным и всем остатком (<see cref="TravelBudget.Limit"/>).</summary>
        Fast = 1,

        /// <summary>Самый короткий за весь остаток.</summary>
        Full = 2,
    }

    /// <summary>Что вышло из выбранного режима.</summary>
    public enum TravelVerdict
    {
        /// <summary>Показан перелёт выбранного режима.</summary>
        Chosen,

        /// <summary>Быстрее заметно не долететь: показан экономный.</summary>
        NoFaster,

        /// <summary>Даже экономный дороже половины: долететь можно, на обратный путь не хватит.</summary>
        NoReturn,

        /// <summary>Даже экономный дороже всего остатка.</summary>
        TooFar,
    }

    /// <summary>
    /// Запас корабля и что из него можно отдать на перелёт. Остаток - запас без <see cref="Reserve"/> на коррекции, без
    /// взлёта и без посадки (правило автора, 2026-12-23): эти три вычета от режима не зависят, а режим делит остаток.
    /// <para>
    /// Запас держится, а не идёт за калькулятором игры: от него зависит предел цены, и каждый его шаг - новый поиск по
    /// всем планетам. Пока работает двигатель, не меняется вовсе, а потом - только если ушёл больше чем на
    /// <see cref="Worth"/>. Так же при взлёте и в пути. При взлёте корабль уже не на поверхности, но до орбиты не дошёл:
    /// вычесть весь взлёт - много, не вычитать - мало. В пути половина запаса уже отдана, и предел от остатка назвал бы
    /// другое торможение, чем то, к которому корабль летит.
    /// </para>
    /// </summary>
    public sealed class TravelBudget
    {
        /// <summary>
        /// Доля запаса на коррекции в пути, её назначил автор. Подписи и справка берут число отсюда
        /// (<see cref="ReservePercent"/>).
        /// </summary>
        public const double Reserve = 0.10;

        public const int ReservePercent = 10;

        /// <summary>
        /// Половина: у <see cref="TravelMode.Fast"/> - того, что остаётся сверх экономного; в дороге с возвратом - всего
        /// остатка на каждый конец.
        /// </summary>
        public const double FastShare = 0.5;

        /// <summary>Запас изменился меньше чем на эту долю - предел прежний.</summary>
        public const double Worth = 0.05;

        private string _ship;

        /// <summary>Запас корабля известен и не пуст.</summary>
        public bool Known { get; private set; }

        /// <summary>Запас, от которого сейчас считают, м/с.</summary>
        public double Stock { get; private set; }

        /// <summary>Тело, на поверхности которого стоит корабль: взлёт впереди. <c>null</c> - не на поверхности.</summary>
        public string Ground { get; private set; }

        /// <summary>
        /// Остаток после вычетов, м/с; <paramref name="surface"/> - взлёты и посадки. Меньше нуля - не хватает уже на них:
        /// недостача считается от этого же числа.
        /// </summary>
        public double Rest(double surface)
        {
            return Stock * (1.0 - Reserve) - surface;
        }

        /// <summary>
        /// Предел дороги туда, м/с. «Премиум» - середина между экономным <paramref name="price"/> и всем остатком
        /// (решено автором 2026-12-24): с половиной остатка, как было, на корабле с малым запасом оставались «Эконом» и
        /// «На все 100!» без «Премиума». Экономному предела нет, меряется всем остатком.
        /// </summary>
        public static double Limit(TravelMode mode, double price, double rest)
        {
            return mode == TravelMode.Fast && price < rest ? price + FastShare * (rest - price) : rest;
        }

        /// <summary>Корабля нет.</summary>
        public void Clear()
        {
            Known = false;
            Stock = 0.0;
            Ground = null;
            _ship = null;
        }

        /// <summary>Новый замер. <c>true</c> - считать теперь от другого числа.</summary>
        /// <param name="ship">Чей запас: у другого корабля старое число не держится.</param>
        /// <param name="stock">Запас по игре, м/с; <c>NaN</c> - игра ещё считает.</param>
        /// <param name="ground">На поверхности какого тела корабль, иначе <c>null</c>.</param>
        /// <param name="burning">Двигатель работает.</param>
        /// <param name="settled">Корабль стоит или на замкнутой орбите у планеты: не взлетает и не в пути.</param>
        public bool Observe(string ship, double stock, string ground, bool burning, bool settled)
        {
            bool same = ship == _ship;
            if (same && Known && (double.IsNaN(stock) || burning || !settled))
            {
                return false;
            }

            // Другой корабль, а его запас ещё неизвестен, - чужой показывать нельзя.
            bool known = stock > 0.0;
            if (same && known == Known && ground == Ground && Math.Abs(stock - Stock) <= Worth * Stock)
            {
                return false;
            }
            bool changed = known != Known || known && (stock != Stock || ground != Ground);
            _ship = ship;
            Known = known;
            Stock = known ? stock : 0.0;
            Ground = known ? ground : null;
            return changed;
        }
    }

    /// <summary>Какой перелёт показать: экономный или быстрый, и чего не хватает.</summary>
    public static class TravelChoice
    {
        /// <summary>
        /// Хватает ли на дорогу ценой <paramref name="price"/>. <see cref="TravelVerdict.Chosen"/> - хватает, можно
        /// искать быстрее.
        /// </summary>
        /// <param name="limit">Предел режима, м/с.</param>
        /// <param name="rest">Весь остаток, м/с.</param>
        /// <param name="shortage">Сколько не хватает, м/с; ноль - хватает.</param>
        public static TravelVerdict Check(double price, double limit, double rest, out double shortage)
        {
            shortage = Math.Max(0.0, price - rest);
            if (shortage > 0.0)
            {
                return TravelVerdict.TooFar;
            }
            return price > limit ? TravelVerdict.NoReturn : TravelVerdict.Chosen;
        }

        /// <summary>Быстрый перелёт стоит того: короче экономного хотя бы на десятую (<see cref="WindowFinder.Gain"/>).</summary>
        public static bool Faster(LaunchWindow fast, LaunchWindow economy)
        {
            return fast != null && economy != null && fast.FlightTime <= WindowFinder.Gain * economy.FlightTime;
        }
    }
}
