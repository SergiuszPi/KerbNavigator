using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Безопасный поворот и длина аппаратов (2026-12-08). Выбор автора хранится по аппарату до выхода из игры:
    /// переключатель видят и вкладка, и исполнитель, а меняют его и на ходу. Пока автор не выбирал - по длине
    /// (<see cref="LongVessel.SafeTurn"/>). Длину помнит, пока у аппарата то же число деталей: замер по всем парам
    /// деталей, у станции в 1000 деталей это полмиллиона пар, а спрашивают каждый кадр. Решает домен, здесь только
    /// чтение игры.
    /// </summary>
    internal static class SafeTurnChoice
    {
        private static readonly Dictionary<Guid, bool> Choices = new Dictionary<Guid, bool>();
        private static readonly Dictionary<Guid, KeyValuePair<int, double>> Lengths = new Dictionary<Guid, KeyValuePair<int, double>>();

        /// <summary>Длина аппарата, м: наибольшее расстояние между центрами деталей (<see cref="LongVessel.Span"/>).</summary>
        public static double Length(Vessel vessel)
        {
            KeyValuePair<int, double> known;
            if (Lengths.TryGetValue(vessel.id, out known) && known.Key == vessel.parts.Count)
            {
                return known.Value;
            }
            var centres = new List<Vec3>(vessel.parts.Count);
            for (int i = 0; i < vessel.parts.Count; i++)
            {
                Vector3 p = vessel.parts[i].transform.position;
                centres.Add(new Vec3(p.x, p.y, p.z));
            }
            double span = LongVessel.Span(centres);
            Lengths[vessel.id] = new KeyValuePair<int, double>(vessel.parts.Count, span);
            return span;
        }

        /// <summary>Включён ли безопасный поворот у аппарата.</summary>
        public static bool On(Vessel vessel)
        {
            bool choice;
            return LongVessel.SafeTurn(Choices.TryGetValue(vessel.id, out choice) ? choice : (bool?)null, Length(vessel));
        }

        /// <summary>Показывать ли переключатель у аппарата (<see cref="LongVessel.ShowSafeTurn"/>).</summary>
        public static bool Shown(Vessel vessel)
        {
            bool choice;
            return LongVessel.ShowSafeTurn(Choices.TryGetValue(vessel.id, out choice) ? choice : (bool?)null, Length(vessel));
        }

        /// <summary>Выбор автора для аппарата.</summary>
        public static void Set(Vessel vessel, bool on)
        {
            Choices[vessel.id] = on;
        }
    }
}
