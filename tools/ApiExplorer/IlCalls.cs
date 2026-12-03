#nullable enable
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

/// <summary>
/// Чтение тела метода из IL - без исполнения и без декомпилятора.
/// <para>
/// Метаданные говорят, ЧТО у игры есть; поведение - в телах методов. Ответы на
/// вопросы «работает ли это вне центра отслеживания» и «есть ли суда в центре
/// управления» лежат там же, в Assembly-CSharp.dll, и достаются оттуда точнее,
/// чем перезапуском игры.
/// </para>
/// <para>
/// --calls Тип.Метод   - что метод вызывает, какие поля трогает, какие строки берёт;
/// --callers Тип.Член  - какие методы сборки обращаются к этому члену.
/// </para>
/// </summary>
internal static class IlCalls
{
    private static readonly Dictionary<short, OpCode> OpCodesByValue =
        typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null)!)
            .ToDictionary(o => o.Value);

    /// <summary>
    /// Без схлопывания повторов: нужна точная последовательность - например,
    /// чтобы увидеть, ЧТО передаётся в Object.DestroyImmediate.
    /// </summary>
    public static bool Raw { get; set; }

    /// <summary>Печатать все коды операций, а не только вызовы и поля: --ops.</summary>
    public static bool Ops { get; set; }

    public static void Calls(string asmPath, string target)
    {
        var (typeName, memberName) = Split(target);
        using var pe = new PEReader(File.OpenRead(asmPath));
        var md = pe.GetMetadataReader();
        bool found = false;

        foreach (var (type, method, handle) in Methods(md))
        {
            if (type != typeName || md.GetString(method.Name) != memberName)
            {
                continue;
            }

            found = true;
            Console.WriteLine($"=== {type}.{md.GetString(method.Name)}({Params(md, method)}) ===");
            if (method.RelativeVirtualAddress == 0)
            {
                Console.WriteLine("  (тела нет: абстрактный или внешний метод)");
                continue;
            }

            foreach (string line in Decode(pe, md, method))
            {
                Console.WriteLine("  " + line);
            }
            Console.WriteLine();
        }

        if (!found)
        {
            Console.WriteLine($"=== {target}: НЕ НАЙДЕН ===");
        }
    }

    public static void Callers(string asmPath, string target)
    {
        using var pe = new PEReader(File.OpenRead(asmPath));
        var md = pe.GetMetadataReader();
        var hits = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var (type, method, _) in Methods(md))
        {
            if (method.RelativeVirtualAddress == 0)
            {
                continue;
            }

            try
            {
                if (Decode(pe, md, method).Any(l => l.EndsWith(" " + target, StringComparison.Ordinal)
                                                    || l.Contains(" " + target + "(", StringComparison.Ordinal)))
                {
                    hits.Add($"{type}.{md.GetString(method.Name)}");
                }
            }
            catch (BadImageFormatException)
            {
                // Обфусцированное или битое тело - пропускаем, оно не про нас.
            }
        }

        Console.WriteLine($"=== кто обращается к {target}: {hits.Count} ===");
        foreach (string hit in hits)
        {
            Console.WriteLine("  " + hit);
        }
    }

    private static (string Type, string Member) Split(string target)
    {
        // Конструктор пишется с двумя точками подряд: «Part..ctor». Резать по
        // последней точке нельзя - получился бы тип «Part.» и член «ctor».
        int dot = target.EndsWith("..ctor", StringComparison.Ordinal) ? target.Length - 6
            : target.EndsWith("..cctor", StringComparison.Ordinal) ? target.Length - 7
            : target.LastIndexOf('.');
        if (dot <= 0)
        {
            throw new ArgumentException("Ожидается Тип.Метод: " + target);
        }
        return (target[..dot], target[(dot + 1)..]);
    }

    private static IEnumerable<(string Type, MethodDefinition Method, MethodDefinitionHandle Handle)> Methods(
        MetadataReader md)
    {
        foreach (var th in md.TypeDefinitions)
        {
            var td = md.GetTypeDefinition(th);
            string type = TypeDefName(md, td);
            foreach (var mh in td.GetMethods())
            {
                yield return (type, md.GetMethodDefinition(mh), mh);
            }
        }
    }

    /// <summary>
    /// Разбор IL по таблице кодов операций из System.Reflection.Emit: у неё
    /// есть размер операнда для каждого кода, свою таблицу заводить незачем.
    /// </summary>
    private static List<string> Decode(PEReader pe, MetadataReader md, MethodDefinition method)
    {
        var lines = new List<string>();
        var body = pe.GetMethodBody(method.RelativeVirtualAddress);
        var il = body.GetILReader();

        while (il.RemainingBytes > 0)
        {
            byte first = il.ReadByte();
            short value = first == 0xFE ? unchecked((short)(0xFE00 | il.ReadByte())) : first;
            if (!OpCodesByValue.TryGetValue(value, out OpCode op))
            {
                lines.Add($"?? неизвестный код 0x{value:X}");
                break;
            }

            // Целые константы печатаются: перед вызовом вроде LoadScene(GameScenes)
            // на стек кладётся именно число, и только по нему видно, какая сцена.
            string opName = op.Name ?? string.Empty;
            if (opName == "ldc.i4.s")
            {
                lines.Add($"число    {(sbyte)il.ReadByte()}");
                continue;
            }
            if (opName == "ldc.i4")
            {
                lines.Add($"число    {il.ReadInt32()}");
                continue;
            }
            if (opName.StartsWith("ldc.i4.", StringComparison.Ordinal))
            {
                lines.Add($"число    {(opName == "ldc.i4.m1" ? "-1" : opName.Substring(7))}");
                continue;
            }

            switch (op.OperandType)
            {
                case OperandType.InlineNone:
                    // С --ops - и арифметика: по neg и sub видны знаки, которых
                    // вызовы не показывают.
                    if (Ops)
                    {
                        lines.Add($"код      {opName}");
                    }
                    break;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    byte small = il.ReadByte();
                    if (Ops)
                    {
                        lines.Add($"код      {opName} {small}");
                    }
                    break;
                case OperandType.InlineVar:
                    short index = il.ReadInt16();
                    if (Ops)
                    {
                        lines.Add($"код      {opName} {index}");
                    }
                    break;
                case OperandType.ShortInlineR:
                    float single = BitConverter.ToSingle(BitConverter.GetBytes(il.ReadInt32()), 0);
                    if (Ops)
                    {
                        lines.Add($"число    {single.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                    }
                    break;
                case OperandType.InlineBrTarget:
                case OperandType.InlineI:
                case OperandType.InlineSig:
                    int wide = il.ReadInt32();
                    if (Ops)
                    {
                        lines.Add($"код      {opName} {wide}");
                    }
                    break;
                case OperandType.InlineI8:
                    il.ReadInt64();
                    break;
                case OperandType.InlineR:
                    // Дробные константы - тоже значимы: например, срок, который
                    // игра передаёт в ProtoCrewMember.StartRespawnPeriod.
                    lines.Add($"число    {il.ReadDouble().ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                    break;
                case OperandType.InlineSwitch:
                    int count = il.ReadInt32();
                    for (int i = 0; i < count; i++) il.ReadInt32();
                    break;
                case OperandType.InlineString:
                    int stringToken = il.ReadInt32();
                    string text = md.GetUserString(MetadataTokens.UserStringHandle(stringToken & 0xFFFFFF));
                    lines.Add($"строка   \"{text}\"");
                    break;
                case OperandType.InlineMethod:
                case OperandType.InlineField:
                case OperandType.InlineTok:
                case OperandType.InlineType:
                    int token = il.ReadInt32();
                    string name = Name(md, MetadataTokens.EntityHandle(token));
                    lines.Add($"{Kind(op),-8} {name}");
                    break;
            }
        }

        // Повторы схлопываются, порядок первого появления сохраняется:
        // важно, ЧТО вызывается и в какой последовательности, а не сколько раз.
        // С --raw - как есть.
        return Raw ? lines : lines.Distinct().ToList();
    }

    private static string Kind(OpCode op)
    {
        string n = op.Name ?? string.Empty;
        if (n.StartsWith("call") || n == "newobj" || n == "ldftn" || n == "ldvirtftn") return n == "newobj" ? "new" : "вызов";
        if (n.StartsWith("ldsfld") || n.StartsWith("ldfld") || n.StartsWith("ldflda") || n.StartsWith("ldsflda")) return "читает";
        if (n.StartsWith("stsfld") || n.StartsWith("stfld")) return "пишет";
        return n;
    }

    private static string Name(MetadataReader md, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.MethodDefinition:
            {
                var m = md.GetMethodDefinition((MethodDefinitionHandle)handle);
                return $"{TypeDefName(md, md.GetTypeDefinition(m.GetDeclaringType()))}.{md.GetString(m.Name)}({Params(md, m)})";
            }
            case HandleKind.MemberReference:
            {
                var r = md.GetMemberReference((MemberReferenceHandle)handle);
                string parent = r.Parent.IsNil ? "?" : TypeName(md, r.Parent);
                string member = md.GetString(r.Name);
                return r.GetKind() == MemberReferenceKind.Method ? $"{parent}.{member}()" : $"{parent}.{member}";
            }
            case HandleKind.MethodSpecification:
                return Name(md, md.GetMethodSpecification((MethodSpecificationHandle)handle).Method);
            case HandleKind.FieldDefinition:
            {
                var f = md.GetFieldDefinition((FieldDefinitionHandle)handle);
                return $"{TypeDefName(md, md.GetTypeDefinition(f.GetDeclaringType()))}.{md.GetString(f.Name)}";
            }
            default:
                return TypeName(md, handle);
        }
    }

    private static string Params(MetadataReader md, MethodDefinition m)
    {
        try
        {
            var sig = m.DecodeSignature(new NameProvider(md), null);
            return string.Join(", ", sig.ParameterTypes);
        }
        catch (BadImageFormatException)
        {
            return "?";
        }
    }

    private static string TypeName(MetadataReader md, EntityHandle handle)
    {
        switch (handle.Kind)
        {
            case HandleKind.TypeDefinition:
                return TypeDefName(md, md.GetTypeDefinition((TypeDefinitionHandle)handle));
            case HandleKind.TypeReference:
                return md.GetString(md.GetTypeReference((TypeReferenceHandle)handle).Name);
            case HandleKind.TypeSpecification:
                try
                {
                    return md.GetTypeSpecification((TypeSpecificationHandle)handle)
                        .DecodeSignature(new NameProvider(md), null);
                }
                catch (BadImageFormatException)
                {
                    return "<typespec>";
                }
            case HandleKind.MethodDefinition:
                return Name(md, handle);
            default:
                return handle.Kind.ToString();
        }
    }

    private static string TypeDefName(MetadataReader md, TypeDefinition td)
    {
        string name = md.GetString(td.Name);
        var outer = td.GetDeclaringType();
        return outer.IsNil ? name : TypeDefName(md, md.GetTypeDefinition(outer)) + "+" + name;
    }

    /// <summary>Имена типов в сигнатурах - коротко, как в остальном выводе инспектора.</summary>
    private sealed class NameProvider : ISignatureTypeProvider<string, object?>
    {
        private readonly MetadataReader _md;
        public NameProvider(MetadataReader md) { _md = md; }

        public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode.ToString();
        public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
            => TypeDefName(reader, reader.GetTypeDefinition(handle));
        public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
            => reader.GetString(reader.GetTypeReference(handle).Name);
        public string GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind)
            => reader.GetTypeSpecification(handle).DecodeSignature(this, context);
        public string GetSZArrayType(string elementType) => elementType + "[]";
        public string GetArrayType(string elementType, ArrayShape shape) => elementType + "[" + new string(',', shape.Rank - 1) + "]";
        public string GetByReferenceType(string elementType) => elementType + "&";
        public string GetPointerType(string elementType) => elementType + "*";
        public string GetPinnedType(string elementType) => elementType;
        public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
            => genericType.Split('`')[0] + "<" + string.Join(", ", typeArguments) + ">";
        public string GetGenericMethodParameter(object? context, int index) => "!!" + index;
        public string GetGenericTypeParameter(object? context, int index) => "!" + index;
        public string GetFunctionPointerType(MethodSignature<string> signature) => "fnptr";
        public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;
    }
}
