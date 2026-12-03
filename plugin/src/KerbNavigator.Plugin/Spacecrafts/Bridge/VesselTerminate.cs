using System;
using System.Collections.Generic;
using KSP.Localization;
using UnityEngine;

namespace KerbNavigator.Spacecrafts.Bridge
{
    /// <summary>Что сделает кнопка уничтожения для выбранного аппарата.</summary>
    internal enum TerminateAction
    {
        /// <summary>Свой аппарат: «Прекратить миссию».</summary>
        Terminate,

        /// <summary>Отслеживаемый астероид: «Прекратить слежение», как у центра отслеживания.</summary>
        StopTracking,

        /// <summary>Текущий аппарат - уничтожать его из-под себя нельзя.</summary>
        BlockedActive,

        /// <summary>Аппарат рядом, загружен: см. <see cref="VesselTerminate.Check"/>.</summary>
        BlockedLoaded,

        /// <summary>Чужой объект, который не астероид, или аппарата нет.</summary>
        None,
    }

    /// <summary>
    /// Уничтожение аппарата - так же, как в центре отслеживания.
    /// <para>
    /// Последовательность снята инспектором с <c>SpaceTracking.OnVesselDeleteConfirm</c>,
    /// а тексты диалога - ключи самой игры из
    /// <c>SpaceTracking.BtnOnClick_DeleteSelectedVessel</c>. Игрок видит те же
    /// слова, что в центре отслеживания, на языке игры.
    /// </para>
    /// </summary>
    internal static class VesselTerminate
    {
        private const string DialogName = "KerbNavigatorTerminate";

        // Ключи диалогов центра отслеживания.
        private const string TerminateTitle = "#autoLOC_5050048";   // «Прекратить миссию»
        private const string TerminateText = "#autoLOC_481625";     // «Аппарат будет уничтожен, а весь его экипаж погибнет…»
        private const string TerminateYes = "#autoLOC_481626";      // «Уничтожить»
        private const string TerminateNo = "#autoLOC_481627";       // «Отмена»
        private const string StopTitle = "#autoLOC_5050047";        // «Прекратить слежение за объектом»
        private const string StopText = "#autoLOC_481619";         // «…найти его потом будет сложно…»
        private const string StopYes = "#autoLOC_481620";           // «Прекратить слежение»
        private const string StopNo = "#autoLOC_481621";            // «Отмена»

        /// <summary>
        /// Считается в Update, чтобы кнопка гасла заранее, а не отказывала
        /// после нажатия.
        /// <para>
        /// В полёте загруженное судно не уничтожается вовсе. Центр отслеживания
        /// работает только с выгруженными судами, а удалить объект судна,
        /// которое прямо сейчас в физике рядом с игроком, - это оборвать
        /// стыковочные узлы и сближение посреди кадра. Далёкие суда в полёте
        /// выгружены так же, как в центре отслеживания, и с ними можно.
        /// </para>
        /// </summary>
        public static TerminateAction Check(Vessel v)
        {
            if (v == null)
            {
                return TerminateAction.None;
            }

            // Чужие объекты: игра в центре отслеживания предлагает для них не
            // уничтожение, а «прекратить слежение» - и только астероидам.
            if (!VesselScan.CanFly(v))
            {
                return v.vesselType == VesselType.SpaceObject
                    ? TerminateAction.StopTracking
                    : TerminateAction.None;
            }

            if (HighLogic.LoadedSceneIsFlight)
            {
                if (v == FlightGlobals.ActiveVessel)
                {
                    return TerminateAction.BlockedActive;
                }
                if (v.loaded)
                {
                    return TerminateAction.BlockedLoaded;
                }
            }
            return TerminateAction.Terminate;
        }

        /// <summary>
        /// Спрашивает подтверждение и по «Да» уничтожает. Возвращает диалог -
        /// окну он нужен, чтобы не принимать клики под ним.
        /// </summary>
        /// <param name="done">Вызывается после уничтожения: окну пора пересобрать список.</param>
        public static PopupDialog Request(Vessel v, Action done)
        {
            switch (Check(v))
            {
                case TerminateAction.Terminate:
                    return Confirm(v, TerminateTitle, TerminateText, TerminateYes, TerminateNo,
                        delegate { Terminate(v); if (done != null) done(); });
                case TerminateAction.StopTracking:
                    return Confirm(v, StopTitle, StopText, StopYes, StopNo,
                        delegate { StopTracking(v); if (done != null) done(); });
                default:
                    return null;
            }
        }

