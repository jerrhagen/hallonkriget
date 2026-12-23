using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Hallonkriget.Sim.Data;
using Hallonkriget.Sim.Determinism;

namespace Hallonkriget.Sim.Replay;

/// <summary>
/// Ett fält som en ögonblicksbild hoppar över: det som räknas fram igen när det behövs, och den som bara tittar på.
/// Fältet är tomt efter laddningen.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
internal sealed class NotSavedAttribute : Attribute
{
}

/// <summary>
/// En ögonblicksbild: ett helt tillstånd som bytes, så att en lång match laddas utan att spelas upp från början.
///
/// Den skriver av objekten i minnet, fält för fält, i stället för att varje klass skriver sig själv. Ett nytt fält i
/// tillståndet följer därför med av sig självt, och ingen kan glömma det. Priset är att bilden bara går att läsa av samma
/// bygge av spelet som skrev den (Build). Därför är reprisen sparfilens sanning, och bilden är en genväg: stämmer den inte
/// spelas matchen upp som förut. Se game/Net/SaveFile.cs.
///
/// Speldatan skrivs inte av. Pekare in i den blir ett nummer, i ordningen som KnownObjects går igenom den.
/// </summary>
public static class Snapshot
{
    /// <summary>Skriver av roten och allt den pekar på. Kastar NotSupportedException för det som inte går att spara, som en delegat.</summary>
    public static byte[] Write(object root, GameData data)
    {
        var writer = new SnapshotWriter(Modules(root.GetType()), KnownObjects.Of(data));
        writer.Any(root);
        return writer.ToArray();
    }

    /// <summary>Läser det som Write skrev. Den som anropar har kontrollerat att det är samma bygge, samma data och hela filen.</summary>
    public static T Read<T>(byte[] bytes, GameData data) where T : class
    {
        var reader = new SnapshotReader(bytes, Modules(typeof(T)), KnownObjects.Of(data));
        return reader.Any() as T ?? throw new InvalidDataException("Ögonblicksbilden innehåller något annat");
    }

    /// <summary>
    /// Bygget och datan som bilden hör ihop med. Varje bygge av koden har sitt eget nummer, så också en ändring som bara byter
    /// betydelse på ett fält gör gamla bilder oläsliga.
    /// </summary>
    public static ulong Build(Type root, GameData data)
    {
        var h = new StateHasher();
        foreach (var module in Modules(root))
            foreach (byte b in module.ModuleVersionId.ToByteArray()) h.Add(b);
        h.Add(KnownObjects.Of(data).Fingerprint);
        return h.Value;
    }

    public static ulong Checksum(ReadOnlySpan<byte> bytes)
    {
        var h = new StateHasher();
        foreach (byte b in bytes) h.Add(b);
        return h.Value;
    }

    /// <summary>Det enda som får ligga i en bild: simuleringens egna klasser, de som hör ihop med roten, och listorna i Types.Shared.</summary>
    private static Module[] Modules(Type root) =>
        root.Module == typeof(GameState).Module ? new[] { root.Module } : new[] { typeof(GameState).Module, root.Module };
}

/// <summary>Hur en klass eller struct ser ut: vilken sort, och fälten i fast ordning, också de från klasserna den ärver.</summary>
internal sealed class Layout
{
    public enum Kind { Object, String, Array, List, Map, Set, Queue }

    public readonly Kind Sort;
    public readonly FieldInfo[] Fields = Array.Empty<FieldInfo>();

    /// <summary>Det som ligger i listan eller arrayen.</summary>
    public readonly Type? Element;

    private static readonly Dictionary<Type, Layout> Seen = new(); // determinism-ok: bara uppslag

    public static Layout Of(Type type)
    {
        lock (Seen)
        {
            if (!Seen.TryGetValue(type, out var layout)) Seen[type] = layout = new Layout(type);
            return layout;
        }
    }

