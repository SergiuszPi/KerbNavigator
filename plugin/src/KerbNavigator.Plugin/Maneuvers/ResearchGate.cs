using System;
using System.Collections.Generic;
using System.Text;
using KerbNavigator.Domain.Maneuvers;
using KerbNavigator.Ui;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Что закрыто наукой (2026-11-03, по просьбе автора: функции открываются по мере развития науки, кнопки и
    /// переключатели видны, но заблокированы, а при наведении подсказка - почему и как открыть). Таблица и путь
    /// по дереву - в домене (<see cref="Research"/>), здесь мост к игре и текст подсказки.
    /// <para>
    /// Закрывает только в карьере и научном режиме: в песочнице дерева нет. Узла нет в дереве (его заменил мод) -
    /// функция открыта: иначе игрок никогда бы её не получил. Состояние узлов и текст - раз в секунду и только
    /// пока окно на экране: зовут отсюда отрисовка и Update открытых вкладок.
    /// </para>
    /// </summary>
    internal static class ResearchGate
    {
        private static readonly string[] Hints = new string[Enum.GetValues(typeof(PluginFeature)).Length];
        private static float _at = float.NegativeInfinity;
        private static Game _game;
        private static Lang _lang;
        private static bool _logged;

        /// <summary><c>null</c> - функция открыта; иначе подсказка: почему закрыта и как открыть.</summary>
        public static string Hint(PluginFeature feature)
        {
            float now = Time.unscaledTime;
            if (now - _at >= 1f || now < _at || _game != HighLogic.CurrentGame || _lang != ModLanguage.Current)
            {
                _at = now;
                _game = HighLogic.CurrentGame;
                _lang = ModLanguage.Current;
                bool gated = _game != null && ResearchAndDevelopment.Instance != null
                    && (_game.Mode == Game.Modes.CAREER || _game.Mode == Game.Modes.SCIENCE_SANDBOX);
                foreach (PluginFeature each in Enum.GetValues(typeof(PluginFeature)))
                {
                    Hints[(int)each] = gated ? HintFor(Research.TechOf(each)) : null;
                }
            }
            return Hints[(int)feature];
        }

        private static string HintFor(string tech)
        {
            if (ResearchAndDevelopment.GetTechnologyState(tech) == RDTech.State.Available)
            {
                return null;
            }
            string title = Title(tech);
            if (string.IsNullOrEmpty(title))
            {
                return null;
            }
            return string.Format(ManeuverStrings.T("lockWhy"), title) + " " + How(tech);
        }

        /// <summary>Название узла на языке игры: в дереве без Module Manager оно ещё ключ #autoLOC.</summary>
        private static string Title(string tech)
        {
            string title = ResearchAndDevelopment.GetTechnologyTitle(tech);
            return string.IsNullOrEmpty(title) ? title : KSP.Localization.Localizer.Format(title);
        }

        /// <summary>
        /// Как открыть: что изучить по порядку, сколько стоит и сколько науки есть. Дерево не прочиталось - хотя бы
        /// где изучать: почему закрыто, игрок всё равно узнает.
        /// </summary>
        private static string How(string tech)
        {
            try
            {
                Dictionary<string, ResearchNode> tree = Tree();
                List<ResearchNode> path = tree != null ? Research.Path(tree, tech) : null;
                if (path == null || path.Count == 0)
                {
                    return ManeuverStrings.T("lockHow");
                }

                string science = ManeuversTab.Number(ResearchAndDevelopment.Instance.Science, "0");
                string how = path.Count == 1
                    ? string.Format(ManeuverStrings.T("lockNow"), path[0].Cost, science)
                    : string.Format(ManeuverStrings.T("lockPath"), Steps(path), Research.Cost(path), science);

                // Дерево может требовать больше, чем позволяет здание: без улучшения кнопки в нём не будет.
                GameVariables variables = GameVariables.Instance;
                if (variables != null)
                {
                    float limit = variables.GetScienceCostLimit(
                        ScenarioUpgradeableFacilities.GetFacilityLevel(SpaceCenterFacility.ResearchAndDevelopment));
                    foreach (ResearchNode step in path)
                    {
                        if (step.Cost > limit)
                        {
                            how += " " + string.Format(ManeuverStrings.T("lockFacility"), ManeuversTab.Number(limit, "0"));
                            break;
                        }
                    }
                }
                return how;
            }
            catch (Exception e)
            {
                if (!_logged)
                {
                    _logged = true;
                    Debug.LogWarning("[KerbNavigator] дерево технологий не прочиталось: " + e);
                }
                return ManeuverStrings.T("lockHow");
            }
        }

        /// <summary>Узлы дерева игры с нынешним состоянием; не загружено - <c>null</c>.</summary>
        private static Dictionary<string, ResearchNode> Tree()
        {
            RDTechTree assets = AssetBase.RnDTechTree;
            ProtoRDNode[] nodes = assets != null ? assets.GetTreeNodes() : null;
            if (nodes == null || nodes.Length == 0)
            {
                return null;
            }

            var tree = new Dictionary<string, ResearchNode>();
            foreach (ProtoRDNode node in nodes)
            {
                string id = node.tech.techID;
                var entry = new ResearchNode
                {
                    Id = id,
                    Title = Title(id),
                    Cost = node.tech.scienceCost,
                    Researched = ResearchAndDevelopment.GetTechnologyState(id) == RDTech.State.Available,
                    AnyParent = node.AnyParentToUnlock,
                };
                foreach (ProtoRDNode parent in node.parents)
                {
                    entry.Parents.Add(parent.tech.techID);
                }
                tree[id] = entry;
            }
            return tree;
        }

        /// <summary>«Точная инженерия (160) → Беспилотные технологии (300)».</summary>
        private static string Steps(List<ResearchNode> path)
        {
            var text = new StringBuilder();
            foreach (ResearchNode step in path)
            {
                if (text.Length > 0)
                {
                    text.Append(" → ");
                }
                text.Append(step.Title).Append(" (").Append(step.Cost).Append(')');
            }
            return text.ToString();
        }
    }
}