        /// <summary>
        /// Центр отслеживания сохраняет сразу. В полёте - нет: сохранять
        /// посреди манёвра незачем, удаление ляжет в ближайшее сохранение при
        /// смене сцены. Откат полёта вернёт судно, как и всё остальное.
        /// </summary>
        private static void Terminate(Vessel v)
        {
            Destroy(v);
            SaveOutsideFlight();
        }

        /// <summary>
        /// Повтор <c>SpaceTracking.OnVesselDeleteConfirm</c> без сохранения:
        /// событие для контрактов и других модов, экипаж - «потерян» со сроком
        /// возвращения из настроек сложности, затем удаление объекта судна.
        /// Общее для корзины и уборки мусора (<see cref="DebrisCleanup"/>):
        /// уборка уничтожает сотни объектов и сохраняет один раз, в конце.
        /// </summary>
        internal static void Destroy(Vessel v)
        {
            // Судно могло исчезнуть, пока был открыт диалог.
            if (v == null)
            {
                return;
            }

            if (v.protoVessel != null)
            {
                GameEvents.onVesselTerminated.Fire(v.protoVessel);
            }

            // Копия списка: смена статуса члена экипажа может менять сам список.
            foreach (ProtoCrewMember crew in new List<ProtoCrewMember>(v.GetVesselCrew()))
            {
                Debug.Log("[KerbNavigator] Crewmember " + crew.name + " is lost.");
                // −1 - срок из настроек сложности, так же вызывает центр отслеживания.
                crew.StartRespawnPeriod(-1.0);
            }

            bool flight = HighLogic.LoadedSceneIsFlight;
            if (flight)
            {
                // Этого нет в пути центра отслеживания - там нет цели. В полёте
                // Vessel.Die сам снимает цель с умирающего судна; при удалении
                // объекта напрямую навбол держал бы ссылку на мёртвое судно.
                ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
                if (target != null && target.GetVessel() == v)
                {
                    FlightGlobals.fetch.SetVesselTarget(null, true);
                }
            }

            // Vessel.OnDestroy сам снимает судно из FlightGlobals и убирает его
            // метку с карты (mapObject.Terminate); центр отслеживания, если он
            // открыт, подчищает свой список по onVesselDestroy.
            UnityEngine.Object.DestroyImmediate(v.gameObject);
        }

        /// <summary>Сохранение <c>persistent</c> - как у центра отслеживания, но только вне полёта.</summary>
        internal static void SaveOutsideFlight()
        {
            if (!HighLogic.LoadedSceneIsFlight)
            {
                GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            }
        }

        /// <summary>
        /// Повтор кнопки центра отслеживания для астероида: статический
        /// <c>SpaceTracking.StopTrackingObject</c> снимает с него знание орбиты.
        /// Из списка он после этого пропадёт сам - неотслеживаемых там нет.
        /// </summary>
        private static void StopTracking(Vessel v)
        {
            if (v != null)
            {
                KSP.UI.Screens.SpaceTracking.StopTrackingObject(v);
            }
        }

        /// <summary>
        /// Имя аппарата - первой строкой. В центре отслеживания его видно на
        /// экране рядом с кнопкой; диалог посреди экрана должен называть, ЧТО
        /// будет уничтожено, - это необратимо.
        /// </summary>
        private static PopupDialog Confirm(Vessel v, string title, string text, string yes, string no,
            Callback onYes)
        {
            string message = "«" + v.GetDisplayName() + "»\n\n" + Localizer.Format(text);
            var dialog = new MultiOptionDialog(
                DialogName,
                message,
                Localizer.Format(title),
                UISkinManager.defaultSkin,
                new DialogGUIButton(Localizer.Format(yes), onYes),
                new DialogGUIButton(Localizer.Format(no), delegate { }));

            return PopupDialog.SpawnPopupDialog(
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                dialog, false, UISkinManager.defaultSkin, true, string.Empty);
        }
    }
}
