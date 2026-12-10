using System;
using System.Globalization;
using System.IO;
using System.Text;
using KerbNavigator.Domain.PathFinder;

namespace KerbNavigator.PathFinder.Export
{
    /// <summary>
    /// Журнал полётов: по строке на каждый завершённый этап - что планировалось
    /// и сколько ушло на самом деле.
    /// <para>
    /// Ради этого плагин и затевался. Числа для стоковых тел выверены
    /// сообществом на тысячах полётов, а для планетных паков они посчитаны и в
    /// игре не проверены никем. Журнал - первые настоящие данные.
    /// </para>
    /// <para>
    /// Дописывается сразу при завершении этапа, а не по кнопке. Этапов за
    /// миссию единицы, так что запись редкая, зато вылет игры не уносит с собой
    /// накопленное. Кнопка в окне только открывает папку.
    /// </para>
    /// <para>
    /// CSV, а не JSON: файл растёт бесконечно, дописывать в конец можно строкой,
    /// а разбирать его будут таблицей.
    /// </para>
    /// </summary>
    public static class MissionLog
    {
        public const string FileName = "flight-log.csv";

        /// <summary>
        /// Разделитель - точка с запятой, а числа с точкой. Так файл
        /// открывается таблицей и в русской локали, где запятая занята под
        /// дробную часть.
        /// </summary>
        private const string Separator = ";";

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        private const string Header =
            "utc;kspVersion;vessel;routeFrom;routeTo;stepIndex;maneuver;body;"
            + "plannedMin;plannedMax;actual;aerobraked";

        public static string Path
        {
            get { return System.IO.Path.Combine(BodyExport.Folder, FileName); }
        }

        /// <summary>
        /// Дописывает строку. Ошибки записи глотаются намеренно: журнал -
        /// побочная функция, и ронять из-за него полёт нельзя.
        /// </summary>
        public static void Append(string vessel, string routeFrom, string routeTo,
            int stepIndex, Step step, double plannedMin, double plannedMax, double actual)
        {
            try
            {
                Directory.CreateDirectory(BodyExport.Folder);
                string path = Path;
                bool fresh = !File.Exists(path);

                var line = new StringBuilder();
                if (fresh)
                {
                    line.AppendLine(Header);
                }

                line.Append(DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", Inv)).Append(Separator);
                line.Append(Csv(Versioning.VersionString)).Append(Separator);
                line.Append(Csv(vessel)).Append(Separator);
                line.Append(Csv(routeFrom)).Append(Separator);
                line.Append(Csv(routeTo)).Append(Separator);
                line.Append(stepIndex.ToString(Inv)).Append(Separator);
                line.Append(Csv(step.Kind.ToString())).Append(Separator);
                line.Append(Csv(step.BodyId)).Append(Separator);
                line.Append(plannedMin.ToString("F1", Inv)).Append(Separator);
                line.Append(plannedMax.ToString("F1", Inv)).Append(Separator);
                line.Append(actual.ToString("F1", Inv)).Append(Separator);
                line.Append(step.Aerobraked ? "1" : "0");
                line.AppendLine();

                // UTF-8 без метки порядка байтов: с ней таблицы и разборщики
                // спотыкаются о первую строку.
                File.AppendAllText(path, line.ToString(), new UTF8Encoding(false));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogWarning(
                    "[KerbNavigator] не удалось дописать журнал полётов: " + e.Message);
            }
        }

        /// <summary>Экранирование по правилам CSV - на случай кавычек в имени корабля.</summary>
        private static string Csv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            if (value.IndexOf('"') < 0 && value.IndexOf(';') < 0
                && value.IndexOf('\n') < 0)
            {
                return value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
