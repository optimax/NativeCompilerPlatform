// The HNIR model as bytes and back (TO-DO "Precompiled Core"): what a module, or part of one, is, written to a file and
// read again exactly, its records equal to what was written. The records' writing and reading are generated from the
// model (HnirBinary.Generated.cs, by tools\HnirBinary); here are the values they are made of. An int is a variable-length
// zigzag number; a string is written once and then by its place in the strings written before it, its chars as their
// UTF-16 units, so any string goes through unchanged; an array keeps whether it is the default one; a constant's value
// keeps its type. Nothing here uses reflection, so the compiler built natively reads and writes as Stage 0 does.
//
// The bytes and the strings are read and written through locals, a number or a string at a time, and the strings
// written before are found in a table of this file's own (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively
// at Speed"): natively an array read through a field is retained and released at each read, and a Dictionary's lookup
// costs several such reads.
#nullable disable
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace NativeCompiler.Hnir;

public static partial class HnirBinary
{
    /// <summary>The version of what Write writes, which a .nlib's manifest records (Documents/architecture/nlib-v1-draft.md,
    /// section 8): it goes up whenever the model or its values are written differently (after tools\HnirBinary runs on a
    /// changed model, for one), so that a compiler refuses HNIR bytes of another version instead of misreading them. 37 with
    /// Global.Data and Global.ReadOnly (Documents/architecture/core-math-library-v1-draft.md, section 12), 38 with the given results'
    /// ResultPlace, GivenCall, Module.ResultsGiven and StructDef.FixedArray (strings-and-lifetime-v1-draft.md, section 9),
    /// 39 with Function.PreserveNone and Invoke.Direct/PreserveNone for tail-call interpreter dispatch, 40 with
    /// Failure.AccessViolation and FailureClass.FaultConstructor (access-violation-v1-draft.md, section 6.1), 41 with
    /// StoreUncounted (uncounted-reference-store-v1-draft.md), 42 with
    /// Module.ExceptionModel and Module.ExceptionHooks ("Across" slice 8, pascal-csharp-across-draft.md, section 10),
    /// 43 with StructDef.Alignment (TO-DO-PAS "Platform: Structs Aligned Beyond Their Fields"),
    /// 44 with CallConvention on Function and DelegateType (win32-target-v1-draft.md, Part 1).</summary>
    public const int FormatVersion = 44;

    /// <summary>A module as bytes.</summary>
    public static byte[] Write(Module module)
    {
        var writer = new Writer();
        writer.Node(module);
        return writer.ToArray();
    }

    /// <summary>The module of bytes Write made.</summary>
    public static Module ReadModule(byte[] bytes) => (Module)new Reader(bytes).Node();

    /// <summary>Values written in order, read back in the same order by a Reader.</summary>
    public sealed partial class Writer
    {
        byte[] _bytes = new byte[1 << 16];
        int _length;
        readonly StringPlaces _strings = new();

        /// <summary>The bytes written so far.</summary>
        public byte[] ToArray()
        {
            var bytes = new byte[_length];
            System.Array.Copy(_bytes, bytes, _length);
            return bytes;
        }

        /// <summary>The bytes, with room for at least count more.</summary>
        byte[] Room(int count)
        {
            var bytes = _bytes;
            if (bytes.Length - _length >= count) return bytes;
            var size = bytes.Length * 2;
            while (size - _length < count) size *= 2;
            var larger = new byte[size];
            System.Array.Copy(bytes, larger, _length);
            _bytes = larger;
            return larger;
        }

        /// <summary>A long, zigzagged so that small negative numbers are short too, seven bits a byte.</summary>
        public void Long(long value)
        {
            var bytes = Room(10);
            _length = Put(bytes, _length, Zigzag(value));
        }

        /// <summary>A long's bits zigzagged: small negative numbers are small too.</summary>
        static ulong Zigzag(long value) => (ulong)((value << 1) ^ (value >> 63));

