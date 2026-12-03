using System.Collections.Generic;
using System.IO;
using KerbNavigator.Domain.Atlas;
using KerbNavigator.Domain.Spacecrafts;
using KerbNavigator.Spacecrafts.Bridge;
using KerbNavigator.Spacecrafts.Ui;
using KerbNavigator.Ui;
using UnityEngine;

namespace KerbNavigator.Atlas
{
    /// <summary>
    /// Снимает из игры значки космонавта, ровера и зонда для отметок «Посещено»
    /// (<see cref="VisitIcons"/>, 2026-11-02) и кладёт копию в PluginData.
    /// <para>
    /// Почему так, а не файлами: значки - спрайты в ресурсах игры, отдельных
    /// файлов нет. Копия остаётся в установке игрока и в мод не входит - как у
    /// значков центра отслеживания (<see cref="TrackingIconCapture"/>).
    /// </para>
    /// <para>
    /// Спрайты ищутся по именам: те же, что у аппаратов на карте и у маркеров
    /// космического центра. Они в общих ресурсах (sharedassets0): на них
    /// ссылается заготовка маркера <c>KSCVesselMarker</c>, сверено разбором
    /// файлов игры, и потому в памяти они не только на карте. Сперва значки
    /// снимались с заготовки узла карты (<c>MapView.UINodePrefab</c>) - она есть
    /// только в полёте и центре отслеживания, и автор, зайдя в космический
    /// центр, новых значков не увидел. Тема интерфейса подменяет текстуру на
    /// месте, и значки выходят в её оформлении, как на карте.
    /// </para>
    /// <para>
    /// С видеокартой - одна операция, копия спрайта
    /// (<see cref="TrackingIconCapture.Copy"/>); обрезка и сжатие - в домене
    /// (<see cref="IconComposer.Shrink"/>), под проверками.
    /// </para>
    /// </summary>
    internal static class VisitIconCapture
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Снять все три значка. <c>true</c> - файлы записаны; не вышло - не пишется ни один.</summary>
        public static bool Capture()
        {
            var sprites = new Sprite[VisitedBodies.Kinds.Length];
            foreach (Sprite sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                foreach (Visit kind in VisitedBodies.Kinds)
                {
                    if (sprites[(int)kind] == null && sprite.name == SpriteName(kind))
                    {
                        sprites[(int)kind] = sprite;
                    }
                }
            }

            var copies = new Dictionary<Sprite, RgbaImage>();
            var icons = new RgbaImage[VisitedBodies.Kinds.Length];
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                Sprite sprite = sprites[(int)kind];
                RgbaImage pixels = TrackingIconCapture.Copy(sprite, copies);
                RgbaImage icon = pixels != null ? IconComposer.Shrink(pixels, VisitIcons.Size) : null;
                if (icon == null || !TrackingIconCapture.HasInk(icon))
                {
                    Debug.LogWarning(Tag + " значки: спрайт " + SpriteName(kind)
                                     + (sprite != null ? " пустой" : " не найден") + ", остаются нарисованные");
                    return false;
                }
                Debug.Log(Tag + " значок " + SpriteName(kind) + ": " + sprite.rect + " в «" + sprite.texture.name + "» "
                          + sprite.texture.width + "x" + sprite.texture.height);
                icons[(int)kind] = icon;
            }

            Directory.CreateDirectory(TrackingIcons.Folder);
            foreach (Visit kind in VisitedBodies.Kinds)
            {
                TrackingIconCapture.SavePng(VisitIcons.FilePath(kind), icons[(int)kind]);
            }
            Debug.Log(Tag + " значки сняты: " + TrackingIcons.Folder);
            return true;
        }

        private static string SpriteName(Visit kind)
        {
            switch (kind)
            {
                case Visit.Crew:
                    return "OrbitIcons_Kerbal";
                case Visit.Rover:
                    return "OrbitIcons_Rover";
                default:
                    return "OrbitIcons_Probe";
            }
        }
    }
}