    private Layout(Type type)
    {
        if (type == typeof(string))
        {
            Sort = Kind.String;
            return;
        }
        if (type.IsArray)
        {
            if (!type.IsSZArray) throw new NotSupportedException($"{type}: bara vanliga arrayer går att spara");
            (Sort, Element) = (Kind.Array, type.GetElementType());
            return;
        }
        if (type.IsGenericType)
        {
            var open = type.GetGenericTypeDefinition();
            var arguments = type.GetGenericArguments();
            if (open == typeof(List<>)) (Sort, Element) = (Kind.List, arguments[0]);
            if (open == typeof(Queue<>)) (Sort, Element) = (Kind.Queue, arguments[0]);
            if (open == typeof(HashSet<>)) (Sort, Element) = (Kind.Set, arguments[0]); // determinism-ok: en typ som gränssnittets minne använder
            if (open == typeof(Dictionary<,>)) (Sort, Element) = (Kind.Map, typeof(KeyValuePair<,>).MakeGenericType(arguments)); // determinism-ok: en typ som gränssnittets minne använder
            if (Element is not null) return;
        }
        if (typeof(Delegate).IsAssignableFrom(type)) throw new NotSupportedException($"{type}: en delegat går inte att spara");
        var fields = new List<FieldInfo>();
        for (var t = type; t is not null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                if (f.GetCustomAttribute<NotSavedAttribute>() is null) fields.Add(f);
        // GetFields lovar ingen ordning.
        fields.Sort((a, b) => a.MetadataToken != b.MetadataToken ? a.MetadataToken.CompareTo(b.MetadataToken) : string.CompareOrdinal(a.DeclaringType!.Name, b.DeclaringType!.Name));
        Fields = fields.ToArray();
    }

    /// <summary>Allt i samlingen i ordning, som en array av elementen.</summary>
    public Array Elements(object collection)
    {
        if (collection is Array array) return array;
        var list = new ArrayList();
        foreach (object? item in (IEnumerable)collection) list.Add(item);
        return list.ToArray(Element!);
    }

    /// <summary>Lägger elementen i den tomma samlingen.</summary>
    public void Fill(object collection, Array elements)
    {
        if (Sort == Kind.List)
        {
            var list = (IList)collection;
            foreach (object? item in elements) list.Add(item);
        }
        else if (Sort == Kind.Map)
        {
            var map = (IDictionary)collection;
            var (key, value) = (Element!.GetProperty("Key")!, Element.GetProperty("Value")!);
            foreach (object? pair in elements) map.Add(key.GetValue(pair)!, value.GetValue(pair));
        }
        else
        {
            var add = collection.GetType().GetMethod(Sort == Kind.Queue ? "Enqueue" : "Add", new[] { Element! })!;
            foreach (object? item in elements) add.Invoke(collection, new[] { item });
        }
    }
}

/// <summary>Typerna i en bild. Egna klasser skrivs som sitt nummer i modulen och andra som sin plats i Shared, så inget namn i en fil kan peka ut någon annan klass.</summary>
internal static class Types
{
    public static readonly Type[] Shared =
    {
        typeof(bool), typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(char), typeof(string), typeof(object),
        typeof(List<>), typeof(Queue<>), typeof(Nullable<>),
        typeof(HashSet<>), typeof(Dictionary<,>), typeof(KeyValuePair<,>), // determinism-ok: gränssnittets minne använder dem
        typeof(ValueTuple<,>), typeof(ValueTuple<,,>), typeof(ValueTuple<,,,>), typeof(ValueTuple<,,,,>), typeof(ValueTuple<,,,,,>),
    };

    public static bool IsNumber(Type t) => t.IsPrimitive || t.IsEnum;
}

/// <summary>
/// Speldatans objekt i en fast ordning. Datan läses från samma filer varje gång, så samma objekt får samma nummer, och
/// Fingerprint säger om den verkligen är densamma.
/// </summary>
internal sealed class KnownObjects
{
    private static readonly ConditionalWeakTable<GameData, KnownObjects> Cache = new();

    public readonly Dictionary<object, int> Numbers = new(ReferenceEqualityComparer.Instance); // determinism-ok: bara uppslag
    public readonly List<object> Objects = new();
    public ulong Fingerprint => _hash.Value;
    private StateHasher _hash;

    public static KnownObjects Of(GameData data) => Cache.GetValue(data, d => new KnownObjects(d));

    private KnownObjects(object root) => Visit(root);