        /// <summary>Bits seven a byte, the last byte's high bit clear, at a place with room for them; the place after them.</summary>
        static int Put(byte[] bytes, int at, ulong bits)
        {
            while (bits >= 0x80)
            {
                bytes[at++] = (byte)(bits | 0x80);
                bits >>= 7;
            }
            bytes[at++] = (byte)bits;
            return at;
        }

        public void Int(int value) => Long(value);

        public void Bool(bool value)
        {
            var bytes = Room(1);
            bytes[_length++] = value ? (byte)1 : (byte)0;
        }

        /// <summary>A string or null: -1 for null, the place of one written before plus one, or 0, its length and its units.</summary>
        public void String(string value)
        {
            if (value is null)
            {
                Int(-1);
                return;
            }
            var place = _strings.PlaceOf(value);
            if (place >= 0)
            {
                Int(place + 1);
                return;
            }
            Int(0);
            Int(value.Length);
            // A unit zigzagged is 17 bits at most: three bytes.
            var bytes = Room(3 * value.Length);
            var length = _length;
            for (var i = 0; i < value.Length; i++)
            {
                var bits = (uint)value[i] << 1;
                while (bits >= 0x80)
                {
                    bytes[length++] = (byte)(bits | 0x80);
                    bits >>= 7;
                }
                bytes[length++] = (byte)bits;
            }
            _length = length;
        }

        // The document of the span written last and its place: the spans of a record's nodes mostly share one string, written
        // by its place again without hashing its path each time.
        string _document;
        int _documentPlace;

        /// <summary>
        /// The spans' documents written under other names, by their names (HnirRenaming.RenameDocuments: a join's library file of
        /// another version than the program's; Documents/architecture/native-debug-info-v1-draft.md, section 4.3); null for none.
        /// Only spans' documents: a string elsewhere equal to one (a constant of C#'s CallerFilePath) is written as it is.
        /// </summary>
        public IReadOnlyDictionary<string, string> Documents { get; init; }

        public void Span(SourceSpan? span)
        {
            if (span is not { } s)
            {
                Bool(false);
                return;
            }
            var document = s.Document;
            if (document is not null && ReferenceEquals(document, _document))
            {
                // The commonest span, of the last one's document: its bool and three ints (16 bytes at most) at one look at the
                // room, where each took one, and natively each a retain and a release of the bytes (TO-DO "Self-Hosting:
                // Specialization and HNIR's Forms Natively at Speed").
                var bytes = Room(16);
                var at = _length;
                bytes[at++] = 1;
                at = Put(bytes, at, Zigzag(_documentPlace + 1));
                at = Put(bytes, at, Zigzag(s.Start));
                _length = Put(bytes, at, Zigzag(s.Length));
                return;
            }
            Bool(true);
            var written = document;
            if (document is not null && Documents is { } renamed && renamed.TryGetValue(document, out var other)) written = other;
            String(written);
            if (document is not null)
            {
                _document = document;
                _documentPlace = _strings.PlaceOf(written);
            }
            Int(s.Start);
            Int(s.Length);
        }

        /// <summary>A constant's value with its type: null, a bool, a char, an integer of each size, a float, a double, a string, a decimal.</summary>
        public void Boxed(object value)
        {
            switch (value)
            {
                case null: Int(0); break;
                case bool b: Int(1); Bool(b); break;
                case char c: Int(2); Long(c); break;
                case sbyte n: Int(3); Long(n); break;
                case byte n: Int(4); Long(n); break;
                case short n: Int(5); Long(n); break;
                case ushort n: Int(6); Long(n); break;
                case int n: Int(7); Long(n); break;
                case uint n: Int(8); Long(n); break;
                case long n: Int(9); Long(n); break;
                case ulong n: Int(10); Long(unchecked((long)n)); break;
                case float f: Int(11); Long(System.BitConverter.SingleToInt32Bits(f)); break;
                case double d: Int(12); Long(System.BitConverter.DoubleToInt64Bits(d)); break;
                case string s: Int(13); String(s); break;
                case decimal m:
                    Int(14);
                    foreach (var part in decimal.GetBits(m)) Int(part);
                    break;
                default: throw new InvalidOperationException("no constant of the model is a " + value.GetType().Name);
            }
        }

