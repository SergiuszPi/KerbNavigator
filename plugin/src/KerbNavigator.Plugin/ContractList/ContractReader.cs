using System;
using System.Collections.Generic;
using Contracts;
using KerbNavigator.Domain.ContractList;
using UnityEngine;

namespace KerbNavigator.ContractList
{
    /// <summary>Контракты игры → простые карточки домена. Только чтение: контракт здесь не принять и не отменить.</summary>
    internal static class ContractReader
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>Об одном и том же негодном контракте - одна строка в журнале, а не по строке в секунду.</summary>
        private static readonly HashSet<Guid> Broken = new HashSet<Guid>();

        /// <summary>
        /// Тексты контрактов, уже взятые у игры. Раз в секунду заново собирались все, вместе с архивом
        /// (2026-12-10: 15 активных и 172 завершённых), - и окно с этой вкладкой таскалось рывками.
        /// Тексты и награды теперь читаются один раз за показ; заново - только по событию игры.
        /// </summary>
        private static readonly Dictionary<Guid, ContractCard> Cache = new Dictionary<Guid, ContractCard>();

        /// <summary>
        /// Тела контракта: собираются раз - они у контракта не меняются. Окнам запуска они нужны каждую игровую
        /// секунду, чтобы не обходить поля заново.
        /// </summary>
        private static readonly Dictionary<Guid, List<string>> BodyCache = new Dictionary<Guid, List<string>>();

        public static void Forget()
        {
            Cache.Clear();
            BodyCache.Clear();
        }

        /// <summary>Контракты есть только в карьере.</summary>
        public static bool Career
        {
            get { return HighLogic.CurrentGame != null && HighLogic.CurrentGame.Mode == Game.Modes.CAREER; }
        }

        /// <summary><c>false</c> - игра контракты ещё не загрузила.</summary>
        public static bool Ready
        {
            get { return ContractSystem.Instance != null && ContractSystem.loaded; }
        }

        /// <summary>
        /// Тела принятых и ещё не законченных контрактов, по списку на контракт, - для значка у планеты в окнах
        /// запуска (2027-01-01). Не карьера или игра контракты ещё не загрузила - пусто.
        /// </summary>
        public static List<List<string>> ActiveBodies()
        {
            var result = new List<List<string>>();
            if (!Career || !Ready || ContractSystem.Instance.Contracts == null)
            {
                return result;
            }

            foreach (Contract contract in ContractSystem.Instance.Contracts)
            {
                if (contract == null || contract.ContractState != Contract.State.Active)
                {
                    continue;
                }

                try
                {
                    result.Add(Bodies(contract));
                }
                catch (Exception e)
                {
                    Report(contract, e);
                }
            }
            return result;
        }

        public static List<ContractCard> Read(bool archive)
        {
            var cards = new List<ContractCard>();
            ContractSystem system = ContractSystem.Instance;
            if (system == null)
            {
                return cards;
            }

            Add(cards, system.Contracts);
            if (archive)
            {
                Add(cards, system.ContractsFinished);
            }
            return cards;
        }

        private static void Add(List<ContractCard> cards, List<Contract> contracts)
        {
            if (contracts == null)
            {
                return;
            }

            foreach (Contract contract in contracts)
            {
                ContractStatus status;
                if (contract == null || !Accepted(contract.ContractState, out status))
                {
                    continue;
                }

                try
                {
                    ContractCard card;
                    if (!Cache.TryGetValue(contract.ContractGuid, out card) || card.Status != status)
                    {
                        card = Card(contract, status);
                        Cache[contract.ContractGuid] = card;
                    }
                    else if (status == ContractStatus.Active)
                    {
                        card.Deadline = contract.DateDeadline;
                        card.Tasks = Tasks(contract);
                    }
                    cards.Add(card);
                }
                catch (Exception e)
                {
                    // Контракты пишут и чужие моды: один сломанный не должен прятать остальные.
                    Report(contract, e);
                }
            }
        }

        private static void Report(Contract contract, Exception e)
        {
            if (Broken.Add(contract.ContractGuid))
            {
                Debug.LogWarning(Tag + " контракт " + contract.GetType().Name + " не прочитан: " + e);
            }
        }

        /// <summary>Внутренние имена тел из самого контракта и из всех его задач.</summary>
        private static List<string> Bodies(Contract contract)
        {
            List<string> names;
            if (BodyCache.TryGetValue(contract.ContractGuid, out names))
            {
                return names;
            }

            var bodies = new List<CelestialBody>();
            ReferencedValues<CelestialBody>.Collect(contract, bodies);
            foreach (ContractParameter parameter in contract.AllParameters)
            {
                ReferencedValues<CelestialBody>.Collect(parameter, bodies);
            }

            names = new List<string>(bodies.Count);
            foreach (CelestialBody body in bodies)
            {
                names.Add(body.bodyName);
            }
            BodyCache[contract.ContractGuid] = names;
            return names;
        }

