using KerbNavigator.Ui;

namespace KerbNavigator.Maneuvers
{
    /// <summary>
    /// Подвкладка, чей автопилот показывается в компактном окне (2026-11-03): посадка,
    /// взлёт, сближение, стыковка, ровер, с 2026-11-04 - «Построить манёвр», пока исполнитель выполняет узел:
    /// отдельного класса у этой подвкладки нет, страница - сама вкладка. Разметка окна одна - у
    /// <see cref="ManeuversTab"/>; подвкладка даёт только свои надписи. Надписи собирает её Update, как и для
    /// основного окна.
    /// </summary>
    internal interface ICompactPage
    {
        /// <summary>Манёвр идёт. У взлёта - и пока исполнитель скругляет орбиту.</summary>
        bool Underway { get; }

        /// <summary>Название в компактном окне.</summary>
        string CompactTitle { get; }

        /// <summary>Настройки одной строкой: взяты при нажатии, на ходу не меняются. У стыковки полей нет: узел цели и до него. У исполнителя: Δv и время работы двигателей.</summary>
        string CompactSettings { get; }

        /// <summary>Что делает автопилот.</summary>
        string CompactStatus { get; }

        /// <summary>«Остановить» компактного окна и подвкладки: одна и та же, только останавливает.</summary>
        void StopUnderway();

        /// <summary>Что можно менять на ходу: у сближения - «Выполнить все этапы», у исполнителя - «Выполнять все узлы подряд». Внутри функции окна.</summary>
        void DrawCompactExtras(float width, WindowStyles styles);
    }
}
