using System;
using System.Collections.Generic;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Зачем поставлен узел (2027-01-01, просьба автора): у поворота плоскости на 13 м/с окно «Выполнить манёвр»
    /// показывало только Δv, и непонятно было, что это за манёвр. Узлы, поставленные кнопками мода, помнятся по
    /// аппарату и моменту. Только в памяти: после перезапуска игры надписи у старых узлов нет.
    /// </summary>
    internal static class NodeNotes
    {
        /// <summary>Узел, сдвинутый игроком дальше этого, - уже другой, секунды.</summary>
        private const double Same = 1.0;

        private struct Note
        {
            public Guid Vessel;
            public double Time;
            public string Key;
            public string Subject;
        }

        private static readonly List<Note> Notes = new List<Note>();

        /// <param name="key">Ключ строки окна.</param>
        /// <param name="subject">Что подставить: имя тела, аппарата или ключ операции.</param>
        public static void Add(Vessel vessel, double time, string key, string subject)
        {
            Notes.RemoveAll(note => note.Vessel == vessel.id && Math.Abs(note.Time - time) < Same);
            Notes.Add(new Note { Vessel = vessel.id, Time = time, Key = key, Subject = subject });
        }

        /// <summary>Надпись первого узла аппарата; <c>false</c> - узла нет или он не наш.</summary>
        public static bool Next(Vessel vessel, out string key, out string subject)
        {
            key = subject = null;
            if (vessel == null || vessel.patchedConicSolver == null || vessel.patchedConicSolver.maneuverNodes.Count == 0)
            {
                return false;
            }
            double time = vessel.patchedConicSolver.maneuverNodes[0].UT;
            foreach (Note note in Notes)
            {
                if (note.Vessel == vessel.id && Math.Abs(note.Time - time) < Same)
                {
                    key = note.Key;
                    subject = note.Subject;
                    return true;
                }
            }
            return false;
        }
    }
}
