// Copyright (c) 2026 Stewart Rogers. Apache License 2.0. See ../LICENSE-CODE.txt.
// Writes the public API of the three library packages as JSON: every public type and member, its C#
// signature, the name its documentation goes by, and the value a new instance starts with.
// build/api_extract.py runs this, adding the #:package lines at the versions the book is pinned to.
// Run: dotnet run extract-api.cs -- <output.json>
#:property PublishAot=false

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;

const BindingFlags DeclaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

if (args.Length != 1)
{
    Console.Error.WriteLine("usage: extract-api <output.json>");
    return 2;
}

var packagesByAssembly = new Dictionary<string, string>
{
    ["Surl.Api"] = "Surly.Surl.Api",
    ["Curl.Api"] = "Surly.Curl.Api",
    ["Libcurl"] = "Surly.Libcurl",
};

var describedTypes = new List<TypeRecord>();
foreach ((string assemblyName, string packageName) in packagesByAssembly)
{
    Type[] libraryTypes = Assembly.Load(assemblyName).GetExportedTypes();
    describedTypes.AddRange(libraryTypes.Select(type => Describe(type, packageName, isSupporting: false)));

    // A signature can name a type from one of the package's supporting assemblies, an exit code for
    // example. A caller meets those types too, so they are described, and marked as supporting.
    describedTypes.AddRange(SupportingTypesNamedBy(libraryTypes)
        .Select(type => Describe(type, packageName, isSupporting: true)));
}

var jsonOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};
List<TypeRecord> orderedTypes = describedTypes
    .OrderBy(type => type.Package, StringComparer.Ordinal)
    .ThenBy(type => type.FullName, StringComparer.Ordinal)
    .ToList();
File.WriteAllText(args[0], JsonSerializer.Serialize(orderedTypes, jsonOptions).ReplaceLineEndings("\n") + "\n");
Console.WriteLine($"{orderedTypes.Count} types");
return 0;

static IEnumerable<Type> SupportingTypesNamedBy(Type[] libraryTypes)
{
    Assembly library = libraryTypes[0].Assembly;
    string packageFamily = library.GetName().Name == "Surl.Api" ? "Surl." : "Curl.";
    return libraryTypes
        .SelectMany(TypesInSignaturesOf)
        .SelectMany(SelfAndPartsOf)
        .Where(type => !type.IsGenericParameter && type.Assembly != library && type.IsVisible)
        .Where(type => type.Assembly.GetName().Name!.StartsWith(packageFamily, StringComparison.Ordinal))
        .Where(type => type.Assembly.GetName().Name is not "Curl.Api")
        .Select(type => type.IsGenericType ? type.GetGenericTypeDefinition() : type)
        .Distinct();
}

static IEnumerable<Type> TypesInSignaturesOf(Type type)
{
    IEnumerable<Type> memberTypes = type.GetMembers(DeclaredPublic).SelectMany(member => member switch
    {
        MethodBase method => method.GetParameters()
            .Select(parameter => parameter.ParameterType)
            .Append((method as MethodInfo)?.ReturnType ?? typeof(void)),
        PropertyInfo property => [property.PropertyType],
        FieldInfo field => [field.FieldType],
        EventInfo { EventHandlerType: { } handlerType } => [handlerType],
        _ => Enumerable.Empty<Type>(),
    });
    return type.BaseType is null ? memberTypes : memberTypes.Append(type.BaseType);
}

static IEnumerable<Type> SelfAndPartsOf(Type type)
{
    if (type.HasElementType)
    {
        return SelfAndPartsOf(type.GetElementType()!);
    }

    return type.GetGenericArguments().SelectMany(SelfAndPartsOf).Prepend(type);
}

static TypeRecord Describe(Type type, string packageName, bool isSupporting)
{
    object? freshInstance = CreateWithDefaults(type);
    List<MemberRecord> members = type.IsEnum
        ? DescribeEnumValues(type)
        : type.GetMembers(DeclaredPublic)
            .Where(_ => !type.IsSubclassOf(typeof(Delegate)))   // a delegate's declaration already says it all
            .Where(IsWorthDescribing)
            .Select(member => DescribeMember(member, freshInstance))
            .OfType<MemberRecord>()
            .ToList();
    return new TypeRecord(
        packageName, type.Namespace ?? "", CSharpName.Of(type), type.FullName!, $"T:{DocumentationId.OfType(type)}",
        TypeDeclaration(type), isSupporting, members);
}

static List<MemberRecord> DescribeEnumValues(Type enumType) =>
    enumType.GetFields(BindingFlags.Public | BindingFlags.Static)
        .Select(field => new MemberRecord(
            "value", field.Name, $"{field.Name} = {Convert.ToString(field.GetRawConstantValue())}",
            $"F:{DocumentationId.OfType(enumType)}.{field.Name}", null))
        .ToList();