    private void Visit(object? value)
    {
        if (value is null)
        {
            _hash.Add(0);
            return;
        }
        var type = value.GetType();
        if (value is string text)
        {
            _hash.Add(text.Length);
            foreach (char c in text) _hash.Add((int)c);
            return;
        }
        if (Types.IsNumber(type))
        {
            _hash.Add(Numeral.Of(value));
            return;
        }
        if (value is Delegate) return;
        if (value is Array { Length: 0 })
        {
            _hash.Add(0);
            return;
        }
        if (!type.IsValueType)
        {
            if (Numbers.TryGetValue(value, out int number))
            {
                _hash.Add(number);
                return;
            }
            Numbers.Add(value, Objects.Count);
            Objects.Add(value);
        }
        var layout = Layout.Of(type);
        if (layout.Element is null)
        {
            foreach (var f in layout.Fields)
                if (!typeof(Delegate).IsAssignableFrom(f.FieldType)) Visit(f.GetValue(value));
            return;
        }
        var elements = layout.Elements(value);
        _hash.Add(elements.Length);
        foreach (object? item in elements) Visit(item);
    }
}

/// <summary>Alla sorters heltal, tecken och uppräkningar som ett och samma 64-bitars tal, och tillbaka.</summary>
internal static class Numeral
{
    public static ulong Of(object value) => Type.GetTypeCode(value.GetType()) switch
    {
        TypeCode.Boolean => (bool)value ? 1UL : 0UL,
        TypeCode.Byte => (byte)value,
        TypeCode.Char => (char)value,
        TypeCode.Int32 => ZigZag((int)value),
        TypeCode.Int64 => ZigZag((long)value),
        TypeCode.Int16 => ZigZag((short)value),
        TypeCode.SByte => ZigZag((sbyte)value),
        TypeCode.UInt16 => (ushort)value,
        TypeCode.UInt32 => (uint)value,
        TypeCode.UInt64 => (ulong)value,
        _ => throw new NotSupportedException($"{value.GetType()} går inte att spara"),
    };

    public static object To(Type type, ulong n)
    {
        object value = Type.GetTypeCode(type) switch
        {
            TypeCode.Boolean => n != 0,
            TypeCode.Byte => (byte)n,
            TypeCode.Char => (char)n,
            TypeCode.Int32 => (int)Back(n),
            TypeCode.Int64 => Back(n),
            TypeCode.Int16 => (short)Back(n),
            TypeCode.SByte => (sbyte)Back(n),
            TypeCode.UInt16 => (ushort)n,
            TypeCode.UInt32 => (uint)n,
            TypeCode.UInt64 => n,
            _ => throw new NotSupportedException($"{type} går inte att spara"),
        };
        return type.IsEnum ? Enum.ToObject(type, value) : value;
    }

    private static ulong ZigZag(long n) => (ulong)(n << 1 ^ n >> 63);
    private static long Back(ulong n) => (long)(n >> 1) ^ -(long)(n & 1);
}

/// <summary>
/// En pekare är ett tal: 0 är null, 1 är ett nytt objekt (typen och innehållet följer), jämna tal från 2 är ett objekt som
/// redan är skrivet, och udda från 3 ett i speldatan.
/// </summary>
internal sealed class SnapshotWriter
{
    private readonly MemoryStream _out = new();
    private readonly Module[] _modules;
    private readonly KnownObjects _known;
    private readonly Dictionary<object, int> _written = new(ReferenceEqualityComparer.Instance); // determinism-ok: bara uppslag
    private readonly Dictionary<string, int> _texts = new(); // determinism-ok: bara uppslag
    private readonly Dictionary<Type, int> _types = new(); // determinism-ok: bara uppslag
    private int _count;

    public SnapshotWriter(Module[] modules, KnownObjects known) => (_modules, _known) = (modules, known);

    public byte[] ToArray() => _out.ToArray();

