using System;
using System.Collections.Generic;

namespace KerbNavigator.PathFinder.Game
{
    /// <summary>
    /// Выверенные сообществом значения Δv из общепринятой карты Δv.
    /// <para>
    /// ФАЙЛ СГЕНЕРИРОВАН: site/scripts/gen-known-dv.ts, источник -
    /// site/src/data/bodies.ts. Править руками бессмысленно, изменения
    /// затрутся. Перегенерировать: cd site &amp;&amp; npm run gen:known
    /// </para>
    /// <para>
    /// ИЕРАРХИЯ ИСТОЧНИКОВ: известное значение бьёт расчётное. Эти числа
    /// получены из тысяч реальных полётов; формулы плагина под них же и
    /// калибровались, поэтому приближать ими карту - заведомо хуже.
    /// Расчёт остаётся для тел планетных паков, где выверенных чисел нет.
    /// </para>
    /// <para>
    /// ДВА УРОВНЯ ПРОВЕРКИ ПРИМЕНИМОСТИ:
    /// «местные» величины (подъём, отлёт с орбиты, синхронная орбита)
    /// зависят только от самого тела и проверяются по радиусу;
    /// «связные» (перелёт к родителю, к хабу, коррекция наклонения) зависят
    /// от орбиты и родителя - при переносе тела недействительны. Именно этот
    /// случай даёт OPM: Eeloo переезжает от Кербол к Sarnus, и её стоковые
    /// 1140 м/с до хаба перестают что-либо значить.
    /// </para>
    /// </summary>
    public static class KnownDeltaV
    {
        /// <summary>Допуск на радиус и большую полуось: 1%.</summary>
        private const double Tolerance = 0.01;

        private sealed class Entry
        {
            public double Radius;
            public string ParentId;
            public double SemiMajorAxis;

            public double? GroundToLow;
            public double? LowToElliptical;
            public double? EllipticalToIntercept;
            public double? ToKeostationary;

            public double? LowToIntercept;
            public double? ToKerbolTransfer;
            public double? InterceptToParentLow;
            public double? InterceptToParentElliptical;
            public double? PlaneChange;
        }

        private static readonly Dictionary<string, Entry> Table =
            new Dictionary<string, Entry>();

        static KnownDeltaV()
        {
                // Kerbol: groundToLow: 67000, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 13700, toKerbolTransfer: 6000, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 0
                Add("kerbol", 261600000, null, 0,
                    67000, null, null, null,
                    13700, 6000, null, null, 0);
                // Moho: groundToLow: 870, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 2410, toKerbolTransfer: 760, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 2520
                Add("moho", 250000, "kerbol", 5263138304,
                    870, null, null, null,
                    2410, 760, null, null, 2520);
                // Eve: groundToLow: 8000, lowToElliptical: 1330, ellipticalToIntercept: 80, toKeostationary: null, lowToIntercept: null, toKerbolTransfer: 90, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 430
                Add("eve", 700000, "kerbol", 9832684544,
                    8000, 1330, 80, null,
                    null, 90, null, null, 430);
                // Gilly: groundToLow: 30, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 410, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 60, planeChange: 0
                Add("gilly", 13000, "eve", 31500000,
                    30, null, null, null,
                    410, null, null, 60, 0);
                // Kerbin: groundToLow: 3400, lowToElliptical: 950, ellipticalToIntercept: null, toKeostationary: 1115, lowToIntercept: null, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 0
                Add("kerbin", 600000, "kerbol", 13599840256,
                    3400, 950, null, 1115,
                    null, null, null, null, 0);
                // Mun: groundToLow: 580, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 310, toKerbolTransfer: null, interceptToParentLow: 860, interceptToParentElliptical: null, planeChange: 0
                Add("mun", 200000, "kerbin", 12000000,
                    580, null, null, null,
                    310, null, 860, null, 0);
                // Minmus: groundToLow: 180, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 160, toKerbolTransfer: null, interceptToParentLow: 930, interceptToParentElliptical: null, planeChange: 340
                Add("minmus", 60000, "kerbin", 47000000,
                    180, null, null, null,
                    160, null, 930, null, 340);
                // Duna: groundToLow: 1450, lowToElliptical: 360, ellipticalToIntercept: 250, toKeostationary: null, lowToIntercept: null, toKerbolTransfer: 130, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 10
                Add("duna", 320000, "kerbol", 20726155264,
                    1450, 360, 250, null,
                    null, 130, null, null, 10);
                // Ike: groundToLow: 390, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 180, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 30, planeChange: 0
                Add("ike", 130000, "duna", 3200000,
                    390, null, null, null,
                    180, null, null, 30, 0);
                // Dres: groundToLow: 430, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 1290, toKerbolTransfer: 610, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 1010
                Add("dres", 138000, "kerbol", 40839348203,
                    430, null, null, null,
                    1290, 610, null, null, 1010);
                // Jool: groundToLow: 14000, lowToElliptical: 2810, ellipticalToIntercept: 160, toKeostationary: null, lowToIntercept: null, toKerbolTransfer: 980, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 270
                Add("jool", 6000000, "kerbol", 68773560320,
                    14000, 2810, 160, null,
                    null, 980, null, null, 270);
                // Laythe: groundToLow: 2900, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 1070, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 930, planeChange: 0
                Add("laythe", 500000, "jool", 27184000,
                    2900, null, null, null,
                    1070, null, null, 930, 0);
                // Vall: groundToLow: 860, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 910, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 620, planeChange: 0
                Add("vall", 300000, "jool", 43152000,
                    860, null, null, null,
                    910, null, null, 620, 0);
                // Tylo: groundToLow: 2270, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 1100, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 400, planeChange: 0
                Add("tylo", 600000, "jool", 68500000,
                    2270, null, null, null,
                    1100, null, null, 400, 0);
                // Bop: groundToLow: 230, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 900, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 220, planeChange: 2440
                Add("bop", 65000, "jool", 128500000,
                    230, null, null, null,
                    900, null, null, 220, 2440);
                // Pol: groundToLow: 130, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 820, toKerbolTransfer: null, interceptToParentLow: null, interceptToParentElliptical: 160, planeChange: 700
                Add("pol", 44000, "jool", 179890000,
                    130, null, null, null,
                    820, null, null, 160, 700);
                // Eeloo: groundToLow: 620, lowToElliptical: null, ellipticalToIntercept: null, toKeostationary: null, lowToIntercept: 1370, toKerbolTransfer: 1140, interceptToParentLow: null, interceptToParentElliptical: null, planeChange: 1330
                Add("eeloo", 210000, "kerbol", 90118820000,
                    620, null, null, null,
                    1370, 1140, null, null, 1330);
        }

