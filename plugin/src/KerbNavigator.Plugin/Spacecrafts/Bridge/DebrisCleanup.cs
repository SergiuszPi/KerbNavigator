using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Ui;
using UnityEngine;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>
    /// Уборка мусора - весь мусор сохранения одной кнопкой, после
    /// подтверждения с числом объектов. Что уничтожается и что остаётся,
    /// решает домен (<see cref="DebrisSweep"/>); здесь - суда игры и диалог.
    /// <para>
    /// Мусор - суда типа <c>VesselType.Debris</c>: отработавшие ступени,
    /// обтекатели, обломки. Выброшенные с EVA детали (<c>DroppedPart</c>)
    /// уборка не трогает: это груз, который игрок положил сам.
    /// </para>
    /// <para>
    /// Каждый объект уничтожается тем же путём, что корзина и центр
    /// отслеживания (<see cref="VesselTerminate.Destroy"/>): с событием
    /// <c>onVesselTerminated</c> для контрактов и других модов. Сохранение -
    /// одно, в конце, и только вне полёта, как у корзины.
    /// </para>
    /// </summary>
    internal static class DebrisCleanup
    {
        private const string Tag = "[KerbNavigator]";
        private const string DialogName = "KerbNavigatorDebris";

        /// <summary>
        /// План уборки по текущему списку судов. Считается в Update при каждой
        /// пересборке списка - кнопка гаснет заранее, когда убирать нечего, а
        /// число в подсказке совпадает с числом в диалоге.
        /// </summary>
        public static DebrisPlan Scan()
        {
            List<Vessel> vessels = VesselScan.Ready ? FlightGlobals.Vessels : null;
            var debris = new List<DebrisRecord>();
            if (vessels != null)
            {
                foreach (Vessel v in vessels)
                {
                    if (v != null && v.vesselType == VesselType.Debris)
                    {
                        debris.Add(new DebrisRecord
                        {
                            Id = v.id.ToString(),
                            Loaded = v.loaded,
                            Crew = VesselTip.CrewOf(v),
                        });
                    }
                }
            }
            return DebrisSweep.Plan(debris, HighLogic.LoadedSceneIsFlight);
        }

        /// <summary>
        /// Спрашивает подтверждение и по «Уничтожить» убирает мусор. План
        /// считается заново в момент нажатия кнопки, а уничтожаются ровно те
        /// объекты, что названы в диалоге, - если что-то из них исчезло, пока
        /// диалог был открыт, его просто нет. Возвращает диалог: окну он нужен,
        /// чтобы прятаться, пока диалог открыт.
        /// </summary>
        /// <param name="done">Вызывается после уборки: окну пора пересобрать список.</param>
        public static PopupDialog Request(Action done)
        {
            DebrisPlan plan = Scan();
            if (plan.Destroy.Count == 0)
            {
                return null;
            }

            var targets = new List<Vessel>(plan.Destroy.Count);
            var ids = new HashSet<string>(plan.Destroy);
            foreach (Vessel v in FlightGlobals.Vessels)
            {
                if (v != null && ids.Contains(v.id.ToString()))
                {
                    targets.Add(v);
                }
            }

            string message = string.Format(Strings.T("debrisText"), targets.Count);
            if (plan.Nearby > 0)
            {
                message += "\n\n" + string.Format(Strings.T("debrisNearby"), plan.Nearby);
            }
            if (plan.Crewed > 0)
            {
                message += "\n\n" + string.Format(Strings.T("debrisCrewed"), plan.Crewed);
            }

            var dialog = new MultiOptionDialog(
                DialogName,
                message,
                Strings.T("debrisTitle"),
                UISkinManager.defaultSkin,
                new DialogGUIButton(Strings.T("debrisYes"), delegate
                {
                    Destroy(targets);
                    if (done != null)
                    {
                        done();
                    }
                }),
                new DialogGUIButton(Strings.T("debrisNo"), delegate { }));

            return PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }

        private static void Destroy(List<Vessel> targets)
        {
            int destroyed = 0;
            foreach (Vessel v in targets)
            {
                // Объект Unity после уничтожения сравнивается с null: судно,
                // исчезнувшее за время диалога, пропускается само.
                if (v == null)
                {
                    continue;
                }

                try
                {
                    VesselTerminate.Destroy(v);
                    destroyed++;
                }
                catch (Exception e)
                {
                    // Один сломанный обломок (деталь чужого мода) не должен
                    // остановить уборку остальных.
                    Debug.LogWarning(Tag + " мусор «" + v.GetDisplayName() + "» не уничтожился: " + e);
                }
            }

            VesselTerminate.SaveOutsideFlight();
            Debug.Log(Tag + " уборка мусора: уничтожено " + destroyed + " из " + targets.Count);
        }
    }
}