    public void Any(object? value)
    {
        if (value is null) Number(0);
        else if (value is Array { Length: 0 })
        {
            // En tom array har inget eget innehåll att peka på: ofta är det samma överallt (Array.Empty), och ibland inte.
            Number(1);
            WriteType(value.GetType());
            Number(0);
        }
        else if (_known.Numbers.TryGetValue(value, out int known)) Number(3 + 2 * (ulong)known);
        else if (value is string s ? _texts.TryGetValue(s, out int seen) : _written.TryGetValue(value, out seen)) Number(2 + 2 * (ulong)seen);
        else
        {
            Number(1);
            if (value is string text) _texts.Add(text, _count++);
            else _written.Add(value, _count++);
            WriteType(value.GetType());
            Content(value);
        }
    }

    private void Content(object value)
    {
        var layout = Layout.Of(value.GetType());
        switch (layout.Sort)
        {
            case Layout.Kind.String:
                var bytes = Encoding.UTF8.GetBytes((string)value);
                Number((ulong)bytes.Length);
                _out.Write(bytes);
                break;
            case Layout.Kind.Object:
                Fields(layout, value);
                break;
            default:
                if (layout.Sort is Layout.Kind.Map or Layout.Kind.Set) RequireDefaultOrder(value);
                Elements(layout.Elements(value), layout.Element!);
                break;
        }
    }

    /// <summary>En egen jämförelse följer inte med i bilden, så en sådan samling skulle läsas in som en annan.</summary>
    private static void RequireDefaultOrder(object collection)
    {
        var type = collection.GetType();
        object comparer = type.GetProperty("Comparer")!.GetValue(collection)!;
        object usual = typeof(EqualityComparer<>).MakeGenericType(type.GetGenericArguments()[0]).GetProperty("Default")!.GetValue(null)!;
        if (!comparer.Equals(usual)) throw new NotSupportedException($"{type} med en egen jämförelse går inte att spara");
    }

    private void Elements(Array elements, Type element)
    {
        Number((ulong)elements.Length);
        if (Types.IsNumber(element))
        {
            var raw = new byte[Buffer.ByteLength(elements)];
            Buffer.BlockCopy(elements, 0, raw, 0, raw.Length);
            _out.Write(raw);
        }
        else foreach (object? item in elements) Value(element, item);
    }

    private void Fields(Layout layout, object value)
    {
        foreach (var f in layout.Fields)
        {
            object? content = f.GetValue(value);
            if (content is Delegate) throw new NotSupportedException($"{f.DeclaringType!.Name}.{f.Name}: en delegat går inte att spara. Räknas fältet fram igen ska det ha [NotSaved].");
            Value(f.FieldType, content);
        }
    }

    private void Value(Type declared, object? value)
    {
        if (!declared.IsValueType) Any(value);
        else if (Types.IsNumber(declared)) Number(Numeral.Of(value!));
        else if (Nullable.GetUnderlyingType(declared) is { } inner)
        {
            Number(value is null ? 0UL : 1UL);
            if (value is not null) Value(inner, value);
        }
        else Fields(Layout.Of(declared), value!);
    }

    private void WriteType(Type type)
    {
        if (_types.TryGetValue(type, out int seen))
        {
            Number((ulong)seen);
            return;
        }
        // Samma nummer får typen i läsaren, som också räknar en ny typ efter dem den består av.
        Number((ulong)_types.Count);
        if (type.IsArray)
        {
            Number(0);
            WriteType(type.GetElementType()!);
        }
        else
        {
            var open = type.IsGenericType ? type.GetGenericTypeDefinition() : type;
            int shared = Array.IndexOf(Types.Shared, open), module = Array.IndexOf(_modules, type.Module);
            if (shared < 0 && module < 0) throw new NotSupportedException($"{type} går inte att spara");
            if (shared < 0 && type.IsGenericType) throw new NotSupportedException($"{type}: egna generiska klasser går inte att spara");
            Number(shared >= 0 ? 1UL : 2 + (ulong)module);
            Number(shared >= 0 ? (ulong)shared : (ulong)type.MetadataToken);
            if (type.IsGenericType) foreach (var argument in type.GetGenericArguments()) WriteType(argument);
        }
        _types.Add(type, _types.Count);
    }

