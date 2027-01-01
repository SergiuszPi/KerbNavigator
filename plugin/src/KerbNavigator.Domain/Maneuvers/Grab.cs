using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>
    /// Захват объекта устройством захвата (2027-01-01, просьба автора): вместо стыковки, когда управляют с клешни. Для
    /// <see cref="Docking.Desired"/> это стыковка к «узлу» на поверхности цели: здесь решается, где он и куда смотрит, а
    /// подход тот же.
    /// Захват игры (<c>ModuleGrappleNode</c>, по IL): луч из клешни вдоль её оси достал деталь другого аппарата ближе
    /// <c>captureRange</c> 0,1 м, нормаль там не дальше 43° от оси (<c>captureMinFwdDot</c> 0,733), относительная скорость
    /// меньше <c>captureMaxRvel</c> 1 м/с.
    /// </summary>
    public static class Grab
    {
        /// <summary>
        /// Поверхность смотрит не дальше стольких градусов от линии, по которой её нашли, - подход по этой линии: она идёт
        /// к центру масс, и после захвата тяга пойдёт через него. Дальше - по нормали: с углом больше 43° клешня не
        /// захватит, а запас нужен на изгиб поверхности и на ось своей клешни (<c>DockingPilot</c>, 3°).
        /// </summary>
        public const double AimLimit = 30.0;

        /// <summary>
        /// «Узел» - на столько метров под поверхностью, м: клешня не встаёт перед ней, а идёт до касания и прижимается,
        /// если под ней поверхность оказалась чуть дальше точки прицела (изгиб, сдвиг вбок).
        /// </summary>
        public const double Depth = 0.3;

        /// <summary>
        /// Откуда подходить - ось «узла», из него наружу.
        /// </summary>
        /// <param name="back">От точки на поверхности назад по лучу, которым её нашли. Единичный.</param>
        /// <param name="normal">Нормаль поверхности в этой точке. Единичная.</param>
        public static Vec3 Facing(Vec3 back, Vec3 normal)
        {
            double cos = Vec3.Dot(back, normal);
            // Нормаль от нас (тонкая пластина с обратной стороны) - верить ей незачем, подход по лучу.
            return cos <= 0.0 || cos >= Math.Cos(AimLimit * Math.PI / 180.0) ? back : normal;
        }

        /// <summary>Сколько от клешни до поверхности, м, по расстоянию до «узла» вдоль его оси <paramref name="axial"/>.</summary>
        public static double ToSurface(double axial)
        {
            return Math.Max(0.0, axial - Depth);
        }
    }
}
