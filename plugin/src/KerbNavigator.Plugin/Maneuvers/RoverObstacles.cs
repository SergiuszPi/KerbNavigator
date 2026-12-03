using System;
using System.Collections.Generic;
using System.Globalization;
using KerbNavigator.Domain.Maneuvers;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Препятствия у ровера (2026-11-11, просьба автора: объезжать объекты, которые можно сканировать, если они
    /// и правда мешают вездеходу). Это объекты поверхности из Breaking Ground (<c>ROC</c>): камни, кратеры,
    /// деревья, гейзеры. Рельеф тела (<c>CelestialBody.TerrainAltitude</c>) их не знает, а коллайдер у них есть:
    /// в него и упирается ровер (<c>Part.OnCollisionEnter</c> → <c>ROC.CheckCollision</c>, IL).
    /// <para>
    /// Какие мешают, решает не вид камня, а его высота над рельефом против ступени колеса
    /// (<see cref="RoverDriver.Clearance"/>). Флаг <c>smallROC</c> тут не помощник: такие камни игра разбивает только при
    /// ударе быстрее <c>collisionThreshold</c>, а у всех мелких он 50 м/с (<c>rocsdef.cfg</c>), то есть ровер в них
    /// упирается так же, как в крупные; а кратер не мелкий, но бывает почти вровень с землёй.
    /// </para>
    /// <para>
    /// Где они: <c>Physics.OverlapSphere</c> вокруг ровера, у коллайдера - <c>ROC</c> в родителях. Каждый меряется один
    /// раз за поездку: вертикальные лучи сверху по кругам вокруг середины, <c>Physics.RaycastAll</c>. Высшая точка
    /// своего коллайдера минус земля под ней - ниже лежащий не свой и не деталь аппарата коллайдер (сам рельеф), а нет
    /// его - <c>TerrainAltitude</c>. Радиус - дальняя от середины точка выше ступени колеса. Вершины сетки не читаются:
    /// у сеток из пакетов игры чтения может не быть.
    /// </para>
    /// </summary>
    internal sealed class RoverObstacles
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Искать в таком радиусе, м: веер ровера смотрит на 6 с хода, на 25 м/с это 150 м.</summary>
        private const float Range = 200f;

        /// <summary>Лучей по кругу и кругов от середины до края при обмере.</summary>
        private const int Directions = 24;
        private const int Rings = 8;

        /// <summary>Обмер: препятствие или <c>null</c> - переедет. Ключ - объект игры.</summary>
        private readonly Dictionary<int, RoverObstacle?> _measured = new Dictionary<int, RoverObstacle?>();
        private readonly HashSet<int> _seen = new HashSet<int>();

        /// <summary>Сколько объектов поверхности рядом на прошлом поиске, включая те, что ровер переедет.</summary>
        public int Found { get; private set; }

        /// <summary>Новая поездка: прежние обмеры - о другой ступени колеса.</summary>
        public void Reset()
        {
            _measured.Clear();
            Found = 0;
        }

        /// <summary>
        /// Найти объекты поверхности рядом и отдать те, что мешают: в <paramref name="result"/>, прежнее в нём стирается.
        /// Объектов поверхности в этой игре нет (без Breaking Ground или они выключены) - пусто.
        /// </summary>
        public void Find(Vessel vessel, CelestialBody body, double clearance, List<RoverObstacle> result)
        {
            result.Clear();
            Found = 0;
            ROCManager manager = ROCManager.Instance;
            if (manager == null || !manager.RocsEnabledInCurrentGame || vessel == null || body == null)
            {
                return;
            }
            _seen.Clear();
            var centre = (Vector3)vessel.CoMD;
            Collider[] near = Physics.OverlapSphere(centre, Range, ~0, QueryTriggerInteraction.Ignore);
            foreach (Collider collider in near)
            {
                ROC roc = collider != null ? collider.GetComponentInParent<ROC>() : null;
                if (roc == null || !_seen.Add(roc.GetInstanceID()))
                {
                    continue;
                }
                Found++;
                RoverObstacle? obstacle;
                if (!_measured.TryGetValue(roc.GetInstanceID(), out obstacle))
                {
                    obstacle = Measure(roc, vessel, body, clearance);
                    _measured[roc.GetInstanceID()] = obstacle;
                }
                if (obstacle.HasValue)
                {
                    result.Add(obstacle.Value);
                }
            }
        }

        /// <summary>Обмерить объект поверхности и записать в журнал, мешает ли.</summary>
        private static RoverObstacle? Measure(ROC roc, Vessel vessel, CelestialBody body, double clearance)
        {
            var own = new List<Collider>();
            Bounds bounds = default(Bounds);
            foreach (Collider collider in roc.GetComponentsInChildren<Collider>())
            {
                if (collider == null || !collider.enabled || collider.isTrigger)
                {
                    continue;
                }
                if (own.Count == 0)
                {
                    bounds = collider.bounds;
                }
                else
                {
                    bounds.Encapsulate(collider.bounds);
                }
                own.Add(collider);
            }
            string name = Name(roc);
            if (own.Count == 0)
            {
                Debug.Log(string.Format("{0} ровер: «{1}» без коллайдера - не мешает", Tag, name));
                return null;
            }

            // Свои оси у середины: вверх - от центра тела, две горизонтали - любые поперёк: мерим по кругу.
            Vector3d middle = bounds.center;
            Vector3d up = (middle - body.position).normalized;
            Vector3d any = Math.Abs(up.y) < 0.9 ? Vector3d.up : Vector3d.right;
            Vector3d east = Vector3d.Cross(any, up).normalized;
            Vector3d north = Vector3d.Cross(up, east).normalized;

            // Габарит по осям мира берёт лишнее, когда объект повёрнут, - только для того, где мерить.
            double reach = 0.0, top = double.NegativeInfinity, bottom = double.PositiveInfinity;
            Vector3 min = bounds.min, max = bounds.max;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3d((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                Vector3d d = corner - middle;
                double vertical = Vector3d.Dot(d, up);
                top = Math.Max(top, vertical);
                bottom = Math.Min(bottom, vertical);
                reach = Math.Max(reach, (d - vertical * up).magnitude);
            }

            double highest = double.NegativeInfinity;
            double radius = 0.0;
            int hits = 0;
            for (int ring = 0; ring <= Rings; ring++)
            {
                double r = reach * ring / Rings;
                int count = ring == 0 ? 1 : Directions;
                for (int k = 0; k < count; k++)
                {
                    double angle = 2.0 * Math.PI * k / count;
                    Vector3d at = middle + r * (Math.Cos(angle) * north + Math.Sin(angle) * east);
                    double height;
                    if (!Probe(at, up, top, bottom, own, body, out height))
                    {
                        continue;
                    }
                    hits++;
                    highest = Math.Max(highest, height);
                    if (height > clearance)
                    {
                        radius = Math.Max(radius, r);
                    }
                }
            }

            double distance = (middle - (Vector3d)vessel.CoMD).magnitude;
            if (hits == 0)
            {
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "{0} ровер: «{1}» в {2:0} м - лучи сверху его не нашли, не мешает", Tag, name, distance));
                return null;
            }
            bool blocks = radius > 0.0 && highest > clearance;
            double latitude = body.GetLatitude(middle, false);
            double longitude = body.GetLongitude(middle, false);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "{0} ровер: «{1}» в {2:0} м ({3:0.0000}, {4:0.0000}), высота {5:0.00} м, {6}", Tag, name, distance, latitude,
                longitude, highest,
                blocks
                    ? string.Format(CultureInfo.InvariantCulture, "мешает в радиусе {0:0.0} м - объезжаю", radius)
                    : string.Format(CultureInfo.InvariantCulture, "ниже ступени колеса {0:0.00} м - переедет", clearance)));
            if (!blocks)
            {
                return null;
            }
            return new RoverObstacle { Latitude = latitude, Longitude = longitude, Radius = radius, Height = highest };
        }

        /// <summary>
        /// Луч сверху вниз в точке: высота своего коллайдера над землёй под ним, м. Земля - ниже лежащий чужой коллайдер,
        /// не деталь аппарата: это рельеф; нет его - высота рельефа тела. <c>false</c> - свой коллайдер тут не задет.
        /// </summary>
        private static bool Probe(Vector3d at, Vector3d up, double top, double bottom, List<Collider> own,
            CelestialBody body, out double height)
        {
            height = 0.0;
            Vector3d origin = at + (top + 1.0) * up;
            float length = (float)(top - bottom + 4.0);
            RaycastHit[] hits = Physics.RaycastAll((Vector3)origin, (Vector3)(-up), length, ~0, QueryTriggerInteraction.Ignore);
            double rocTop = double.NegativeInfinity;
            double ground = double.NegativeInfinity;
            foreach (RaycastHit hit in hits)
            {
                double vertical = Vector3d.Dot((Vector3d)hit.point - at, up);
                if (own.Contains(hit.collider))
                {
                    rocTop = Math.Max(rocTop, vertical);
                }
                else if (hit.collider.GetComponentInParent<Part>() == null && hit.collider.GetComponentInParent<ROC>() == null)
                {
                    ground = Math.Max(ground, vertical);
                }
            }
            if (double.IsNegativeInfinity(rocTop))
            {
                return false;
            }
            if (double.IsNegativeInfinity(ground))
            {
                double terrain = body.TerrainAltitude(body.GetLatitude(at, false), body.GetLongitude(at, false), true);
                ground = terrain - body.GetAltitude(at);
            }
            height = rocTop - ground;
            return true;
        }

        /// <summary>Название для журнала: на языке игры.</summary>
        private static string Name(ROC roc)
        {
            string text = !string.IsNullOrEmpty(roc.displayName) ? roc.displayName : roc.type;
            try
            {
                return KSP.Localization.Localizer.Format(text);
            }
            catch (Exception)
            {
                return text;
            }
        }
    }
}