        /// <summary>An array, or the default one (-1).</summary>
        public void Array<T>(ImmutableArray<T> items, Action<T> item)
        {
            if (items.IsDefault)
            {
                Int(-1);
                return;
            }
            Int(items.Length);
            foreach (var i in items) item(i);
        }

        /// <summary>An array of records, as Array writes it, each by Node.</summary>
        public void Nodes<T>(ImmutableArray<T> items) where T : class
        {
            var array = ImmutableCollectionsMarshal.AsArray(items);
            if (array is null)
            {
                Int(-1);
                return;
            }
            Int(array.Length);
            for (var i = 0; i < array.Length; i++) Node(array[i]);
        }

        /// <summary>An array of strings, as Array writes it.</summary>
        public void StringArray(ImmutableArray<string> items)
        {
            var array = ImmutableCollectionsMarshal.AsArray(items);
            if (array is null)
            {
                Int(-1);
                return;
            }
            Int(array.Length);
            for (var i = 0; i < array.Length; i++) String(array[i]);
        }

        /// <summary>An array of bools, as Array writes it.</summary>
        public void BoolArray(ImmutableArray<bool> items)
        {
            var array = ImmutableCollectionsMarshal.AsArray(items);
            if (array is null)
            {
                Int(-1);
                return;
            }
            Int(array.Length);
            for (var i = 0; i < array.Length; i++) Bool(array[i]);
        }

        /// <summary>An array of ints, as Array writes it, each a zigzag number (a source file's line lengths, most of them one byte).</summary>
        public void IntArray(ImmutableArray<int> items)
        {
            var array = ImmutableCollectionsMarshal.AsArray(items);
            if (array is null)
            {
                Int(-1);
                return;
            }
            Int(array.Length);
            // An int zigzagged is five bytes at most.
            var bytes = Room(5 * array.Length);
            var at = _length;
            for (var i = 0; i < array.Length; i++) at = Put(bytes, at, Zigzag(array[i]));
            _length = at;
        }

        /// <summary>An array of bytes, as Array writes it, the bytes as they are (a data global's, Global.Data).</summary>
        public void ByteArray(ImmutableArray<byte> items)
        {
            var array = ImmutableCollectionsMarshal.AsArray(items);
            if (array is null)
            {
                Int(-1);
                return;
            }
            Int(array.Length);
            var bytes = Room(array.Length);
            System.Array.Copy(array, 0, bytes, _length, array.Length);
            _length += array.Length;
        }

        public void Strings(ImmutableHashSet<string> strings)
        {
            Int(strings.Count);
            foreach (var s in strings.Order(StringComparer.Ordinal)) String(s);
        }

        public void Failures(ImmutableDictionary<Failure, FailureClass> failures)
        {
            Int(failures.Count);
            foreach (var (failure, thrown) in failures.OrderBy(f => (int)f.Key))
            {
                Int((int)failure);
                Node(thrown);
            }
        }
    }

    /// <summary>
    /// The strings a Writer has written, each with its place among them: a table open-addressed by the string's hash, each
    /// slot's string, hash and place side by side in one array, read through a local (natively each array read through a
    /// field is retained and released, and three arrays were three cache lines a probe; TO-DO "Self-Hosting:
    /// Specialization and HNIR's Forms Natively at Speed"). The places go by the order the strings come in, whatever
    /// their hashes, so the bytes are the same on the CLR, whose string hashes differ from run to run.
    /// </summary>
    sealed class StringPlaces
    {
        struct Slot
        {
            public string Key;
            public int Hash;
            public int Place;
        }

        Slot[] _slots = new Slot[1 << 12];
        int _count;

        /// <summary>The place of a string written before; else -1, and the string takes the next place.</summary>
        public int PlaceOf(string s)
        {
            var hash = s.GetHashCode();
            var slots = _slots;
            var mask = slots.Length - 1;
            var at = hash & mask;
            while (slots[at].Key is not null)
            {
                if (slots[at].Hash == hash && string.Equals(slots[at].Key, s)) return slots[at].Place;
                at = (at + 1) & mask;
            }
            slots[at].Key = s;
            slots[at].Hash = hash;
            slots[at].Place = _count++;
            if (2 * _count > slots.Length) Grow();
            return -1;
        }

