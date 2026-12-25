using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.Maneuvers
{
    /// <summary>Узел, каким его видно у аппарата: время и величина импульса.</summary>
    public struct NodeStamp
    {
        public readonly double Time;
        public readonly double DeltaV;

        public NodeStamp(double time, double deltaV)
        {
            Time = time;
            DeltaV = deltaV;
        }

        /// <summary>Время до секунды, импульс до 0,5 м/с: поправленный руками - уже другой узел.</summary>
        public bool Same(NodeStamp other)
        {
            return Math.Abs(Time - other.Time) <= 1.0 && Math.Abs(DeltaV - other.DeltaV) <= 0.5;
        }
    }

    /// <summary>Что делать с надписью о построенном узле.</summary>
    public enum NoteState
    {
        Show,

        /// <summary>Выбран другой аппарат: не показывать, но помнить - к своему вернутся.</summary>
        Hide,

        /// <summary>Узла больше нет: забыть.</summary>
        Drop,
    }

    /// <summary>
    /// Держится ли надпись о построенном узле (2026-12-25). Прежде она сбрасывалась только следующим построением,
    /// «Убрать узлы» и сменой сцены: узел убирали или выполняли руками, переключались на соседний аппарат, а надпись
    /// продолжала обещать «узел через…».
    /// </summary>
    public static class NodeNote
    {
        /// <param name="sameVessel">Выбран аппарат, у которого узлы строились.</param>
        /// <param name="named">Узлы, о которых надпись; пусто - не запомнились, надпись остаётся.</param>
        /// <param name="standing">Узлы аппарата сейчас.</param>
        public static NoteState State(bool sameVessel, IList<NodeStamp> named, IList<NodeStamp> standing)
        {
            if (!sameVessel)
            {
                return NoteState.Hide;
            }
            foreach (NodeStamp node in named)
            {
                bool found = false;
                foreach (NodeStamp other in standing)
                {
                    found |= node.Same(other);
                }
                if (!found)
                {
                    return NoteState.Drop;
                }
            }
            return NoteState.Show;
        }
    }
}