static bool IsWorthDescribing(MemberInfo member)
{
    // Records and property accessors bring members nobody writes or documents.
    bool isWrittenByCompiler = member.IsDefined(typeof(CompilerGeneratedAttribute)) && member is MethodInfo;
    bool isAccessor = member is MethodInfo { IsSpecialName: true } method && !method.Name.StartsWith("op_", StringComparison.Ordinal);
    bool isObjectOverride = member is MethodInfo overriding && overriding.GetBaseDefinition().DeclaringType == typeof(object);
    return !isWrittenByCompiler && !isAccessor && !isObjectOverride;
}

static MemberRecord? DescribeMember(MemberInfo member, object? freshInstance)
{
    string ownerId = DocumentationId.OfType(member.DeclaringType!);
    return member switch
    {
        ConstructorInfo constructor => new MemberRecord(
            "constructor", CSharpName.WithoutArity(member.DeclaringType!),
            $"{CSharpName.WithoutArity(member.DeclaringType!)}({ParameterList(constructor)})",
            $"M:{ownerId}.#ctor{DocumentationId.OfParameters(constructor)}", null),
        MethodInfo method => new MemberRecord(
            "method", method.Name, MethodSignature(method),
            $"M:{ownerId}.{DocumentationId.OfMethodName(method)}{DocumentationId.OfParameters(method)}", null),
        PropertyInfo property => new MemberRecord(
            "property", property.Name, PropertySignature(property),
            $"P:{ownerId}.{property.Name}{DocumentationId.OfIndexer(property)}", StartingValue(property, freshInstance)),
        FieldInfo field => new MemberRecord("field", field.Name, FieldSignature(field), $"F:{ownerId}.{field.Name}", null),
        EventInfo raised => new MemberRecord(
            "event", raised.Name, $"event {CSharpName.Of(raised.EventHandlerType!)} {raised.Name}", $"E:{ownerId}.{raised.Name}", null),
        _ => null,
    };
}

static string TypeDeclaration(Type type)
{
    bool isRecord = type.GetMethod("<Clone>$") is not null;
    string kind = type switch
    {
        { IsEnum: true } => "enum",
        { IsInterface: true } => "interface",
        { IsValueType: true } => "struct",
        _ when type.IsSubclassOf(typeof(Delegate)) => "delegate",
        _ when isRecord => "record",
        _ => "class",
    };
    string modifier = type switch
    {
        _ when kind is not ("class" or "record") => "",
        { IsAbstract: true, IsSealed: true } => "static ",
        { IsAbstract: true } => "abstract ",
        { IsSealed: true } => "sealed ",
        _ => "",
    };

    if (kind == "delegate")
    {
        MethodInfo invoke = type.GetMethod("Invoke")!;
        return $"delegate {CSharpName.OfReturn(invoke)} {CSharpName.Of(type)}({ParameterList(invoke)})";
    }

    List<string> bases = [];
    bool hasInterestingBase = type.BaseType is { } baseType && baseType != typeof(object) && baseType != typeof(ValueType) && baseType != typeof(Enum);
    if (hasInterestingBase)
    {
        bases.Add(CSharpName.Of(type.BaseType!));
    }

    bases.AddRange(type.GetInterfaces()
        .Where(contract => contract == typeof(IDisposable) || contract == typeof(IAsyncDisposable))
        .Select(CSharpName.Of));
    string baseList = bases.Count == 0 ? "" : $" : {string.Join(", ", bases)}";
    return $"{modifier}{kind} {CSharpName.Of(type)}{baseList}";
}

static string MethodSignature(MethodInfo method)
{
    string modifier = method.IsStatic ? "static " : "";
    string typeParameters = method.IsGenericMethod
        ? $"<{string.Join(", ", method.GetGenericArguments().Select(argument => argument.Name))}>"
        : "";
    return $"{modifier}{CSharpName.OfReturn(method)} {method.Name}{typeParameters}({ParameterList(method)})";
}

static string PropertySignature(PropertyInfo property)
{
    NullabilityInfo nullability = new NullabilityInfoContext().Create(property);
    bool isRequired = property.IsDefined(typeof(RequiredMemberAttribute));
    bool isStatic = (property.GetMethod ?? property.SetMethod)!.IsStatic;
    string modifier = $"{(isStatic ? "static " : "")}{(isRequired ? "required " : "")}";
    string readAccessor = property.GetMethod is { IsPublic: true } ? "get; " : "";
    bool isInitOnly = property.SetMethod is { } setter
        && setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
    string writeAccessor = property.SetMethod is { IsPublic: true } ? (isInitOnly ? "init; " : "set; ") : "";
    ParameterInfo[] indexParameters = property.GetIndexParameters();
    string name = indexParameters.Length == 0 ? property.Name : $"this[{string.Join(", ", indexParameters.Select(ParameterText))}]";
    return $"{modifier}{CSharpName.Of(property.PropertyType, nullability)} {name} {{ {readAccessor}{writeAccessor}}}";
}

