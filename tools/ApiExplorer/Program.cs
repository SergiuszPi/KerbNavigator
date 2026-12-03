using System.Reflection;

// Инспектор API KSP. Читает метаданные сборок БЕЗ их исполнения -
// MetadataLoadContext именно для этого и сделан.

// Путь к игре - из переменной окружения KSPRoot, как у сборки плагина, а не
// правкой этого файла. Без неё - стандартный путь Steam.
var kspRoot = Environment.GetEnvironmentVariable("KSPRoot");
if (string.IsNullOrEmpty(kspRoot))
    kspRoot = @"C:\Program Files (x86)\Steam\steamapps\common\Kerbal Space Program";
var managed = Path.Combine(kspRoot, "KSP_x64_Data", "Managed");
var files = Directory.GetFiles(managed, "*.dll");
PathAssemblyResolver resolver = new PathAssemblyResolver(files);
var mlc = new MetadataLoadContext(resolver, "mscorlib");

// Первый аргумент может быть путём к сборке: --asm <путь>.
// Иначе смотрим Assembly-CSharp - основной код игры.
string asmPath = Path.Combine(managed, "Assembly-CSharp.dll");
var argList = new List<string>(args);

int asmFlag = argList.IndexOf("--asm");
if (asmFlag >= 0 && asmFlag + 1 < argList.Count)
{
    asmPath = argList[asmFlag + 1];
    argList.RemoveRange(asmFlag, 2);

    // Зависимости мода лежат рядом с ним, а не в Managed.
    var all = new List<string>(files);
    string modDir = Path.GetDirectoryName(asmPath);
    if (modDir != null) all.AddRange(Directory.GetFiles(modDir, "*.dll"));
    resolver = new PathAssemblyResolver(all);
    mlc = new MetadataLoadContext(resolver, "mscorlib");
}

// Тело метода: что вызывает он и кто вызывает его. См. IlCalls.
IlCalls.Raw = argList.Remove("--raw");
IlCalls.Ops = argList.Remove("--ops");
int callsFlag = argList.IndexOf("--calls");
if (callsFlag >= 0 && callsFlag + 1 < argList.Count)
{
    IlCalls.Calls(asmPath, argList[callsFlag + 1]);
    return;
}

int callersFlag = argList.IndexOf("--callers");
if (callersFlag >= 0 && callersFlag + 1 < argList.Count)
{
    IlCalls.Callers(asmPath, argList[callersFlag + 1]);
    return;
}

// Закрытые члены тоже: обработчики кнопок игры обычно private, а именно в
// них видно, как игра сама делает то, что нужно повторить.
bool withPrivate = argList.Remove("--private");

var asm = mlc.LoadFromAssemblyPath(asmPath);
Console.WriteLine($"# сборка: {Path.GetFileName(asmPath)}\n");

string[] wanted = argList.Count > 0
    ? argList.ToArray()
    : new[] { "KSPAddon", "FlightGlobals", "CelestialBody", "PQS", "Orbit" };

foreach (var name in wanted)
{
    var type = asm.GetTypes().FirstOrDefault(t => t.Name == name);
    if (type == null)
    {
        Console.WriteLine($"=== {name}: НЕ НАЙДЕН ===");
        continue;
    }

    Console.WriteLine($"=== {type.FullName} : {type.BaseType?.Name} ===");

    // Атрибуты типа - например [KSPScenario(...)] со сценами, где модуль живёт.
    // Перечисления печатаются числами: GameScenes смотреть тем же инспектором.
    foreach (var attr in type.GetCustomAttributesData())
    {
        var attrArgs = string.Join(", ", attr.ConstructorArguments.Select(a =>
            a.Value is IReadOnlyCollection<CustomAttributeTypedArgument> list
                ? "[" + string.Join(", ", list.Select(x => x.Value)) + "]"
                : a.Value?.ToString()));
        Console.WriteLine($"  [{attr.AttributeType.Name}({attrArgs})]");
    }

    // Вложенные перечисления - например KSPAddon.Startup
    foreach (var nested in type.GetNestedTypes().Where(n => n.IsEnum))
    {
        var names = string.Join(", ", nested.GetFields()
            .Where(f => f.IsLiteral)
            .Select(f => f.Name));
        Console.WriteLine($"  enum {nested.Name}: {names}");
    }

    // Конструкторы - важно для атрибутов
    foreach (var ctor in type.GetConstructors())
    {
        var ps = string.Join(", ", ctor.GetParameters()
            .Select(p => $"{Short(p.ParameterType)} {p.Name}"));
        Console.WriteLine($"  ctor({ps})");
    }

    var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static
                | BindingFlags.DeclaredOnly;
    if (withPrivate) flags |= BindingFlags.NonPublic;

    // У констант - значение: у перечисления оно нужно, чтобы опознать число,
    // которое метод игры кладёт на стек перед вызовом (--calls).
    var members = type.GetFields(flags)
        .Where(f => !f.Name.Contains('<'))
        .Select(f => (Kind: "поле", f.Name, Type: Short(f.FieldType), Stat: f.IsStatic, Open: f.IsPublic,
            Value: f.IsLiteral ? " = " + f.GetRawConstantValue() : ""))
        .Concat(type.GetProperties(flags).Select(p => (Kind: "свойство", p.Name, Type: Short(p.PropertyType),
            Stat: p.GetMethod?.IsStatic ?? false, Open: p.GetMethod?.IsPublic ?? false, Value: "")))
        .OrderBy(m => m.Name)
        .ToList();

    foreach (var m in members)
    {
        Console.WriteLine($"  {(m.Open ? "" : "private ")}{(m.Stat ? "static " : "")}{m.Kind,-9} {m.Name,-32} {m.Type}{m.Value}");
    }

    foreach (var meth in type.GetMethods(flags)
                 .Where(x => !x.IsSpecialName)
                 .OrderBy(x => x.Name))
    {
        var ps = string.Join(", ", meth.GetParameters()
            .Select(p => $"{Short(p.ParameterType)} {p.Name}"));
        Console.WriteLine($"  {(meth.IsPublic ? "" : "private ")}{(meth.IsStatic ? "static " : "")}метод    {meth.Name}({ps}) -> {Short(meth.ReturnType)}");
    }
    Console.WriteLine();
}

static string Short(Type t)
{
    if (t == null) return "?";
    if (t.IsGenericType)
    {
        var args = string.Join(", ", t.GetGenericArguments().Select(Short));
        var baseName = t.Name.Split('`')[0];
        return $"{baseName}<{args}>";
    }
    return t.Name;
}