        /// <summary>Предложенные, отклонённые и отозванные игрок не брал - их в списке нет.</summary>
        private static bool Accepted(Contract.State state, out ContractStatus status)
        {
            switch (state)
            {
                case Contract.State.Active: status = ContractStatus.Active; return true;
                case Contract.State.Completed: status = ContractStatus.Completed; return true;
                case Contract.State.Failed: status = ContractStatus.Failed; return true;
                case Contract.State.Cancelled: status = ContractStatus.Cancelled; return true;
                case Contract.State.DeadlineExpired: status = ContractStatus.Expired; return true;
                default: status = ContractStatus.Active; return false;
            }
        }

        private static ContractCard Card(Contract contract, ContractStatus status)
        {
            var card = new ContractCard
            {
                Id = contract.ContractGuid,
                Status = status,
                Title = contract.Title ?? "",
                Agent = contract.Agent != null ? contract.Agent.Title ?? "" : "",
                Synopsis = contract.Synopsys ?? "",
                Description = contract.Description ?? "",
                Notes = contract.Notes ?? "",
                Deadline = status == ContractStatus.Active ? contract.DateDeadline : 0,
                Finished = contract.DateFinished,
                Bodies = Bodies(contract),
            };

            CurrencyModifierQuery reward = Reward(contract.FundsCompletion, contract.ScienceCompletion,
                contract.ReputationCompletion);
            card.Funds = reward.GetTotal(Currency.Funds);
            card.Science = reward.GetTotal(Currency.Science);
            card.Reputation = reward.GetTotal(Currency.Reputation);

            // 2026-12-15: у туристических контрактов награда лежит в параметрах (по одной на туриста), а
            // в самом контракте 0. AllParameters обходит дерево целиком.
            double funds = 0;
            float science = 0f;
            float reputation = 0f;
            foreach (ContractParameter parameter in contract.AllParameters)
            {
                funds += parameter.FundsCompletion;
                science += parameter.ScienceCompletion;
                reputation += parameter.ReputationCompletion;
            }
            CurrencyModifierQuery tasks = Reward(funds, science, reputation);
            card.TaskFunds = tasks.GetTotal(Currency.Funds);
            card.TaskScience = tasks.GetTotal(Currency.Science);
            card.TaskReputation = tasks.GetTotal(Currency.Reputation);

            card.Advance = CurrencyModifierQuery.RunQuery(TransactionReasons.ContractAdvance,
                (float)contract.FundsAdvance, 0f, 0f).GetTotal(Currency.Funds);

            card.Tasks = Tasks(contract);
            return card;
        }

        /// <summary>Как в Центре управления: награда с поправками действующих стратегий.</summary>
        private static CurrencyModifierQuery Reward(double funds, float science, float reputation)
        {
            return CurrencyModifierQuery.RunQuery(TransactionReasons.ContractReward, (float)funds, science,
                reputation);
        }

        private static List<ContractTask> Tasks(Contract contract)
        {
            var tasks = new List<ContractTask>();
            for (int i = 0; i < contract.ParameterCount; i++)
            {
                AddTask(tasks, contract.GetParameter(i), 0);
            }
            return tasks;
        }

        private static void AddTask(List<ContractTask> tasks, ContractParameter parameter, int depth)
        {
            if (parameter == null)
            {
                return;
            }

            // Задача без названия - служебная; её вложенные показываются на её уровне.
            if (!string.IsNullOrEmpty(parameter.Title))
            {
                CurrencyModifierQuery reward = Reward(parameter.FundsCompletion, parameter.ScienceCompletion,
                    parameter.ReputationCompletion);
                tasks.Add(new ContractTask
                {
                    Funds = reward.GetTotal(Currency.Funds),
                    Science = reward.GetTotal(Currency.Science),
                    Reputation = reward.GetTotal(Currency.Reputation),
                    Title = parameter.Title,
                    Notes = parameter.Notes ?? "",
                    Mark = parameter.State == ParameterState.Complete ? TaskMark.Done
                        : parameter.State == ParameterState.Failed ? TaskMark.Failed : TaskMark.Open,
                    Depth = depth,
                    Optional = parameter.Optional,
                });
                depth++;
            }

            for (int i = 0; i < parameter.ParameterCount; i++)
            {
                AddTask(tasks, parameter.GetParameter(i), depth);
            }
        }
    }
}
