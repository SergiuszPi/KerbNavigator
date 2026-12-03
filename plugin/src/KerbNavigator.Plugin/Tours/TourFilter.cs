using System;
using System.Collections.Generic;
using Contracts;
using FinePrint.Contracts;
using FinePrint.Contracts.Parameters;
using KerbNavigator.Domain.Tours;
using KerbNavigator.Spacecrafts.Bridge;
using UnityEngine;

namespace KerbNavigator.Tours
{
    /// <summary>
    /// Туристы только рядом с домом (просьба 2026-10-30): настройка и снятие
    /// дальних туров с предложения. Ближние туры составляет сама игра - с
    /// правкой <see cref="TourPatch"/>; здесь снимаются те, что предложены до
    /// включения или без правки (нет Harmony). Тур, у которого хоть одна цель
    /// не рядом - не в системе родной планеты и не пролёт или орбита Кербола
    /// над ней, - снимается тем же вызовом, каким игра сама убирает лишние
    /// предложения, - <c>Contract.Withdraw</c>. Правило -
    /// <see cref="HomeTours"/>, настройка - в сохранении
    /// (<see cref="KerbSpaceCraftsFinderScenario.HomeTours"/>).
    /// <para>
    /// Без правки цели выбирает <c>TourismContract.PossibleBodies</c> как
    /// есть: у тура в одну звезду престижа - одно тело из достигнутых
    /// экипажем, в две - планета со спутниками, в три - все достигнутые тела
    /// разом. Отсюда и Минмус с Айком и Мохо в одном туре. Недостачу игра
    /// добирает сама: снятый контракт уходит из списка в следующем кадре, и на
    /// его место сразу выставляется новый
    /// (<c>ContractSystem.UpdateContracts</c> → <c>requireRefresh</c>).
    /// </para>
    /// <para>
    /// Снять, а не отклонить: отклонение (<c>Decline</c>) стоит репутации -
    /// <c>CareerParams.RepLossDeclined</c>. Снятие бесплатно, а пока игрок
    /// контракт не видел, не трогает и вес туризма в выборе контрактов: его
    /// игра режет только за снятые просмотренные (−1) и прочитанные (−2).
    /// Поэтому новое предложение снимается прямо в <c>onOffered</c>, до
    /// первого показа. Принятый тур не трогается никогда.
    /// </para>
    /// <para>
    /// Один на весь запуск игры: подписки ставит и снимает хозяин окна, он же
    /// зовёт <see cref="Update"/>. В редакторе модуля сохранения нет, и фильтр
    /// там спит: предложенное за это время он снимет при загрузке контрактов
    /// в следующей сцене - тоже до показа.
    /// </para>
    /// </summary>
    internal static class TourFilter
    {
        private const string Tag = "[KerbNavigator]";

        /// <summary>
        /// Подписчик событий игры - объект, а не статические методы:
        /// <c>EventData.Add</c> пишет имя типа подписчика как
        /// <c>Delegate.Target.GetType()</c> без проверки на <c>null</c>, и
        /// статический метод уронил бы подписку (найдено инспектором,
        /// <c>EventVoid+EvtDelegate..ctor</c>).
        /// </summary>
        private sealed class Listener
        {
            public void Offered(Contract contract)
            {
                OnOffered(contract);
            }

            public void Loaded()
            {
                OnContractsLoaded();
            }
        }

        private static readonly Listener Events = new Listener();

        private static bool _attached;

        /// <summary>
        /// Пройти по всем предложениям: контракты загрузились или фильтр
        /// включили. Проходит Update - когда есть и контракты, и настройка.
        /// </summary>
        private static bool _sweepPending;

        /// <summary>Сколько туров снято с запуска игры - строка в меню настроек.</summary>
        public static int Withdrawn { get; private set; }

        /// <summary>
        /// Настройку можно прочесть и сменить: карьера, и модуль сохранения
        /// на месте - космический центр, полёт, центр отслеживания.
        /// </summary>
        public static bool Available
        {
            get
            {
                return KerbSpaceCraftsFinderScenario.Instance != null
                       && HighLogic.CurrentGame != null
                       && HighLogic.CurrentGame.Mode == Game.Modes.CAREER;
            }
        }

        /// <summary>Фильтр включён в этой карьере. Включение сразу проходит по предложениям.</summary>
        public static bool On
        {
            get { return Available && KerbSpaceCraftsFinderScenario.Instance.HomeTours; }
            set
            {
                if (!Available)
                {
                    return;
                }
                KerbSpaceCraftsFinderScenario.Instance.HomeTours = value;
                if (value)
                {
                    _sweepPending = true;
                }
            }
        }