        void Grow()
        {
            var slots = _slots;
            var larger = new Slot[slots.Length * 2];
            var mask = larger.Length - 1;
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].Key is null) continue;
                var at = slots[i].Hash & mask;
                while (larger[at].Key is not null) at = (at + 1) & mask;
                larger[at] = slots[i];
            }
            _slots = larger;
        }
    }

    /// <summary>The values a Writer wrote, in its order.</summary>
    public sealed partial class Reader(byte[] bytes)
    {
        readonly byte[] _bytes = bytes;
        int _position;
        string[] _strings = new string[1 << 12];
        int _stringCount;
        char[] _units = new char[256];

        /// <summary>Whether every byte has been read.</summary>
        public bool AtEnd => _position == _bytes.Length;

        static InvalidDataException Short() => new("the HNIR bytes end too soon");

        public long Long()
        {
            var bytes = _bytes;
            var position = _position;
            ulong bits = 0;
            for (int shift = 0; ; shift += 7)
            {
                if (position >= bytes.Length) throw Short();
                var b = bytes[position++];
                bits |= (ulong)(b & 0x7F) << shift;
                if (b < 0x80) break;
            }
            _position = position;
            return (long)(bits >> 1) ^ -(long)(bits & 1);
        }

        public int Int() => (int)Long();

        public bool Bool()
        {
            var bytes = _bytes;
            var position = _position;
            if (position >= bytes.Length) throw Short();
            _position = position + 1;
            return bytes[position] != 0;
        }

        public string String()
        {
            var place = Int();
            if (place < 0) return null;
            if (place > 0)
            {
                if (place > _stringCount) throw new ArgumentOutOfRangeException(nameof(place));
                return _strings[place - 1];
            }
            // Each unit takes a byte at least, so a length beyond the bytes left is damage, not a string to make room for.
            var length = Int();
            var bytes = _bytes;
            var position = _position;
            if (length < 0 || length > bytes.Length - position) throw new InvalidDataException("the HNIR bytes hold a string longer than they are");
            // The units decoded into the reader's own buffer, which the string copies: an array for each string was a third of
            // what reading allocated (TO-DO "Self-Hosting: Specialization and HNIR's Forms Natively at Speed").
            var units = _units;
            if (units.Length < length) _units = units = new char[Math.Max(length, 2 * units.Length)];
            for (int i = 0; i < length; i++)
            {
                ulong bits = 0;
                for (int shift = 0; ; shift += 7)
                {
                    if (position >= bytes.Length) throw Short();
                    var b = bytes[position++];
                    bits |= (ulong)(b & 0x7F) << shift;
                    if (b < 0x80) break;
                }
                units[i] = (char)((long)(bits >> 1) ^ -(long)(bits & 1));
            }
            _position = position;
            var s = new string(units, 0, length);
            var strings = _strings;
            if (_stringCount == strings.Length)
            {
                var larger = new string[strings.Length * 2];
                System.Array.Copy(strings, larger, _stringCount);
                _strings = strings = larger;
            }
            strings[_stringCount++] = s;
            return s;
        }

        public SourceSpan? Span()
        {
            if (!Bool()) return null;
            var document = String();
            var start = Int();
            return new SourceSpan(document, start, Int());
        }

        public object Boxed() => Int() switch
        {
            0 => null,
            1 => Bool(),
            2 => (char)Long(),
            3 => (sbyte)Long(),
            4 => (byte)Long(),
            5 => (short)Long(),
            6 => (ushort)Long(),
            7 => (int)Long(),
            8 => (uint)Long(),
            9 => Long(),
            10 => unchecked((ulong)Long()),
            11 => System.BitConverter.Int32BitsToSingle((int)Long()),
            12 => System.BitConverter.Int64BitsToDouble(Long()),
            13 => String(),
            14 => new decimal([Int(), Int(), Int(), Int()]),
            var tag => throw new InvalidDataException("no constant of the model has the tag " + tag),
        };

        /// <summary>
        /// An array as Writer.Array wrote it, its items read into a new array that the result then holds: natively a builder's
        /// Add reads its array through a field, retained and released twice an item (TO-DO "Self-Hosting: The C# Frontend's
        /// Lowering and the Core Natively at Speed").
        /// </summary>
        public ImmutableArray<T> Array<T>(Func<T> item)
        {
            var count = Int();
            if (count < 0) return default;
            if (count == 0) return Empty<T>.Array;
            var items = new T[count];
            for (int i = 0; i < count; i++) items[i] = item();
            return System.Runtime.InteropServices.ImmutableCollectionsMarshal.AsImmutableArray(items);
        }

        /// <summary>
        /// An array of records, as Writer.Nodes wrote it. An empty one is the process's (Empty), as the arrays of strings and bools
        /// are: natively each was an array of its own on the heap, most of them a call's or a type's type arguments (TO-DO
        /// "Self-Hosting: The Compiler's Own Allocations").
        /// </summary>
        public ImmutableArray<T> Nodes<T>() where T : class
        {
            var count = Int();
            if (count < 0) return default;
            if (count == 0) return Empty<T>.Array;
            // Each record takes a byte at least.
            if (count > _bytes.Length - _position) throw Short();
            var items = new T[count];
            for (int i = 0; i < items.Length; i++) items[i] = (T)Node();
            return ImmutableCollectionsMarshal.AsImmutableArray(items);
        }

        /// <summary>An array of strings, as Writer.StringArray wrote it.</summary>
        public ImmutableArray<string> StringArray()
        {
            var count = Int();
            if (count < 0) return default;
            if (count == 0) return Empty<string>.Array;
            if (count > _bytes.Length - _position) throw Short();
            var items = new string[count];
            for (int i = 0; i < items.Length; i++) items[i] = String();
            return ImmutableCollectionsMarshal.AsImmutableArray(items);
        }

        /// <summary>An array of bools, as Writer.BoolArray wrote it.</summary>
        public ImmutableArray<bool> BoolArray()
        {
            var count = Int();
            if (count < 0) return default;
            if (count == 0) return Empty<bool>.Array;
            if (count > _bytes.Length - _position) throw Short();
            var items = new bool[count];
            for (int i = 0; i < items.Length; i++) items[i] = Bool();
            return ImmutableCollectionsMarshal.AsImmutableArray(items);
        }

        /// <summary>An array of ints, as Writer.IntArray wrote it.</summary>
        public ImmutableArray<int> IntArray()
        {
            var count = Int();
            if (count < 0) return default;
            if (count == 0) return Empty<int>.Array;
            if (count > _bytes.Length - _position) throw Short();
            var items = new int[count];
            for (int i = 0; i < items.Length; i++) items[i] = Int();
            return ImmutableCollectionsMarshal.AsImmutableArray(items);
        }

        /// <summary>An array of bytes, as Writer.ByteArray wrote it.</summary>
        public ImmutableArray<byte> ByteArray()
        {
            var count = Int();
            if (count < 0) return default;
            if (count == 0) return Empty<byte>.Array;
            if (count > _bytes.Length - _position) throw Short();
            var items = new byte[count];
            System.Array.Copy(_bytes, _position, items, 0, count);
            _position += count;
            return ImmutableCollectionsMarshal.AsImmutableArray(items);
        }

        public ImmutableHashSet<string> Strings()
        {
            var count = Int();
            var strings = ImmutableHashSet.CreateBuilder<string>();
            for (int i = 0; i < count; i++) strings.Add(String());
            return strings.ToImmutable();
        }

        public ImmutableDictionary<Failure, FailureClass> Failures()
        {
            var count = Int();
            var failures = ImmutableDictionary.CreateBuilder<Failure, FailureClass>();
            for (int i = 0; i < count; i++)
            {
                var failure = (Failure)Int();
                failures[failure] = (FailureClass)Node();
            }
            return failures.ToImmutable();
        }
    }
}
