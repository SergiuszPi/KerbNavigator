using System;

namespace KerbNavigator.Checks
{
    /// <summary>
    /// Все проверки домена одним прогоном - по разделу на вкладку. Разделы
    /// пришли из двух плагинов вместе с их доменом и печатают итог каждый
    /// сам; здесь - только общий код возврата.
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            int failed = 0;
            failed += PathFinderChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += SpacecraftsChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += AtlasChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += LaunchChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += ManeuverChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += RoverChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += HeliChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += PlaneChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += ToursChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += ContractChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += DiagnosticsChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += AiChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += NewsChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += RatingChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += LanguageChecks.Run() == 0 ? 0 : 1;
            Console.WriteLine();
            failed += HolidayChecks.Run() == 0 ? 0 : 1;

            Console.WriteLine();
            Console.WriteLine(failed == 0 ? "Все разделы зелёные." : "Красных разделов: " + failed);
            return failed == 0 ? 0 : 1;
        }
    }
}