        public static void Attach()
        {
            if (_attached)
            {
                return;
            }
            GameEvents.Contract.onOffered.Add(Events.Offered);
            GameEvents.Contract.onContractsLoaded.Add(Events.Loaded);
            _attached = true;
        }

        public static void Detach()
        {
            if (!_attached)
            {
                return;
            }
            GameEvents.Contract.onOffered.Remove(Events.Offered);
            GameEvents.Contract.onContractsLoaded.Remove(Events.Loaded);
            _attached = false;
        }

        /// <summary>Каждый кадр, из Update хозяина окна.</summary>
        public static void Update()
        {
            // Без настройки - ждать: модуль сохранения мог загрузиться позже
            // контрактов, а в редакторе его нет вовсе.
            if (!_sweepPending || !Available || ContractSystem.Instance == null)
            {
                return;
            }

            _sweepPending = false;
            if (On)
            {
                // Копия: снятие меняет состояние контракта, а список - игра.
                foreach (Contract contract in new List<Contract>(ContractSystem.Instance.Contracts))
                {
                    Check(contract);
                }
            }
        }

        private static void OnContractsLoaded()
        {
            _sweepPending = true;
        }

        /// <summary>
        /// Игра выставила контракт: <c>Contract.Offer</c> из
        /// <c>ContractSystem.GenerateContracts</c>, до записи в список.
        /// Снятие прямо здесь безопасно: состояние игра больше не трогает, а
        /// снятый контракт уберёт из списка сама.
        /// </summary>
        private static void OnOffered(Contract contract)
        {
            try
            {
                if (On)
                {
                    Check(contract);
                }
            }
            catch (Exception e)
            {
                // Упавший фильтр не должен ломать игре выдачу контрактов.
                Debug.LogError(Tag + " фильтр туров: " + e);
            }
        }

        private static void Check(Contract contract)
        {
            if (!(contract is TourismContract) || contract.ContractState != Contract.State.Offered)
            {
                return;
            }

            CelestialBody home = Home;
            if (home == null)
            {
                return;
            }

            // Цели - у каждого туриста свои, на втором уровне параметров;
            // AllParameters обходит дерево целиком. Пролёт и орбита - особо:
            // у Кербола их засчитывает уже выход из сферы влияния Кербина.
            var targets = new List<TourTarget<CelestialBody>>();
            foreach (ContractParameter parameter in contract.AllParameters)
            {
                var destination = parameter as KerbalDestinationParameter;
                if (destination != null && destination.targetBody != null)
                {
                    bool passing = destination.targetType == FlightLog.EntryType.Flyby
                                   || destination.targetType == FlightLog.EntryType.Orbit;
                    targets.Add(new TourTarget<CelestialBody>(destination.targetBody, passing));
                }
            }

            if (HomeTours.Fits(targets, home, Parent))
            {
                return;
            }

            contract.Withdraw();
            Withdrawn++;
            Debug.Log(Tag + " тур снят с предложения: «" + contract.Title + "», цели: " + Names(targets));
        }

        /// <summary>
        /// Тело можно брать в тур: система родной планеты или тело над ней -
        /// для правки выбора тел тура (<see cref="TourPatch"/>). Не знаем, где
        /// дом, - не мешаем игре.
        /// </summary>
        public static bool Near(CelestialBody body)
        {
            CelestialBody home = Home;
            return home == null || HomeTours.Near(body, home, Parent);
        }

        /// <summary>Тела системы родной планеты в порядке игры - для строки целей в меню.</summary>
        public static List<CelestialBody> HomeSystem()
        {
            var result = new List<CelestialBody>();
            CelestialBody home = Home;
            if (home == null || FlightGlobals.Bodies == null)
            {
                return result;
            }

            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                if (body != null && HomeTours.InHomeSystem(body, home, Parent))
                {
                    result.Add(body);
                }
            }
            return result;
        }

        /// <summary>Тело над родной планетой - у стока Кербол; у него туры только пролёт и орбита.</summary>
        public static CelestialBody AboveHome
        {
            get
            {
                CelestialBody home = Home;
                return home != null ? HomeTours.Above(home, Parent) : null;
            }
        }

        /// <summary>Родная планета - та же, что берёт игра для туров.</summary>
        private static CelestialBody Home
        {
            get { return Planetarium.fetch != null ? Planetarium.fetch.Home : null; }
        }

        private static readonly Func<CelestialBody, CelestialBody> Parent = body => body.referenceBody;

        private static string Names(List<TourTarget<CelestialBody>> targets)
        {
            var names = new List<string>(targets.Count);
            foreach (TourTarget<CelestialBody> target in targets)
            {
                if (!names.Contains(target.Body.bodyName))
                {
                    names.Add(target.Body.bodyName);
                }
            }
            return string.Join(", ", names.ToArray());
        }
    }
}
