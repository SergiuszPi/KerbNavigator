using System.Reflection;
using UnityEngine;

namespace KerbNavigator
{
    /// <summary>
    /// Заставка загрузки между сценами - <c>LoadingBufferMask</c> игры. Пока
    /// она на экране, окна мода нет (docs/KerbSpaceCraftsFinder.DEVELOPMENT.md §2).
    /// <para>
    /// Событий сцены для этого мало: так было сделано сначала, и 2026-10-24
    /// окно висело поверх заставки при переходе к далёкому аппарату. Игра
    /// зажигает заставку на запрос смены сцены, а гасит корутиной
    /// <c>ShowDuration</c>: не раньше <c>loadingFrames</c> кадров после
    /// загрузки сцены (по умолчанию 75), а в полёте - ещё и когда активное
    /// судно загружено и распаковано. <c>onLevelWasLoadedGUIReady</c>
    /// приходит через кадр после загрузки, <c>FlightGlobals.ready</c> встаёт в
    /// первом же <c>FixedUpdate</c> с активным судном, пока оно запаковано, -
    /// оба задолго до конца заставки.
    /// </para>
    /// <para>
    /// Экземпляр - закрытое статическое поле <c>Instance</c>, открытого
    /// доступа у игры нет. Поиск по сцене не годится: <c>FindObjectOfType</c>
    /// не видит неактивных объектов, а каким бывает объект заставки, пока она
    /// скрыта, по коду игры не видно.
    /// </para>
    /// </summary>
    internal static class LoadingMask
    {
        private const string Tag = "[KerbNavigator]";

        private static readonly FieldInfo InstanceField =
            typeof(LoadingBufferMask).GetField("Instance", BindingFlags.NonPublic | BindingFlags.Static);

        static LoadingMask()
        {
            if (InstanceField == null)
            {
                Debug.LogWarning(Tag + " у LoadingBufferMask нет поля Instance: на заставке загрузки окно"
                                 + " прячется только по событиям сцены и может вылезти поверх неё");
            }
        }

        /// <summary>
        /// Заставка на экране. <c>Show</c> и <c>Hide</c> игры включают и
        /// выключают её картинку вместе с камерой, так что хватает картинки;
        /// камера - на случай, если картинки нет.
        /// </summary>
        public static bool Shown
        {
            get
            {
                LoadingBufferMask mask = InstanceField != null
                    ? InstanceField.GetValue(null) as LoadingBufferMask
                    : null;
                if (mask == null)
                {
                    return false;
                }

                GameObject picture = mask.loadingObject;
                if (picture != null)
                {
                    return picture.activeInHierarchy;
                }
                return mask.camera != null && mask.camera.enabled;
            }
        }
    }
}