        private static void Add(string id, double radius, string parentId,
                                double semiMajorAxis,
                                double? groundToLow, double? lowToElliptical,
                                double? ellipticalToIntercept, double? toKeostationary,
                                double? lowToIntercept, double? toKerbolTransfer,
                                double? interceptToParentLow,
                                double? interceptToParentElliptical,
                                double? planeChange)
        {
            Table[id] = new Entry
            {
                Radius = radius,
                ParentId = parentId,
                SemiMajorAxis = semiMajorAxis,
                GroundToLow = groundToLow,
                LowToElliptical = lowToElliptical,
                EllipticalToIntercept = ellipticalToIntercept,
                ToKeostationary = toKeostationary,
                LowToIntercept = lowToIntercept,
                ToKerbolTransfer = toKerbolTransfer,
                InterceptToParentLow = interceptToParentLow,
                InterceptToParentElliptical = interceptToParentElliptical,
                PlaneChange = planeChange,
            };
        }

        /// <summary>
        /// Игра зовёт звезду Sun, карта Δv и сообщество - Kerbol. Без этой
        /// нормализации проверка на перенос тела считала, что ВСЕ планеты
        /// переехали на другую орбиту, и связные значения карты не применялись
        /// ни к одной из них: коррекция наклонения Moho падала с 2520 до 850.
        /// </summary>
        private static string Normalise(string id)
        {
            return id == "sun" ? "kerbol" : id;
        }

        private static bool Close(double actual, double expected)
        {
            if (expected == 0.0) return actual == 0.0;
            return Math.Abs(actual - expected) / expected <= Tolerance;
        }

        private static Entry Lookup(KerbNavigator.Domain.PathFinder.IBodyData body, bool needsOrbit)
        {
            Entry entry;
            if (body.Id == null || !Table.TryGetValue(Normalise(body.Id), out entry))
            {
                return null;
            }

            // Переразмерено модом - выверенные числа к телу не относятся.
            if (!Close(body.Radius, entry.Radius))
            {
                return null;
            }

            if (!needsOrbit)
            {
                return entry;
            }

            // Тело перенесено на другую орбиту: связные величины недействительны.
            if (Normalise(body.ParentId) != entry.ParentId)
            {
                return null;
            }
            if (entry.SemiMajorAxis > 0.0 && !Close(body.SemiMajorAxis, entry.SemiMajorAxis))
            {
                return null;
            }

            return entry;
        }

        public static double? GroundToLow(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.GroundToLow : null;
        }

        public static double? LowToElliptical(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.LowToElliptical : null;
        }

        public static double? EllipticalToIntercept(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.EllipticalToIntercept : null;
        }

        public static double? ToKeostationary(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, false);
            return e != null ? e.ToKeostationary : null;
        }

        public static double? LowToIntercept(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.LowToIntercept : null;
        }

        public static double? ToKerbolTransfer(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.ToKerbolTransfer : null;
        }

        public static double? InterceptToParentLow(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.InterceptToParentLow : null;
        }

        public static double? InterceptToParentElliptical(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.InterceptToParentElliptical : null;
        }

        public static double? PlaneChange(KerbNavigator.Domain.PathFinder.IBodyData b)
        {
            Entry e = Lookup(b, true);
            return e != null ? e.PlaneChange : null;
        }
    }
}
