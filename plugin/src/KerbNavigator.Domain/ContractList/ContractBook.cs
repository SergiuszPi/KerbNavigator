using System;
using System.Collections.Generic;

namespace KerbNavigator.Domain.ContractList
{
    // Пространство имён - не «Contracts»: так называется пространство самой игры, и своё затенило бы его.

    /// <summary>Состояние контракта. Только принятые: предложенные в Центре управления на вкладке не показываются.</summary>
    public enum ContractStatus
    {
        Active,
        Completed,
        Failed,
        Cancelled,
        Expired,
    }

    /// <summary>Отметка задачи контракта.</summary>
    public enum TaskMark
    {
        Open,
        Done,
        Failed,
    }

    /// <summary>Задача контракта. Вложенность - числом: список показывается плоским с отступом.</summary>
    public sealed class ContractTask
    {
        public string Title = "";
        public string Notes = "";
        public TaskMark Mark;
        public int Depth;
        public bool Optional;

        /// <summary>Награда за саму задачу, с поправками стратегий. 0 - за неё отдельно не платят.</summary>
        public double Funds;
        public double Science;
        public double Reputation;
    }

    /// <summary>Снимок одного контракта простыми типами - его собирает плагин из игры.</summary>
    public sealed class ContractCard
    {
        public Guid Id;
        public ContractStatus Status;
        public string Title = "";
        public string Agent = "";
        public string Synopsis = "";
        public string Description = "";
        public string Notes = "";
        public List<ContractTask> Tasks = new List<ContractTask>();

        /// <summary>
        /// Награда за сам контракт - уже с поправками стратегий, как её считает игра. Награды задач отдельно:
        /// 2027-01-01 их складывали в одно число, а задание, которое закрывает находка, столько не платит никогда, и
        /// автор не понял, как считать.
        /// </summary>
        public double Funds;
        public double Advance;
        public double Science;
        public double Reputation;

        /// <summary>Сумма наград всех задач - больше этого за них не получить.</summary>
        public double TaskFunds;
        public double TaskScience;
        public double TaskReputation;

        /// <summary>
        /// Число в строке списка: награда контракта, как «Выполнение» в Центре управления. У туристов она нулевая и всё
        /// лежит в задачах (2026-12-15: карточка показывала пустую стоимость) - тогда сумма задач.
        /// </summary>
        public double ListFunds => Math.Abs(Funds) >= 0.5 ? Funds : TaskFunds;

        /// <summary>Время игры, секунды. 0 - срока нет.</summary>
        public double Deadline;

        /// <summary>Когда закончен - по нему сортируется архив.</summary>
        public double Finished;

        /// <summary>Внутренние имена тел, к которым относится контракт, - из самого контракта и всех его задач.</summary>
        public List<string> Bodies = new List<string>();

        /// <summary>Отмечен звёздочкой. Хранит это сохранение игры, на карточку вкладка ставит перед отбором.</summary>
        public bool Favorite;
    }

    /// <summary>Что показывать в списке и в каком порядке.</summary>
    public static class ContractBook
    {
        /// <summary>
        /// Активные - в том порядке, в каком их отдала игра. С <paramref name="archive"/> за ними
        /// завершённые, свежие первыми. Отмеченные звёздочкой - первыми в своей части списка: выполненный
        /// избранный не поднимается над активными. <paramref name="query"/> - слова через пробел, найтись
        /// должны все, в любом из текстов контракта. <paramref name="bodies"/> - оставить только контракты,
        /// связанные хотя бы с одним из этих тел (2027-01-01, переход из окон запуска); <c>null</c> - все.
        /// </summary>
        public static List<ContractCard> Select(IList<ContractCard> cards, string query, bool archive,
            ICollection<string> bodies = null)
        {
            string[] words = Words(query);
            var starred = new List<ContractCard>();
            var active = new List<ContractCard>();
            var finished = new List<ContractCard>();
            foreach (ContractCard card in cards)
            {
                bool isActive = card.Status == ContractStatus.Active;
                if (!isActive && !archive)
                {
                    continue;
                }
                if (bodies != null && !Relates(card.Bodies, bodies))
                {
                    continue;
                }
                if (words.Length > 0 && !Matches(card, words))
                {
                    continue;
                }
                (!isActive ? finished : card.Favorite ? starred : active).Add(card);
            }

            // List.Sort не сохраняет порядок равных, поэтому ничья решается номером в исходном списке.
            var order = new Dictionary<ContractCard, int>();
            for (int i = 0; i < finished.Count; i++)
            {
                order[finished[i]] = i;
            }
            finished.Sort((a, b) =>
            {
                int byStar = b.Favorite.CompareTo(a.Favorite);
                if (byStar != 0)
                {
                    return byStar;
                }
                int byTime = b.Finished.CompareTo(a.Finished);
                return byTime != 0 ? byTime : order[a].CompareTo(order[b]);
            });

            starred.AddRange(active);
            starred.AddRange(finished);
            return starred;
        }

        /// <summary>Связан ли контракт с этими телами хоть одним своим.</summary>
        public static bool Relates(IList<string> contractBodies, ICollection<string> wanted)
        {
            foreach (string body in contractBodies)
            {
                if (wanted.Contains(body))
                {
                    return true;
                }
            }
            return false;
        }

        private static string[] Words(string query)
        {
            return Fold(query).Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>Регистр и «ё» поиску не важны.</summary>
        private static string Fold(string text)
        {
            return string.IsNullOrEmpty(text) ? "" : text.ToUpperInvariant().Replace('Ё', 'Е');
        }

        private static bool Matches(ContractCard card, string[] words)
        {
            var texts = new List<string> { card.Title, card.Agent, card.Synopsis, card.Description, card.Notes };
            foreach (ContractTask task in card.Tasks)
            {
                texts.Add(task.Title);
                texts.Add(task.Notes);
            }

            // Перевод строки между текстами: слово не должно найтись на их стыке.
            string all = Fold(string.Join("\n", texts.ToArray()));
            foreach (string word in words)
            {
                if (all.IndexOf(word, StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
