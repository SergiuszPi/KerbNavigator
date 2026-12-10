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

        public static List<ContractCard> Read()
        {
            var cards = new List<ContractCard>();
            ContractSystem system = ContractSystem.Instance;
            if (system == null)
            {
                return cards;
            }

            Add(cards, system.Contracts);
            Add(cards, system.ContractsFinished);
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
                    cards.Add(Card(contract, status));
                }
                catch (Exception e)
                {
                    // Контракты пишут и чужие моды: один сломанный не должен прятать остальные.
                    if (Broken.Add(contract.ContractGuid))
                    {
                        Debug.LogWarning(Tag + " контракт " + contract.GetType().Name + " не прочитан: " + e);
                    }
                }
            }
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
            };

            // Как в Центре управления: награда с поправками действующих стратегий.
            CurrencyModifierQuery reward = CurrencyModifierQuery.RunQuery(TransactionReasons.ContractReward,
                (float)contract.FundsCompletion, contract.ScienceCompletion, contract.ReputationCompletion);
            card.Funds = reward.GetTotal(Currency.Funds);
            card.Science = reward.GetTotal(Currency.Science);
            card.Reputation = reward.GetTotal(Currency.Reputation);
            card.Advance = CurrencyModifierQuery.RunQuery(TransactionReasons.ContractAdvance,
                (float)contract.FundsAdvance, 0f, 0f).GetTotal(Currency.Funds);

            for (int i = 0; i < contract.ParameterCount; i++)
            {
                AddTask(card.Tasks, contract.GetParameter(i), 0);
            }
            return card;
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
                tasks.Add(new ContractTask
                {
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