static string FieldSignature(FieldInfo field)
{
    string typeName = CSharpName.Of(field.FieldType, new NullabilityInfoContext().Create(field));
    if (field.IsLiteral)
    {
        return $"const {typeName} {field.Name} = {CSharpValue.Of(field.GetRawConstantValue())}";
    }

    return $"{(field.IsStatic ? "static " : "")}{(field.IsInitOnly ? "readonly " : "")}{typeName} {field.Name}";
}

static string ParameterList(MethodBase method)
{
    bool isExtension = method.IsDefined(typeof(ExtensionAttribute));
    return (isExtension ? "this " : "") + string.Join(", ", method.GetParameters().Select(ParameterText));
}

static string ParameterText(ParameterInfo parameter)
{
    string direction = parameter switch
    {
        { IsOut: true } => "out ",
        { IsIn: true, ParameterType.IsByRef: true } => "in ",
        { ParameterType.IsByRef: true } => "ref ",
        _ when parameter.IsDefined(typeof(ParamArrayAttribute)) => "params ",
        _ => "",
    };
    string typeName = CSharpName.Of(parameter.ParameterType, new NullabilityInfoContext().Create(parameter));
    string defaultValue = "";
    if (parameter.HasDefaultValue)
    {
        bool isStructDefault = parameter.DefaultValue is null && parameter.ParameterType.IsValueType
            && Nullable.GetUnderlyingType(parameter.ParameterType) is null;
        defaultValue = isStructDefault ? " = default" : $" = {CSharpValue.Of(parameter.DefaultValue, parameter.ParameterType)}";
    }

    return $"{direction}{typeName} {parameter.Name}{defaultValue}";
}

// An options type starts with its defaults, so a fresh one says what each property is when left alone.
static object? CreateWithDefaults(Type type)
{
    bool holdsResources = typeof(IDisposable).IsAssignableFrom(type) || typeof(IAsyncDisposable).IsAssignableFrom(type);
    bool hasSettings = type.GetProperties(DeclaredPublic).Any(property => property.SetMethod is { IsPublic: true });
    bool hasRequiredMembers = type.IsDefined(typeof(RequiredMemberAttribute));
    bool canBeCreated = type is { IsClass: true, IsAbstract: false, ContainsGenericParameters: false }
        && type.GetConstructor(Type.EmptyTypes) is not null;
    if (holdsResources || hasRequiredMembers || !hasSettings || !canBeCreated)
    {
        return null;
    }

    return Activator.CreateInstance(type);
}

static string? StartingValue(PropertyInfo property, object? freshInstance)
{
    bool isSetting = property.SetMethod is { IsPublic: true };
    bool canBeRead = property.GetMethod is { IsPublic: true, IsStatic: false } && property.GetIndexParameters().Length == 0;
    if (freshInstance is null || !canBeRead)
    {
        return null;
    }

    object? value = property.GetValue(freshInstance);
    if (value is System.Collections.ICollection { Count: 0 } and not Array)
    {
        return "empty";
    }

    return isSetting ? CSharpValue.OfSimple(value) : null;
}

internal sealed record MemberRecord(string Kind, string Name, string Signature, string DocumentationId, string? Default);

internal sealed record TypeRecord(
    string Package, string Namespace, string Name, string FullName, string DocumentationId, string Declaration,
    bool IsSupporting, List<MemberRecord> Members);

internal static class CSharpValue
{
    public static string Of(object? value, Type? declaredType = null)
    {
        Type? enumType = declaredType is null ? null : Nullable.GetUnderlyingType(declaredType) ?? declaredType;
        if (value is not null && enumType is { IsEnum: true })
        {
            return $"{enumType.Name}.{Enum.ToObject(enumType, value)}";
        }

        return OfSimple(value) ?? value!.ToString()!;
    }

    // Null when the value has no short C# spelling; the documentation text describes those.
    public static string? OfSimple(object? value) => value switch
    {
        null => "null",
        bool isTrue => isTrue ? "true" : "false",
        string { Length: <= 80 } text => JsonSerializer.Serialize(text),
        char letter => $"'{letter}'",
        Enum choice => $"{choice.GetType().Name}.{choice}",
        TimeSpan duration => $"TimeSpan {duration:c}",
        IFormattable number when value.GetType().IsPrimitive => number.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
        _ => null,
    };
}

