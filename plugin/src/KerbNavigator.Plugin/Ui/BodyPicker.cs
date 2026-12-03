using System;
using System.Collections.Generic;
using KerbNavigator.Domain.Launch;
using UnityEngine;

namespace KerbNavigator.Ui
{
    /// <summary>
    /// Форма «Откуда - куда» с выбором тела: строка на планету, спутники за
    /// ней. Была у Kerb Window Finder; с 2026-10-29 общая с переходом к
    /// планете у Kerb Maneuvers - у каждой вкладки свой экземпляр.
    /// <para>
    /// Отрисовка только ставит намерения, применяет их <see cref="Apply"/> из
    /// Update - правило окна: всё, что меняет разметку, меняется там.
    /// </para>
    /// <para>
    /// «Откуда» по умолчанию - тело, у которого сейчас аппарат
    /// (<see cref="FollowVessel"/>, 2026-11-01).
    /// </para>
    /// </summary>
    internal sealed class BodyPicker
    {
        private const float RowHeight = 26f;
        private const float Gap = 4f;

        /// <summary>Тел в строке выбора: планета и её спутники; у Джула строка продолжается ниже.</summary>
        private const int Columns = 4;

        public enum Field
        {
            None,
            From,
            To,
        }

        private List<List<string>> _lines = new List<List<string>>();
        private Field? _pendingOpen;
        private string _pendingPick;
        private string _pendingTarget;
        private bool _originPicked;

        /// <summary>
        /// Тело, у которого был аппарат, когда «Откуда» в последний раз шло за
        /// ним. <c>null</c> - с начала сцены ещё ни разу.
        /// </summary>
        private string _followed;

        /// <summary>Тело отлёта. Меняется только из Update.</summary>
        public string Origin { get; set; }

        /// <summary>Цель. Меняется только из Update.</summary>
        public string Target { get; set; }

        /// <summary>Какой выбор раскрыт под формой.</summary>
        public Field Open { get; private set; }

        /// <summary>
        /// Строки выбора тела: светило и каждая планета начинают свою строку,
        /// спутники идут за планетой. Не влезли - продолжают следующую строку с
        /// пустой первой клеткой, под своими соседями.
        /// </summary>
        public void SetBodies(List<string> order, Dictionary<string, int> depths)
        {
            _lines = new List<List<string>>();
            foreach (string id in order)
            {
                int depth;
                depths.TryGetValue(id, out depth);
                if (depth <= 1 || _lines.Count == 0)
                {
                    _lines.Add(new List<string> { id });
                    continue;
                }

                List<string> line = _lines[_lines.Count - 1];
                if (line.Count >= Columns)
                {
                    line = new List<string> { null };
                    _lines.Add(line);
                }
                line.Add(id);
            }
        }

        /// <summary>Цель - из отрисовки, например кликом по строке списка: применится в Update.</summary>
        public void PickTarget(string id)
        {
            _pendingTarget = id;
        }

        /// <summary>Раскрыть или свернуть выбор - из отрисовки своей кнопкой формы: применится в Update.</summary>
        public void Request(Field field)
        {
            _pendingOpen = field;
        }

        /// <summary>Свернуть выбор - из Update.</summary>
        public void Collapse()
        {
            Open = Field.None;
        }

        /// <summary>
        /// «Откуда» по умолчанию - тело, на орбите которого сейчас аппарат
        /// (2026-11-01, по просьбе автора): Kerb Window Finder начинал с родной
        /// планеты, а переход к планете у Kerb Maneuvers брал тело аппарата раз
        /// за игру - у Дюны в обоих стоял Кербин. Аппарат перешёл к другому
        /// телу, игрок переключился на аппарат у другого тела, сменилась сцена -
        /// «Откуда» идёт за аппаратом; выбор игрока держится, пока тело то же.
        /// Вне полёта аппарата нет - родная планета.
        /// <para>
        /// Аппарат на орбите светила «Откуда» не трогает: от светила окон нет,
        /// а планета, от которой он летит, нужна «Исправить траекторию». «Куда»
        /// совпало с новым «Откуда» - долетели: «Куда» пустеет, вместо «одно и
        /// то же тело» - «выберите цель».
        /// </para>
        /// Из Update. <c>true</c> - «Откуда» изменилось.
        /// </summary>
        public bool FollowVessel(Dictionary<string, LaunchBody> bodies)
        {
            bool star;
            string body = Here(out star);
            if (body == null || body == _followed)
            {
                return false;
            }

            _followed = body;
            if (star || body == Origin || !bodies.ContainsKey(body))
            {
                return false;
            }
            Origin = body;
            if (Target == body)
            {
                Target = null;
            }
            return true;
        }

        /// <summary>
        /// Пара от другой вкладки - как выбор игрока: «Откуда» по аппарату её
        /// не перебивает, пока аппарат у того же тела. Из Update.
        /// </summary>
        public void Choose(string origin, string target)
        {
            bool star;
            string body = Here(out star);
            if (body != null)
            {
                _followed = body;
            }
            Origin = origin;
            Target = target;
            Open = Field.None;
        }

        /// <summary>
        /// Смена сцены - «Откуда» снова ставится по аппарату: выбор, сделанный
        /// в ангаре без аппарата, к аппарату в полёте не относится.
        /// </summary>
        public void Refollow()
        {
            _followed = null;
        }

