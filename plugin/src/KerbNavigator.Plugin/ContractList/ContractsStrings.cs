using System.Collections.Generic;
using KerbNavigator.Ui;

namespace KerbNavigator.ContractList
{
    /// <summary>
    /// Строки вкладки Contracts на десяти языках окна. Поля вместо ключей: пропущенный перевод не
    /// соберётся, а двойного ключа, который бросает только в игре, быть не может.
    /// </summary>
    internal sealed class ContractsStrings
    {
        public string Search, Archive, Name, Reward, NoActive, NothingFound, CareerOnly, Loading;
        public string Tasks, Optional, Funds, Advance, Science, Reputation, Deadline;
        public string Completed, Failed, Cancelled, Expired, Close, ForContract, ForTasks;
        public string Only, WithMoons, ShowAll, Tip;

        /// <summary>Надпись над списком, отобранным по телу.</summary>
        public string OnlyBody(string body, bool moons)
        {
            return string.Format(Only, Place(body, moons));
        }

        /// <summary>Подсказка значка контрактов в окнах запуска.</summary>
        public string ShowTip(string body, bool moons)
        {
            return string.Format(Tip, Place(body, moons));
        }

        private string Place(string body, bool moons)
        {
            return moons ? string.Format(WithMoons, body) : body;
        }

        public static ContractsStrings Current
        {
            get
            {
                ContractsStrings found;
                return All.TryGetValue(ModLanguage.Current, out found) ? found : All[Lang.English];
            }
        }

