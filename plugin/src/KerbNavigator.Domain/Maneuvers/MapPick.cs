using System;
using KerbNavigator.Domain.Launch;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Что нашёл луч из камеры карты на поверхности тела.</summary>
    public struct SurfaceHit
    {
        /// <summary>Луч задел тело. Нет - прошёл мимо, остальные поля пустые.</summary>
        public bool Found;

        /// <summary>°, −90…90.</summary>
        public double Latitude;

        /// <summary>°, −180…180.</summary>
        public double Longitude;

        /// <summary>Где точка на луче: начало + направление · <see cref="Along"/>. От осей не зависит.</summary>
        public double Along;

        /// <summary>Радиус поверхности под точкой, м: рельеф, у тела с океаном - не ниже уровня моря.</summary>
        public double Radius;

        /// <summary>Сколько раз спросили высоту рельефа.</summary>
        public int Steps;

        /// <summary>Радиус сошёлся с рельефом в пределах допуска; нет - это последняя оценка.</summary>
        public bool Settled;
    }

    /// <summary>
    /// Точка поверхности под курсором карты (2026-11-06, выбор точки ровера на карте). Оси - тела, те же, в которых
    /// игра считает широту (<c>CelestialBody.GetLatitude</c>, сверено инспектором): вектор от центра,
    /// <c>BodyFrame.WorldToLocal(v.xzy)</c>, широта - asin(z), долгота - atan2(y, x). Переход линейный, поэтому
    /// и начало, и направление луча переводятся в эти оси тем же вызовом, а расстояния не меняются.
    /// <para>
    /// Радиус уточняется, как у других автопилотов: начать со сферы самой высокой
    /// вершины, взять рельеф под пересечением и повторить со сферой этого радиуса, пока радиус не сойдётся с
    /// рельефом. Луч прошёл мимо меньшей сферы - значит, точка у края диска: вернуть радиус к прежнему на
    /// девять десятых. У другого автопилота несошедшийся поиск даёт «ничего»; здесь - последнюю оценку
    /// (<see cref="SurfaceHit.Settled"/> = false): щелчок по обрыву или у самого края диска тоже ставит точку,
    /// пусть и с ошибкой в десятки метров, а не молчит.
    /// </para>
    /// </summary>
    public static class SurfacePick
    {
        /// <summary>Предел запросов рельефа - как у других автопилотов.</summary>
        public const int MaxSteps = 50;

        /// <summary>Допуск по радиусу не мельче, м: у тела без рельефа размах нулевой.</summary>
        public const double MinTolerance = 0.5;

        /// <summary>
        /// И не крупнее, м: низ у игры - сумма нижних границ модов рельефа (<c>PQS.SetupBuildDelegates</c>:
        /// <c>radiusMin = radius + Mod_GetVertexMinHeight()</c>), оценка с запасом, и размах по нему бывает шире настоящего.
        /// </summary>
        public const double MaxTolerance = 5.0;

        private const double Deg = Math.PI / 180.0;

        /// <summary>
        /// Ближнее пересечение луча со сферой радиуса <paramref name="radius"/> с центром в нуле; изнутри сферы - выход
        /// из неё. Направление любой длины. Через ближайшую к центру точку луча: половина хорды - из её расстояния.
        /// </summary>
        public static bool RaySphere(Vec3 origin, Vec3 direction, double radius, out double along)
        {
            along = 0.0;
            double a = Vec3.Dot(direction, direction);
            if (!(a > 0.0))
            {
                return false;
            }
            double closestAlong = -Vec3.Dot(origin, direction) / a;
            Vec3 closest = origin + direction * closestAlong;
            double miss = Vec3.Dot(closest, closest);
            double r2 = radius * radius;
            if (miss > r2)
            {
                return false;
            }
            double half = Math.Sqrt((r2 - miss) / a);
            if (closestAlong - half >= 0.0)
            {
                along = closestAlong - half;
                return true;
            }
            if (closestAlong + half >= 0.0)
            {
                along = closestAlong + half;
                return true;
            }
            return false;
        }

        /// <summary>Широта и долгота точки в осях тела, °.</summary>
        public static void LatLon(Vec3 point, out double latitude, out double longitude)
        {
            double length = point.Length;
            if (!(length > 0.0))
            {
                latitude = 0.0;
                longitude = 0.0;
                return;
            }
            latitude = Math.Asin(Math.Max(-1.0, Math.Min(1.0, point.Z / length))) / Deg;
            longitude = Math.Atan2(point.Y, point.X) / Deg;
        }

        /// <summary>Единичный вектор от центра по широте и долготе, °: обратное к <see cref="LatLon"/>.</summary>
        public static Vec3 Direction(double latitude, double longitude)
        {
            double f = latitude * Deg;
            double l = longitude * Deg;
            return new Vec3(Math.Cos(f) * Math.Cos(l), Math.Cos(f) * Math.Sin(l), Math.Sin(f));
        }

        /// <summary>
        /// Точка поверхности под лучом. <paramref name="surfaceRadius"/> - радиус поверхности по широте и долготе, м;
        /// <paramref name="radiusMax"/> и <paramref name="radiusMin"/> - вершина и низшая точка тела, м: допуск по радиусу -
        /// тысячная доля их размаха, от <see cref="MinTolerance"/> до <see cref="MaxTolerance"/>.
        /// </summary>
        public static SurfaceHit Pick(Vec3 origin, Vec3 direction, double radiusMax, double radiusMin,
            Func<double, double, double> surfaceRadius)
        {
            var hit = new SurfaceHit();
            double tolerance = Math.Min(MaxTolerance, Math.Max(MinTolerance, (radiusMax - radiusMin) / 1000.0));
            double radius = radiusMax;
            double last = radiusMax;

            // Точки луча над рельефом и под ним: между ними луч его пересёк.
            double above = 0.0;
            double below = double.MaxValue;
            for (int step = 0; step < MaxSteps && hit.Steps < SettleSteps; step++)
            {
                double along;
                if (!RaySphere(origin, direction, radius, out along))
                {
                    if (step == 0)
                    {
                        return hit;
                    }
                    radius = (9.0 * last + radius) / 10.0;
                    continue;
                }
                if (Sample(origin, direction, along, surfaceRadius, ref hit) < tolerance)
                {
                    hit.Settled = true;
                    return hit;
                }
                Bracket(hit, radius, along, ref above, ref below);
                last = radius;
                radius = hit.Radius;
            }

            // Не сошлось: склон круче, чем луч к нему наклонён, и радиус качается (2026-11-06, крутые холмы
            // под 75° от вертикали - 50 запросов и 113 м мимо). Есть точки над рельефом и под ним - делить
            // отрезок луча между ними пополам: так и на обрыве до метров.
            while (hit.Steps < MaxSteps && below < double.MaxValue)
            {
                double along = 0.5 * (above + below);
                Vec3 point = origin + direction * along;
                Sample(origin, direction, along, surfaceRadius, ref hit);
                double height = point.Length - hit.Radius;
                if (Math.Abs(height) < tolerance)
                {
                    hit.Settled = true;
                    return hit;
                }
                Bracket(hit, point.Length, along, ref above, ref below);
            }
            return hit;
        }

        /// <summary>Сколько запросов рельефа ждать, что радиус сойдётся сам, пока не начать делить отрезок.</summary>
        private const int SettleSteps = 12;

        /// <summary>Точка луча: широта, долгота и рельеф под ней в <paramref name="hit"/>; ответ - насколько радиус точки выше рельефа по модулю.</summary>
        private static double Sample(Vec3 origin, Vec3 direction, double along, Func<double, double, double> surfaceRadius,
            ref SurfaceHit hit)
        {
            Vec3 point = origin + direction * along;
            double latitude, longitude;
            LatLon(point, out latitude, out longitude);
            double surface = surfaceRadius(latitude, longitude);
            hit.Found = true;
            hit.Latitude = latitude;
            hit.Longitude = longitude;
            hit.Along = along;
            hit.Radius = surface;
            hit.Steps++;
            return Math.Abs(point.Length - surface);
        }

        /// <summary>
        /// Точка на радиусе <paramref name="radius"/> над рельефом сдвигает ближний конец отрезка, под ним - дальний.
        /// Ближний конец только до дальнего: пересечение между ними есть всегда, первое оно или нет.
        /// </summary>
        private static void Bracket(SurfaceHit hit, double radius, double along, ref double above, ref double below)
        {
            if (radius >= hit.Radius)
            {
                if (along > above && along < below)
                {
                    above = along;
                }
            }
            else if (along < below)
            {
                below = along;
                if (above > below)
                {
                    above = 0.0;
                }
            }
        }

        /// <summary>
        /// Видна ли точка поверхности из камеры, а не за краем тела. Обе - от центра тела, в любых осях. Точка
        /// видна, если камера над её касательной плоскостью; для сферы это точно, гора на краю диска может
        /// показаться спрятанной.
        /// </summary>
        public static bool Visible(Vec3 point, Vec3 camera)
        {
            return Vec3.Dot(point, camera - point) > 0.0;
        }
    }

    /// <summary>Чем кончился выбор точки на карте.</summary>
    public enum MapPickEnd
    {
        /// <summary>Ещё ждём или не выбирали.</summary>
        None,

        /// <summary>Щелчок левой кнопкой по телу: точка - под курсором этого кадра.</summary>
        Picked,

        /// <summary>Esc (клавиша паузы игры).</summary>
        Escape,

        /// <summary>Щелчок правой кнопкой без протяжки.</summary>
        RightClick,

        /// <summary>Вид карты закрыли.</summary>
        MapClosed,

        /// <summary>Вид карты так и не открылся: игра отказала (миссия, постоянный режим).</summary>
        MapRefused,
    }

    /// <summary>Что плагин прочёл за кадр. Координаты курсора - экранные пиксели, отсчёт не важен.</summary>
    public struct MapPickFrame
    {
        public double MouseX;
        public double MouseY;

        /// <summary>Курсор над окном мода или над интерфейсом игры: щелчок не по карте.</summary>
        public bool OverUi;

        /// <summary>Под курсором поверхность тела.</summary>
        public bool OnBody;

        public bool LeftDown;
        public bool LeftUp;
        public bool RightDown;
        public bool RightUp;

        public bool EscapeDown;
        public bool EscapeHeld;
        public bool EscapeUp;

        public bool MapOn;

        /// <summary>Реальное время, с.</summary>
        public double Now;
    }

    /// <summary>
    /// Выбор точки на карте (2026-11-06): ждёт щелчка по телу, отменяется Esc и правой кнопкой.
    /// <para>
    /// Щелчок - нажатие и отпускание почти на месте (<see cref="ClickSlop"/>). Правой кнопкой с протяжкой карта
    /// крутится, и отмена на одно нажатие не дала бы найти точку на другой стороне тела. Нажатие над окном или
    /// интерфейсом не в счёт, даже если отпустили над картой: кнопки окна, в том числе «Отмена», остаются окну.
    /// </para>
    /// <para>
    /// Esc игра ловит по отпусканию (<c>PauseMenu.Update</c>: <c>GameSettings.PAUSE.GetKeyUp</c>, затем
    /// <c>InputLockManager.IsUnlocked(ControlTypes.PAUSE)</c>), а порядок Update у игры и у мода произвольный.
    /// Поэтому замок паузы (<see cref="HoldPause"/>) держится, пока ждём, и после отмены - пока клавиша нажата и
    /// в кадре её отпускания: иначе Esc и отменял бы выбор, и открывал меню паузы.
    /// </para>
    /// </summary>
    public sealed class MapPick
    {
        /// <summary>Сдвиг курсора между нажатием и отпусканием, который ещё щелчок, пикс.</summary>
        public const double ClickSlop = 6.0;

        /// <summary>Сколько ждать, что вид карты откроется, с.</summary>
        public const double MapWait = 3.0;

        private double _startedAt;
        private bool _mapSeen;
        private bool _left;
        private double _leftX;
        private double _leftY;
        private bool _right;
        private double _rightX;
        private double _rightY;

        /// <summary>Ждём щелчка.</summary>
        public bool Active { get; private set; }

        /// <summary>Держать замок паузы игры.</summary>
        public bool HoldPause { get; private set; }

        /// <summary>Где щёлкнули: курсор кадра с <see cref="MapPickEnd.Picked"/>.</summary>
        public double PickX { get; private set; }

        public double PickY { get; private set; }

        public void Begin(double now)
        {
            Active = true;
            HoldPause = true;
            _startedAt = now;
            _mapSeen = false;
            _left = false;
            _right = false;
        }

        /// <summary>Отмена не с карты: кнопка окна, окно скрыто, смена сцены. Замок отпустит следующий кадр.</summary>
        public void Cancel()
        {
            Active = false;
            _left = false;
            _right = false;
        }

        /// <summary>Кадр: щелчок, отмена или ничего. Звать каждый кадр, и после конца тоже - отпустить замок.</summary>
        public MapPickEnd Step(MapPickFrame frame)
        {
            MapPickEnd end = Active ? Watch(frame) : MapPickEnd.None;
            if (end != MapPickEnd.None)
            {
                Cancel();
            }
            // Держать дальше, но не взять заново: Esc в обычной игре замка не ставит.
            HoldPause = Active || (HoldPause && (frame.EscapeDown || frame.EscapeHeld || frame.EscapeUp));
            return end;
        }

        private MapPickEnd Watch(MapPickFrame frame)
        {
            if (frame.MapOn)
            {
                _mapSeen = true;
            }
            else if (_mapSeen)
            {
                return MapPickEnd.MapClosed;
            }
            else if (frame.Now - _startedAt > MapWait)
            {
                return MapPickEnd.MapRefused;
            }
            if (frame.EscapeDown)
            {
                return MapPickEnd.Escape;
            }

            bool onMap = frame.MapOn && !frame.OverUi;
            if (frame.LeftDown)
            {
                _left = onMap;
                _leftX = frame.MouseX;
                _leftY = frame.MouseY;
            }
            if (frame.RightDown)
            {
                _right = onMap;
                _rightX = frame.MouseX;
                _rightY = frame.MouseY;
            }
            if (frame.LeftUp)
            {
                bool click = _left && onMap && Near(frame, _leftX, _leftY);
                _left = false;
                if (click && frame.OnBody)
                {
                    PickX = frame.MouseX;
                    PickY = frame.MouseY;
                    return MapPickEnd.Picked;
                }
            }
            if (frame.RightUp)
            {
                bool click = _right && onMap && Near(frame, _rightX, _rightY);
                _right = false;
                if (click)
                {
                    return MapPickEnd.RightClick;
                }
            }
            return MapPickEnd.None;
        }

        private static bool Near(MapPickFrame frame, double x, double y)
        {
            double dx = frame.MouseX - x;
            double dy = frame.MouseY - y;
            return dx * dx + dy * dy <= ClickSlop * ClickSlop;
        }
    }
}
