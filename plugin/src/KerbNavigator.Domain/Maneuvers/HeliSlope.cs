using System;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Склон под вертолётом по восьми замерам высоты вокруг него (2026-12-15, замечание автора: на ровном берегу автопилот
    /// писал «под нами крутой склон»). Раньше склоном считалась любая одна точка, отстоящая от середины больше чем на 0,64 м
    /// (12° на 3 м): высота там складывается из рельефа и коллайдеров, и один выброс на полметра в одном замере
    /// объявлял склоном ровное место. Теперь склон - это наклон плоскости, проведённой по восьми точкам: выброс в одной
    /// точке на него почти не влияет, а настоящий склон и край крыши, где высоты расходятся сразу у нескольких точек,
    /// видны. Уступ выше <see cref="Step"/> м между самой высокой и самой низкой точкой - тоже не посадка.
    /// </summary>
    public static class HeliSlope
    {
        /// <summary>Круче этого, °, или уступ выше этого, м, - садиться нельзя.</summary>
        public const double SteepAngle = 12.0, Step = 1.5;

        /// <summary>
        /// <paramref name="heights"/> - высоты в точках на расстоянии <paramref name="radius"/> м от середины по курсам
        /// 0°, 45°, ... 315°. <paramref name="angle"/> - наклон плоскости по ним, °, <paramref name="range"/> - разброс высот, м.
        /// </summary>
        public static bool Steep(double[] heights, double radius, out double angle, out double range)
        {
            double mean = 0.0, lowest = double.MaxValue, highest = double.MinValue;
            foreach (double h in heights)
            {
                mean += h / heights.Length;
                lowest = Math.Min(lowest, h);
                highest = Math.Max(highest, h);
            }
            double gx = 0.0, gz = 0.0, square = 0.0;
            for (int i = 0; i < heights.Length; i++)
            {
                double bearing = 2.0 * Math.PI * i / heights.Length;
                double x = radius * Math.Sin(bearing), z = radius * Math.Cos(bearing);
                gx += (heights[i] - mean) * x;
                gz += (heights[i] - mean) * z;
                square += x * x;
            }
            gx /= square;
            gz /= square;
            angle = Math.Atan(Math.Sqrt(gx * gx + gz * gz)) * 180.0 / Math.PI;
            range = highest - lowest;
            return angle > SteepAngle || range > Step;
        }
    }
}
