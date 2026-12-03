using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using KerbNavigator.Domain.PathFinder;

namespace KerbNavigator.PathFinder.Export
{
    /// <summary>
    /// Выгрузка характеристик тел в JSON - правда из игры для сверки с
    /// расчётными данными сайта.
    /// <para>
    /// Выгружаются только те величины, которые игра знает точно: радиусы,
    /// гравитационные параметры, сферы влияния, атмосферы, орбиты, рельеф.
    /// Плюс ПОСЧИТАННЫЕ Δv, если задан источник: их у игры нет, они наши,
    /// и выгружаются ровно ради сверки с картой и с формулами сайта.
    /// </para>
    /// <para>
    /// JSON собирается вручную, без Newtonsoft: полей полтора десятка, а
    /// лишняя зависимость в моде - это лишний файл, который пользователь
    /// должен установить.
    /// </para>
    /// </summary>
    public static class BodyExport
    {
        /// <summary>
        /// Разделитель дробной части в игре зависит от языка интерфейса.
        /// У русской локализации это запятая, и JSON получился бы битым -
        /// поэтому везде принудительно инвариантная культура.
        /// </summary>
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        /// <summary>
        /// Источник Δv для выгрузки. Если задан, в файл попадают и посчитанные
        /// значения - ради них всё и затевалось: сравнить расчёт по данным
        /// игры со стоковой картой и с формулами сайта.
        /// </summary>
        public static IDeltaVSource DeltaV { get; set; }

        /// <summary>
        /// Второй источник, считающий всё сам. Его значения кладутся рядом в
        /// раздел "dvComputed" - без них сверка с картой сравнивала бы карту
        /// саму с собой и всегда показывала бы идеальное совпадение.
        /// </summary>
        public static IDeltaVSource DeltaVComputed { get; set; }

        /// <summary>
        /// Язык интерфейса игры. Публичной статистики по языкам KSP не
        /// существует, и это единственный способ узнать, на чём реально
        /// играют - по выгрузкам, которые пришлют.
        /// </summary>
        public static string GameLanguage { get; set; }

        /// <summary>
        /// Папка с выгрузкой. Общая с журналом полётов, поэтому публичная.
        /// <para>
        /// PluginData - соглашение KSP для данных, которые пишет мод: игра не
        /// пытается разбирать её содержимое как конфигурацию.
        /// </para>
        /// </summary>
        public static string Folder
        {
            get
            {
                return Path.Combine(
                    Path.Combine(KSPUtil.ApplicationRootPath, "GameData"),
                    Path.Combine("KerbNavigator", "PluginData"));
            }
        }

        public static string Write(IBodySet set, string kspVersion, IEnumerable<string> mods)
        {
            string dir = Folder;
            Directory.CreateDirectory(dir);

            string path = Path.Combine(dir, "bodies-truth.json");

            // UTF-8 БЕЗ метки порядка байтов: Encoding.UTF8 добавляет BOM,
            // и JSON.parse на нём падает. Разбирать такой файл умеет не всё.
            var utf8NoBom = new UTF8Encoding(false);
            File.WriteAllText(path, Build(set, kspVersion, mods), utf8NoBom);
            return path;
        }

