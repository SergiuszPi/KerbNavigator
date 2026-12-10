using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Launch
{
    /// <summary>
    /// Длинная связка после ускорения времени (2026-12-08, просьба автора). DSM-Dres-People (1105 деталей с
    /// пристыкованным лендером, 85,6 м) на высоте 96 км: «Выполнить манёвр», ускорение, в 12:57:18,8 распаковка,
    /// 5 с ось стоит (<see cref="Burn.SettleTime"/>), потом SAS доворачивает на ~15° ухода за ускорение (ниже 100 км
    /// система отсчёта вращается с Кербином, <see cref="Burn.FrameDrift"/>), и в 12:57:30,8, через 7 с доворота,
    /// LV-N на балках M-Beam 200 начали отрываться по одному - около 30 за 7 с. Тем же утром она развалилась так же
    /// через 8 с после распаковки чужим ускорением, 2026-10-30 - DSM-People-Sarnus (43,7 м). Что ломает - сама
    /// распаковка или доворот, - журнал не записал, поэтому у длинной связки после распаковки оба смягчены:
    /// <list type="bullet">
    /// <item>ось стоит, пока связка не успокоится (<see cref="CalmWatch"/>), не меньше <see cref="Burn.SettleTime"/>
    /// и не дольше <see cref="HoldMax"/>;</item>
    /// <item>доворот - целью SAS, что идёт к узлу не быстрее <see cref="Rate"/>: только после распаковки, первый
    /// разворот к узлу (до ускорения) - со скоростью SAS, как просил автор 2026-11-01;</item>
    /// <item>второго ускорения перед разгоном (<see cref="LastWarpWatch"/>) нет - лишняя распаковка;</item>
    /// <item><see cref="Record"/> с после распаковки - строка журнала раз в секунду: размах, скорость, угол.</item>
    /// </list>
    /// Укрепить балки автор уже не может: станция на орбите.
    /// </summary>
    public static class LongVessel
    {
        /// <summary>
        /// Длиннее стольких метров - длинная связка. Разваливались 43,7 м (DSM-People-Sarnus) и 75,5 м (DSM-Dres-People
        /// одна; с лендером 85,6). Не задеты лендеры DSM 38,8 м и рудовозы 17-19 м; задеты Дюнолет 57,5 м и отели
        /// Space-Hotel 44-49 м - им это стоит секунд, а не минут. Длина - по сохранению автора 2026-12-08, как в §6
        /// «Раскачка»: наибольшее расстояние между центрами деталей (<see cref="Span"/>).
        /// </summary>
        public const double MinLength = 40.0;

        /// <summary>
        /// С такой длины, м, безопасный поворот включается сам (<see cref="SafeTurn"/>): 2026-12-08 автор поднял с
        /// <see cref="MinLength"/> до 50 м. DSM-People-Sarnus 43,7 м и отели Space-Hotel 44-49 м теперь поворачиваются
        /// со скоростью SAS, пока автор не включит переключатель сам. Сосед при ускорении (<see cref="WarpNeighbours"/>)
        /// с того же дня тоже от 50 м (<see cref="WarpNeighbours.MinLength"/>).
        /// </summary>
        public const double SafeTurnLength = 50.0;

        /// <summary>
        /// Доворот после распаковки - не быстрее, °/с. Так же было с 2026-10-30 по 2026-11-01 у всех тяжелее 100 т, и
        /// на первом развороте в 90° это 4 минуты, - а доворот на уход за ускорение 5-20°: 12-50 с.
        /// </summary>
        public const double Rate = 0.4;

        /// <summary>Ждать покоя после распаковки - не дольше, с: дальше доворот, как есть.</summary>
        public const double HoldMax = 30.0;

        /// <summary>Сколько секунд после распаковки писать строку журнала раз в секунду.</summary>
        public const double Record = 30.0;

        /// <summary>Длинная ли связка.</summary>
        public static bool Applies(double length)
        {
            return length >= MinLength;
        }

        /// <summary>
        /// Безопасный поворот (переключатель у «Выполнить манёвр», 2026-12-08, просьба автора): выбор автора, а пока его
        /// нет - по длине (<see cref="SafeTurnLength"/>). Станция 67,8 м разворачивалась к узлу на 92° почти 4 минуты игрового
        /// времени, а игра на ней идёт вдвое медленнее часов: автор хочет решать сам, ломается ли его связка.
        /// </summary>
        /// <param name="choice">Что выбрал автор для этого аппарата; <c>null</c> - не выбирал.</param>
        /// <param name="length">Длина аппарата, м (<see cref="Span"/>).</param>
        public static bool SafeTurn(bool? choice, double length)
        {
            return choice ?? length >= SafeTurnLength;
        }

        /// <summary>
        /// Показывать ли переключатель (2026-12-10, просьба автора: у корабля 14 м он только занимал место). С
        /// <see cref="MinLength"/>, а не с <see cref="SafeTurnLength"/>: DSM-People-Sarnus 43,7 м разваливался, и
        /// включить поворот ему должно быть чем. Включённый автором виден и у короткого (например, после
        /// расстыковки): иначе поворот работал бы скрытно и выключить его было бы нечем.
        /// </summary>
        public static bool ShowSafeTurn(bool? choice, double length)
        {
            return choice == true || length >= MinLength;
        }

        /// <summary>Длина - наибольшее расстояние между центрами деталей, м; пусто - ноль.</summary>
        public static double Span(IList<Vec3> centres)
        {
            double most = 0.0;
            for (int i = 0; i < centres.Count; i++)
            {
                for (int j = i + 1; j < centres.Count; j++)
                {
                    Vec3 d = centres[i] - centres[j];
                    double q = Vec3.Dot(d, d);
                    if (q > most)
                    {
                        most = q;
                    }
                }
            }
            return Math.Sqrt(most);
        }

        /// <summary>
        /// За сколько секунд до начала кончить ускорение у длинной связки: как <see cref="Burn.WarpLead"/>, но доворот
        /// не быстрее <see cref="Rate"/> и покой до <see cref="HoldMax"/> вместо <see cref="Burn.SettleTime"/>.
        /// </summary>
        public static double WarpLead(double drift, double turnRate)
        {
            double rate = double.IsNaN(turnRate) || turnRate <= 0.0 ? Rate : Math.Min(turnRate, Rate);
            return Burn.WarpLead(drift, rate) + HoldMax - Burn.SettleTime;
        }

        /// <summary>Сколько градусов цель SAS проходит за шаг <paramref name="dt"/> с.</summary>
        public static double Step(double dt)
        {
            return Rate * Math.Max(0.0, dt);
        }
    }
}