// Spells a type the way C# source does: aliases, ? for nullable, <> for generic arguments.
internal static class CSharpName
{
    private static readonly Dictionary<Type, string> Aliases = new()
    {
        [typeof(void)] = "void", [typeof(bool)] = "bool", [typeof(byte)] = "byte", [typeof(sbyte)] = "sbyte",
        [typeof(char)] = "char", [typeof(short)] = "short", [typeof(ushort)] = "ushort", [typeof(int)] = "int",
        [typeof(uint)] = "uint", [typeof(long)] = "long", [typeof(ulong)] = "ulong", [typeof(float)] = "float",
        [typeof(double)] = "double", [typeof(decimal)] = "decimal", [typeof(string)] = "string", [typeof(object)] = "object",
        [typeof(nint)] = "nint", [typeof(nuint)] = "nuint",
    };

    public static string Of(Type type) => Of(type, null);

    public static string OfReturn(MethodInfo method) =>
        Of(method.ReturnType, new NullabilityInfoContext().Create(method.ReturnParameter));

    public static string Of(Type type, NullabilityInfo? nullability)
    {
        if (Nullable.GetUnderlyingType(type) is { } underlyingType)
        {
            return $"{Of(underlyingType)}?";
        }

        if (type.IsByRef)
        {
            return Of(type.GetElementType()!, nullability?.ElementType);
        }

        bool isNullableReference = !type.IsValueType && nullability is not null
            && (nullability.ReadState == NullabilityState.Nullable || nullability.WriteState == NullabilityState.Nullable);
        return NotNull(type, nullability) + (isNullableReference ? "?" : "");
    }

    public static string WithoutArity(Type type) => type.Name.Split('`')[0];

    private static string NotNull(Type type, NullabilityInfo? nullability)
    {
        if (type.IsArray)
        {
            return $"{Of(type.GetElementType()!, nullability?.ElementType)}[]";
        }

        if (type.IsPointer)
        {
            return $"{Of(type.GetElementType()!)}*";
        }

        if (Aliases.TryGetValue(type, out string? alias))
        {
            return alias;
        }

        string prefix = type is { IsNested: true, IsGenericParameter: false } ? $"{WithoutArity(type.DeclaringType!)}." : "";
        Type[] arguments = type.IsGenericType ? type.GetGenericArguments() : [];
        if (arguments.Length == 0)
        {
            return prefix + type.Name;
        }

        NullabilityInfo[] argumentNullability = nullability?.GenericTypeArguments ?? [];
        IEnumerable<string> argumentNames = arguments.Select((argument, position) =>
            Of(argument, position < argumentNullability.Length ? argumentNullability[position] : null));
        return $"{prefix}{WithoutArity(type)}<{string.Join(", ", argumentNames)}>";
    }
}

// The names the compiler gives members in a package's XML documentation file.
internal static class DocumentationId
{
    public static string OfType(Type type) => (type.FullName ?? type.Name).Replace('+', '.');

    public static string OfMethodName(MethodInfo method) =>
        method.IsGenericMethod ? $"{method.Name}``{method.GetGenericArguments().Length}" : method.Name;

    public static string OfParameters(MethodBase method)
    {
        string conversionResult = method is MethodInfo { Name: "op_Implicit" or "op_Explicit" } conversion
            ? $"~{OfParameter(conversion.ReturnType)}"
            : "";
        return Parenthesised(method.GetParameters()) + conversionResult;
    }

    public static string OfIndexer(PropertyInfo property) => Parenthesised(property.GetIndexParameters());

    private static string Parenthesised(ParameterInfo[] parameters) =>
        parameters.Length == 0 ? "" : $"({string.Join(",", parameters.Select(parameter => OfParameter(parameter.ParameterType)))})";

    private static string OfParameter(Type type)
    {
        if (type.IsByRef)
        {
            return $"{OfParameter(type.GetElementType()!)}@";
        }

        if (type.IsArray)
        {
            return $"{OfParameter(type.GetElementType()!)}[]";
        }

        if (type.IsPointer)
        {
            return $"{OfParameter(type.GetElementType()!)}*";
        }

        if (type.IsGenericParameter)
        {
            return $"{(type.DeclaringMethod is null ? "`" : "``")}{type.GenericParameterPosition}";
        }

        if (!type.IsGenericType)
        {
            return OfType(type);
        }

        string openName = type.GetGenericTypeDefinition().FullName!.Replace('+', '.').Split('`')[0];
        return $"{openName}{{{string.Join(",", type.GetGenericArguments().Select(OfParameter))}}}";
    }
}