    private void Number(ulong n)
    {
        for (; n >= 0x80; n >>= 7) _out.WriteByte((byte)(n | 0x80));
        _out.WriteByte((byte)n);
    }
}

internal sealed class SnapshotReader
{
    private readonly byte[] _in;
    private readonly Module[] _modules;
    private readonly KnownObjects _known;
    private readonly List<object> _read = new();
    private readonly List<Type> _types = new();
    private int _at;

    public SnapshotReader(byte[] bytes, Module[] modules, KnownObjects known) => (_in, _modules, _known) = (bytes, modules, known);

    public object? Any()
    {
        ulong n = Number();
        if (n == 0) return null;
        if (n != 1) return n % 2 == 0 ? _read[(int)(n / 2 - 1)] : _known.Objects[(int)((n - 3) / 2)];

        var type = ReadType();
        var layout = Layout.Of(type);
        int count = layout.Sort == Layout.Kind.Object ? 0 : Count();
        if (type.IsArray && count == 0) return Array.CreateInstance(layout.Element!, 0);
        // Platsen tas innan innehållet läses, för innehållet kan peka tillbaka.
        int place = _read.Count;
        _read.Add(null!);
        switch (layout.Sort)
        {
            case Layout.Kind.String:
                _at += count;
                return _read[place] = Encoding.UTF8.GetString(_in, _at - count, count);
            case Layout.Kind.Array:
                var array = Array.CreateInstance(layout.Element!, count);
                _read[place] = array;
                Elements(array, layout.Element!);
                return array;
            case Layout.Kind.Object:
                object value = _read[place] = RuntimeHelpers.GetUninitializedObject(type);
                Fields(layout, value);
                return value;
            default:
                object collection = _read[place] = Activator.CreateInstance(type)!;
                var elements = Array.CreateInstance(layout.Element!, count);
                Elements(elements, layout.Element!);
                layout.Fill(collection, elements);
                return collection;
        }
    }

    private void Elements(Array elements, Type element)
    {
        if (Types.IsNumber(element))
        {
            int bytes = Buffer.ByteLength(elements);
            Buffer.BlockCopy(_in, _at, elements, 0, bytes);
            _at += bytes;
        }
        else for (int i = 0; i < elements.Length; i++) elements.SetValue(Value(element), i);
    }

    private void Fields(Layout layout, object value)
    {
        foreach (var f in layout.Fields) f.SetValue(value, Value(f.FieldType));
    }

    private object? Value(Type declared)
    {
        if (!declared.IsValueType) return Any();
        if (Types.IsNumber(declared)) return Numeral.To(declared, Number());
        if (Nullable.GetUnderlyingType(declared) is { } inner) return Number() == 0 ? null : Value(inner);
        object value = RuntimeHelpers.GetUninitializedObject(declared);
        Fields(Layout.Of(declared), value);
        return value;
    }

    private Type ReadType()
    {
        int n = Count(int.MaxValue);
        if (n < _types.Count) return _types[n];
        int sort = Count(int.MaxValue);
        Type type;
        if (sort == 0) type = ReadType().MakeArrayType();
        else if (sort == 1)
        {
            type = Types.Shared[Count(int.MaxValue)];
            if (type.IsGenericTypeDefinition)
            {
                var arguments = new Type[type.GetGenericArguments().Length];
                for (int i = 0; i < arguments.Length; i++) arguments[i] = ReadType();
                type = type.MakeGenericType(arguments);
            }
        }
        else type = _modules[sort - 2].ResolveType(Count(int.MaxValue));
        _types.Add(type);
        return type;
    }

    /// <summary>Ett antal som får plats i det som är kvar. En trasig bild ska inte få reservera hela minnet.</summary>
    private int Count(int most = -1)
    {
        ulong n = Number();
        return n <= (ulong)(most < 0 ? _in.Length - _at : most) ? (int)n : throw new InvalidDataException("Orimligt antal i ögonblicksbilden");
    }

    private ulong Number()
    {
        ulong n = 0;
        for (int shift = 0; ; shift += 7)
        {
            byte b = _in[_at++];
            n |= (ulong)(b & 0x7F) << shift;
            if (b < 0x80) return n;
            if (shift > 63) throw new InvalidDataException("För långt tal i ögonblicksbilden");
        }
    }
}