        public static string Build(IBodySet set, string kspVersion, IEnumerable<string> mods)
        {
            var sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine("  \"source\": \"KerbNavigator plugin (Kerb Path Finder)\",");
            sb.Append("  \"kspVersion\": ").Append(Str(kspVersion)).AppendLine(",");
            sb.Append("  \"bodyCount\": ").Append(set.Bodies.Count).AppendLine(",");
            sb.Append("  \"gameLanguage\": ").Append(Str(GameLanguage)).AppendLine(",");

            sb.Append("  \"homeBody\": ")
              .Append(Str(set.Home != null ? set.Home.Id : null)).AppendLine(",");
            sb.Append("  \"rootBody\": ")
              .Append(Str(set.Root != null ? set.Root.Id : null)).AppendLine(",");

            sb.AppendLine("  \"mods\": [");
            var modList = new List<string>(mods);
            for (int i = 0; i < modList.Count; i++)
            {
                sb.Append("    ").Append(Str(modList[i]));
                sb.AppendLine(i < modList.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ],");

            sb.AppendLine("  \"bodies\": [");
            for (int i = 0; i < set.Bodies.Count; i++)
            {
                AppendBody(sb, set.Bodies[i]);
                sb.AppendLine(i < set.Bodies.Count - 1 ? "," : "");
            }
            sb.AppendLine("  ]");
            sb.Append("}");
            return sb.ToString();
        }

        private static void AppendBody(StringBuilder sb, IBodyData b)
        {
            sb.AppendLine("    {");
            sb.Append("      \"id\": ").Append(Str(b.Id)).AppendLine(",");
            sb.Append("      \"name\": ").Append(Str(b.Name)).AppendLine(",");
            sb.Append("      \"parent\": ").Append(Str(b.ParentId)).AppendLine(",");
            sb.Append("      \"radius\": ").Append(Num(b.Radius)).AppendLine(",");
            sb.Append("      \"gravParameter\": ").Append(Num(b.GravParameter)).AppendLine(",");
            sb.Append("      \"soiRadius\": ").Append(Num(b.SoiRadius)).AppendLine(",");
            sb.Append("      \"atmosphereHeight\": ").Append(Num(b.AtmosphereHeight)).AppendLine(",");
            sb.Append("      \"highestTerrain\": ").Append(Num(b.HighestTerrain)).AppendLine(",");
            sb.Append("      \"lowOrbitAltitude\": ").Append(Num(b.LowOrbitAltitude())).AppendLine(",");
            sb.Append("      \"semiMajorAxis\": ").Append(Num(b.SemiMajorAxis)).AppendLine(",");
            sb.Append("      \"inclination\": ").Append(Num(b.Inclination)).AppendLine(",");
            sb.Append("      \"eccentricity\": ").Append(Num(b.Eccentricity)).AppendLine(",");
            sb.Append("      \"canLand\": ").Append(b.CanLand ? "true" : "false");

            if (DeltaV != null)
            {
                sb.AppendLine(",");
                sb.AppendLine("      \"dv\": {");
                AppendDv(sb, "groundToLow", DeltaV.GroundToLow(b));

                AppendDv(sb, "lowToElliptical", DeltaV.LowToElliptical(b));
                AppendDv(sb, "ellipticalToIntercept", DeltaV.EllipticalToIntercept(b));
                AppendDv(sb, "lowToIntercept", DeltaV.LowToIntercept(b));
                AppendDv(sb, "toKerbolTransfer", DeltaV.ToTransferHub(b));
                AppendDv(sb, "interceptToParentLow", DeltaV.InterceptToParentLow(b));
                AppendDv(sb, "interceptToParentElliptical", DeltaV.InterceptToParentElliptical(b));
                AppendDv(sb, "toKeostationary", DeltaV.ToSynchronous(b));
                // Последним - без запятой.
                sb.Append("        \"planeChange\": ")
                  .Append(Num(DeltaV.PlaneChange(b))).AppendLine();
                sb.Append("      }");

                if (DeltaVComputed != null)
                {
                    sb.AppendLine(",");
                    sb.AppendLine("      \"dvComputed\": {");
                    AppendDv(sb, "groundToLow", DeltaVComputed.GroundToLow(b));
                    AppendDv(sb, "lowToElliptical", DeltaVComputed.LowToElliptical(b));
                    AppendDv(sb, "ellipticalToIntercept", DeltaVComputed.EllipticalToIntercept(b));
                    AppendDv(sb, "lowToIntercept", DeltaVComputed.LowToIntercept(b));
                    AppendDv(sb, "toKerbolTransfer", DeltaVComputed.ToTransferHub(b));
                    AppendDv(sb, "interceptToParentLow", DeltaVComputed.InterceptToParentLow(b));
                    AppendDv(sb, "interceptToParentElliptical", DeltaVComputed.InterceptToParentElliptical(b));
                    AppendDv(sb, "toKeostationary", DeltaVComputed.ToSynchronous(b));
                    sb.Append("        \"planeChange\": ")
                      .Append(Num(DeltaVComputed.PlaneChange(b))).AppendLine();
                    sb.Append("      }");
                }
                sb.AppendLine();
            }
            else
            {
                sb.AppendLine();
            }

            sb.Append("    }");
        }

        /// <summary>Поле Δv, если оно есть у тела. Отсутствующие пропускаются.</summary>
        private static void AppendDv(StringBuilder sb, string name, double? value)
        {
            if (!value.HasValue)
            {
                return;
            }
            sb.Append("        \"").Append(name).Append("\": ")
              .Append(Num(value.Value)).AppendLine(",");
        }

        /// <summary>
        /// Число в JSON. Бесконечность (сфера влияния звезды) в JSON
        /// недопустима - заменяется на null, иначе файл не разберётся.
        /// </summary>
        private static string Num(double value)
        {
            if (double.IsInfinity(value) || double.IsNaN(value))
            {
                return "null";
            }
            return value.ToString("R", Inv);
        }

        private static string Str(string value)
        {
            if (value == null)
            {
                return "null";
            }
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }
    }
}