        private static readonly Dictionary<Lang, ContractsStrings> All = new Dictionary<Lang, ContractsStrings>
        {
            { Lang.English, new ContractsStrings {
                Search = "Search:", Archive = "Show archive", Name = "Contract", Reward = "Funds",
                NoActive = "No active contracts.", NothingFound = "Nothing found.",
                CareerOnly = "Contracts exist only in career mode.", Loading = "The game is still loading contracts.",
                Tasks = "Objectives", Optional = "optional", Funds = "Funds", Advance = "Advance",
                Science = "Science", Reputation = "Reputation", Deadline = "Deadline",
                Completed = "Completed", Failed = "Failed", Cancelled = "Cancelled", Expired = "Expired", Close = "Close", ForContract = "For the contract", ForTasks = "For objectives, up to",
                Only = "Shown: {0}", WithMoons = "{0} and moons", ShowAll = "All contracts", Tip = "Contracts: {0}",
            } },
            { Lang.Russian, new ContractsStrings {
                Search = "Поиск:", Archive = "Показать архив", Name = "Контракт", Reward = "Деньги",
                NoActive = "Активных контрактов нет.", NothingFound = "Ничего не найдено.",
                CareerOnly = "Контракты есть только в режиме карьеры.", Loading = "Игра ещё загружает контракты.",
                Tasks = "Задачи", Optional = "по желанию", Funds = "Деньги", Advance = "Аванс",
                Science = "Наука", Reputation = "Репутация", Deadline = "Срок",
                Completed = "Выполнен", Failed = "Провален", Cancelled = "Отменён", Expired = "Просрочен", Close = "Закрыть", ForContract = "За контракт", ForTasks = "За задачи, до",
                Only = "Показаны: {0}", WithMoons = "{0} и спутники", ShowAll = "Все контракты", Tip = "Контракты: {0}",
            } },
            { Lang.Polish, new ContractsStrings {
                Search = "Szukaj:", Archive = "Pokaż archiwum", Name = "Kontrakt", Reward = "Fundusze",
                NoActive = "Brak aktywnych kontraktów.", NothingFound = "Nic nie znaleziono.",
                CareerOnly = "Kontrakty są tylko w trybie kariery.", Loading = "Gra jeszcze wczytuje kontrakty.",
                Tasks = "Zadania", Optional = "opcjonalne", Funds = "Fundusze", Advance = "Zaliczka",
                Science = "Nauka", Reputation = "Reputacja", Deadline = "Termin",
                Completed = "Wykonany", Failed = "Nieudany", Cancelled = "Anulowany", Expired = "Przeterminowany", Close = "Zamknij", ForContract = "Za kontrakt", ForTasks = "Za zadania, do",
                Only = "Pokazane: {0}", WithMoons = "{0} i księżyce", ShowAll = "Wszystkie kontrakty", Tip = "Kontrakty: {0}",
            } },
            { Lang.German, new ContractsStrings {
                Search = "Suche:", Archive = "Archiv zeigen", Name = "Vertrag", Reward = "Geld",
                NoActive = "Keine aktiven Verträge.", NothingFound = "Nichts gefunden.",
                CareerOnly = "Verträge gibt es nur im Karrieremodus.", Loading = "Das Spiel lädt die Verträge noch.",
                Tasks = "Ziele", Optional = "optional", Funds = "Geld", Advance = "Vorschuss",
                Science = "Wissenschaft", Reputation = "Ruf", Deadline = "Frist",
                Completed = "Erfüllt", Failed = "Gescheitert", Cancelled = "Abgebrochen", Expired = "Abgelaufen", Close = "Schließen", ForContract = "Für den Vertrag", ForTasks = "Für Ziele, bis zu",
                Only = "Gezeigt: {0}", WithMoons = "{0} und Monde", ShowAll = "Alle Verträge", Tip = "Verträge: {0}",
            } },
            { Lang.French, new ContractsStrings {
                Search = "Recherche :", Archive = "Afficher les archives", Name = "Contrat", Reward = "Fonds",
                NoActive = "Aucun contrat actif.", NothingFound = "Aucun résultat.",
                CareerOnly = "Les contrats n'existent qu'en mode carrière.",
                Loading = "Le jeu charge encore les contrats.",
                Tasks = "Objectifs", Optional = "facultatif", Funds = "Fonds", Advance = "Avance",
                Science = "Science", Reputation = "Réputation", Deadline = "Échéance",
                Completed = "Réussi", Failed = "Échoué", Cancelled = "Annulé", Expired = "Expiré", Close = "Fermer", ForContract = "Pour le contrat", ForTasks = "Pour les objectifs, jusqu'à",
                Only = "Affichés : {0}", WithMoons = "{0} et ses lunes", ShowAll = "Tous les contrats", Tip = "Contrats : {0}",
            } },
            { Lang.Spanish, new ContractsStrings {
                Search = "Buscar:", Archive = "Ver archivo", Name = "Contrato", Reward = "Fondos",
                NoActive = "No hay contratos activos.", NothingFound = "No se encontró nada.",
                CareerOnly = "Los contratos solo existen en el modo carrera.",
                Loading = "El juego aún está cargando los contratos.",
                Tasks = "Objetivos", Optional = "opcional", Funds = "Fondos", Advance = "Anticipo",
                Science = "Ciencia", Reputation = "Reputación", Deadline = "Plazo",
                Completed = "Cumplido", Failed = "Fallido", Cancelled = "Cancelado", Expired = "Vencido", Close = "Cerrar", ForContract = "Por el contrato", ForTasks = "Por objetivos, hasta",
                Only = "Mostrados: {0}", WithMoons = "{0} y sus lunas", ShowAll = "Todos los contratos", Tip = "Contratos: {0}",
            } },
            { Lang.Italian, new ContractsStrings {
                Search = "Cerca:", Archive = "Mostra archivio", Name = "Contratto", Reward = "Fondi",
                NoActive = "Nessun contratto attivo.", NothingFound = "Nessun risultato.",
                CareerOnly = "I contratti esistono solo in modalità carriera.",
                Loading = "Il gioco sta ancora caricando i contratti.",
                Tasks = "Obiettivi", Optional = "facoltativo", Funds = "Fondi", Advance = "Anticipo",
                Science = "Scienza", Reputation = "Reputazione", Deadline = "Scadenza",
                Completed = "Completato", Failed = "Fallito", Cancelled = "Annullato", Expired = "Scaduto", Close = "Chiudi", ForContract = "Per il contratto", ForTasks = "Per gli obiettivi, fino a",
                Only = "Mostrati: {0}", WithMoons = "{0} e lune", ShowAll = "Tutti i contratti", Tip = "Contratti: {0}",
            } },
            { Lang.Portuguese, new ContractsStrings {
                Search = "Buscar:", Archive = "Mostrar arquivo", Name = "Contrato", Reward = "Fundos",
                NoActive = "Nenhum contrato ativo.", NothingFound = "Nada encontrado.",
                CareerOnly = "Os contratos só existem no modo carreira.",
                Loading = "O jogo ainda está carregando os contratos.",
                Tasks = "Objetivos", Optional = "opcional", Funds = "Fundos", Advance = "Adiantamento",
                Science = "Ciência", Reputation = "Reputação", Deadline = "Prazo",
                Completed = "Cumprido", Failed = "Falhou", Cancelled = "Cancelado", Expired = "Expirado", Close = "Fechar", ForContract = "Pelo contrato", ForTasks = "Pelos objetivos, até",
                Only = "Exibidos: {0}", WithMoons = "{0} e luas", ShowAll = "Todos os contratos", Tip = "Contratos: {0}",
            } },
            { Lang.Japanese, new ContractsStrings {
                Search = "検索:", Archive = "アーカイブも表示", Name = "契約", Reward = "資金",
                NoActive = "進行中の契約はありません。", NothingFound = "見つかりません。",
                CareerOnly = "契約はキャリアモードにしかありません。", Loading = "契約を読み込み中です。",
                Tasks = "目標", Optional = "任意", Funds = "資金", Advance = "前金",
                Science = "サイエンス", Reputation = "評判", Deadline = "期限",
                Completed = "達成", Failed = "失敗", Cancelled = "取消", Expired = "期限切れ", Close = "閉じる", ForContract = "契約の報酬", ForTasks = "目標の報酬（最大）",
                Only = "表示中: {0}", WithMoons = "{0}と衛星", ShowAll = "すべての契約", Tip = "契約: {0}",
            } },
            { Lang.Chinese, new ContractsStrings {
                Search = "搜索:", Archive = "显示存档合同", Name = "合同", Reward = "资金",
                NoActive = "没有进行中的合同。", NothingFound = "没有找到。",
                CareerOnly = "只有生涯模式才有合同。", Loading = "游戏仍在载入合同。",
                Tasks = "目标", Optional = "可选", Funds = "资金", Advance = "预付款",
                Science = "科学点", Reputation = "声望", Deadline = "期限",
                Completed = "已完成", Failed = "已失败", Cancelled = "已取消", Expired = "已过期", Close = "关闭", ForContract = "合同报酬", ForTasks = "目标报酬（最多）",
                Only = "当前显示：{0}", WithMoons = "{0}及其卫星", ShowAll = "全部合同", Tip = "合同：{0}",
            } },
        };
    }
}