        /// <summary>Выход в главное меню - конец игры: выбор забывается целиком.</summary>
        public void Clear()
        {
            Origin = null;
            Target = null;
            Open = Field.None;
            _followed = null;
            _originPicked = false;
        }

        /// <summary>
        /// Игрок сам выбрал «Откуда» с прошлого вопроса; вопрос сбрасывает ответ. Аппарат и другая
        /// вкладка сюда не считаются. Нужен Kerb Window Finder: такой выбор выключает «Показать окна от
        /// Кербина» (2026-11-04). Из Update.
        /// </summary>
        public bool TakeOriginPick()
        {
            bool picked = _originPicked;
            _originPicked = false;
            return picked;
        }

        /// <summary>
        /// Тело, у которого сейчас аппарат: в полёте - тело активного аппарата
        /// (<paramref name="star"/> - светило), вне полёта - родная планета.
        /// <c>null</c> - не узнать: в полёте аппарата ещё нет.
        /// </summary>
        private static string Here(out bool star)
        {
            CelestialBody body;
            if (HighLogic.LoadedSceneIsFlight)
            {
                Vessel vessel = FlightGlobals.ActiveVessel;
                body = vessel != null ? vessel.mainBody : null;
            }
            else
            {
                body = FlightGlobals.GetHomeBody();
            }
            star = body != null && (body.referenceBody == null || body.referenceBody == body);
            return body != null ? body.bodyName : null;
        }

        /// <summary>Применить намерения отрисовки. <c>true</c> - выбор или раскрытие изменились.</summary>
        public bool Apply()
        {
            bool changed = false;
            if (_pendingOpen.HasValue)
            {
                Open = Open == _pendingOpen.Value ? Field.None : _pendingOpen.Value;
                _pendingOpen = null;
                changed = true;
            }

            if (_pendingPick != null)
            {
                if (Open == Field.From)
                {
                    Origin = _pendingPick;
                    _originPicked = true;
                }
                else if (Open == Field.To)
                {
                    Target = _pendingPick;
                }
                Open = Field.None;
                _pendingPick = null;
                changed = true;
            }

            if (_pendingTarget != null)
            {
                Target = _pendingTarget;
                _pendingTarget = null;
                Open = Field.None;
                changed = true;
            }
            return changed;
        }

        /// <summary>Строка формы: «Откуда» и «Куда» - кнопками с названием тела.</summary>
        public void DrawForm(float width, float buttonWidth, WindowStyles styles, Func<string, string> name,
            string from, string to)
        {
            DrawForm(width, buttonWidth, styles, name, from, to, Origin, Target);
        }

        /// <summary>
        /// То же, но кнопки показывают заданные тела, а не выбор игрока: у Kerb Window Finder при
        /// включённом «Показать окна от Кербина» (2026-11-04).
        /// </summary>
        public void DrawForm(float width, float buttonWidth, WindowStyles styles, Func<string, string> name,
            string from, string to, string shownOrigin, string shownTarget)
        {
            GUILayout.BeginHorizontal(GUILayout.Width(width));
            GUILayout.Label(from, styles.Label, GUILayout.ExpandWidth(false));
            if (GUILayout.Button(shownOrigin != null ? name(shownOrigin) : "-", styles.Button, GUILayout.Width(buttonWidth)))
            {
                Request(Field.From);
            }
            GUILayout.Space(12f);
            GUILayout.Label(to, styles.Label, GUILayout.ExpandWidth(false));
            if (GUILayout.Button(shownTarget != null ? name(shownTarget) : "-", styles.Button, GUILayout.Width(buttonWidth)))
            {
                Request(Field.To);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        /// <summary>Раскрытый выбор тела - если раскрыт: строка на планету, спутники за ней.</summary>
        public void DrawPanel(float width, WindowStyles styles, Func<string, string> name)
        {
            DrawPanel(width, styles, name, Origin, Target);
        }

        /// <summary>То же, но подсвечено заданное тело, а не выбор игрока, - как кнопки формы.</summary>
        public void DrawPanel(float width, WindowStyles styles, Func<string, string> name,
            string shownOrigin, string shownTarget)
        {
            if (Open == Field.None)
            {
                return;
            }

            string current = Open == Field.From ? shownOrigin : shownTarget;
            float inner = width - styles.Panel.padding.left - styles.Panel.padding.right;
            float cell = (inner - Gap * (Columns - 1)) / Columns;

            GUILayout.BeginVertical(styles.Panel, GUILayout.Width(width));
            foreach (List<string> line in _lines)
            {
                GUILayout.BeginHorizontal();
                for (int i = 0; i < line.Count; i++)
                {
                    if (i > 0)
                    {
                        GUILayout.Space(Gap);
                    }

                    string id = line[i];
                    if (id == null)
                    {
                        GUILayout.Space(cell);
                        continue;
                    }

                    if (GUILayout.Button(name(id), id == current ? styles.BodyItemActive : styles.BodyItem,
                            GUILayout.Width(cell), GUILayout.Height(RowHeight)))
                    {
                        _pendingPick = id;
                    }
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }
    }
}
