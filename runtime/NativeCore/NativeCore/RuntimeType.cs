// .NET's System.Type as Native C# has it (TO-DO "M9: Type Identity": the user's answer (b), a class in the core's
// source, which stands in for .NET's natively, as NativeCultureInfo does for CultureInfo): C# keeps binding .NET's
// Type and TypeInfo, and natively their values are objects of this class (a RuntimeMember, MemberInfo's stand-in), one for each runtime name, so
// == compares them by reference as .NET's does. typeof(T) is the object of HNIR's TypeName of T, GetType() the object
// of the name in an object's descriptor (TypeNameOf); both are the names .NET's ToString gives (Namespace.Outer+Inner,
// System.Int32, System.String[], a generic one's with its arity and arguments, Box`1[System.Int32]; TO-DO "M6: Binder:
// Type Reflection", the user's answer (a)). The structure .NET's members tell is read from the names: arrays, pointers,
// generic definitions and arguments, namespaces and declaring types; what names do not tell is in tables the frontend
// makes of the module's types (Intrinsics.EnumUnderlying, TypeParameterNames and AssemblyOf). The reflection the parser
// asks for beyond the names is in Reflection.cs (TO-DO "M9: Reflection and Attributes").
#nullable enable

namespace NativeCore
{
    using System;
    sealed class RuntimeType : RuntimeMember
    {
        // The types made so far (TO-DO "Native C#: typeof Without a Walk"), in two search trees of the types themselves: one
        // by a hash of their names' text, and one by a hash of their names' identity, which typeof and GetType() find first,
        // since the names they give are the module's literals, one object for each text. A walk of every type made so far
        // took most of a record's Equals in a large program (its EqualityContract is a typeof). The trees are the types' own
        // fields, not an array, which a count of the objects alive would see (the core keeps no static tables). A type, once
        // in a tree, stays where it is: a thread adds one at an empty place under s_lock, and a thread that reads meanwhile
        // finds it, or does not and looks again under the lock. Each type is made outside any region (Lasting): a type is one
        // object for the whole process, whichever thread asks for it first.
        static RuntimeType? s_byName, s_byIdentity;
#if UNIX
        static int s_lock;
#else
        static nint s_lock;
#endif
        readonly string _fullName;
        // For a generic type definition's type parameter: its name, its position and the definition; null otherwise.
        readonly string? _parameter;
        // The hashes of the name's text and of its identity; in each tree, the types of lower hashes and those of higher or equal ones.
        readonly uint _nameHash, _identityHash;
        RuntimeType? _lowerName, _higherName, _lowerIdentity, _higherIdentity;
        // A class's handle, its descriptor's address, once a typeof, a GetType() or a class reference has given it (the object model's
        // part 4, Documents/architecture/object-model-v1-draft.md, section 4.6): what BaseType, IsSubclassOf and IsAssignableFrom read of a
        // class, and Activator.CreateInstance makes an object by. 0 for other types. Every thread that sets it sets the same word.
        nint _handle;

        RuntimeType(string fullName, string? parameter, uint nameHash, uint identityHash)
        {
            _fullName = fullName;
            _parameter = parameter;
            _nameHash = nameHash;
            _identityHash = identityHash;
        }

        /// <summary>The one type object of a runtime name, made when first asked for: found by the name's identity, else by its text.</summary>
        public static RuntimeType Of(string fullName)
        {
            uint identity = IdentityHash(fullName);
            var type = Intrinsics.AtomicRead(in s_byIdentity);
            while (type != null)
            {
                if (type._identityHash == identity && (object)type._fullName == (object)fullName) return type;
                type = identity < type._identityHash ? Intrinsics.AtomicRead(in type._lowerIdentity) : Intrinsics.AtomicRead(in type._higherIdentity);
            }
            return Named(fullName, null);
        }

        /// <summary>The one object of a definition's type parameter, by the definition's name and the parameter's position.</summary>
        static RuntimeType Parameter(string definition, int position, string name) => Named(definition + "!" + Number.Format(position), name);

        /// <summary>The type of a name found by its text, a type parameter's (with the parameter's name) or another's, or made and kept.</summary>
        static RuntimeType Named(string key, string? parameter)
        {
            uint hash = NameHash(key);
            return Find(key, hash, parameter != null) ?? Add(key, hash, parameter);
        }

        /// <summary>The type of a name by its text, a type parameter's or another's, or null.</summary>
        static RuntimeType? Find(string key, uint hash, bool parameter)
        {
            var type = Intrinsics.AtomicRead(in s_byName);
            while (type != null)
            {
                if (type._nameHash == hash && (type._parameter != null) == parameter && type._fullName == key) return type;
                type = hash < type._nameHash ? Intrinsics.AtomicRead(in type._lowerName) : Intrinsics.AtomicRead(in type._higherName);
            }
            return null;
        }

        /// <summary>
        /// The type of a name, found again under the lock, or made and put in the trees, by its identity too unless it is a type
        /// parameter's, whose names are made at each call.
        /// </summary>
        static unsafe RuntimeType Add(string key, uint hash, string? parameter)
        {
#if UNIX
            fixed (int* l = &s_lock)
            {
                LibSystem.AcquireLock(l);
#else
            fixed (nint* l = &s_lock)
            {
                Kernel32.AcquireSRWLockExclusive(l);
#endif
                var type = Find(key, hash, parameter != null);
                if (type == null)
                {
                    long outside = Lasting.Begin();
                    type = new RuntimeType(key, parameter, hash, IdentityHash(key));
                    Lasting.End(outside);
                    if (s_byName == null) Intrinsics.AtomicWrite(ref s_byName, type);
                    else
                        for (var at = s_byName; ; )
                            if (hash < at._nameHash)
                            {
                                if (at._lowerName == null) { Intrinsics.AtomicWrite(ref at._lowerName, type); break; }
                                at = at._lowerName;
                            }
                            else
                            {
                                if (at._higherName == null) { Intrinsics.AtomicWrite(ref at._higherName, type); break; }
                                at = at._higherName;
                            }
                    if (parameter == null)
                    {
                        uint identity = type._identityHash;
                        if (s_byIdentity == null) Intrinsics.AtomicWrite(ref s_byIdentity, type);
                        else
                            for (var at = s_byIdentity; ; )
                                if (identity < at._identityHash)
                                {
                                    if (at._lowerIdentity == null) { Intrinsics.AtomicWrite(ref at._lowerIdentity, type); break; }
                                    at = at._lowerIdentity;
                                }
                                else
                                {
                                    if (at._higherIdentity == null) { Intrinsics.AtomicWrite(ref at._higherIdentity, type); break; }
                                    at = at._higherIdentity;
                                }
                    }
                }
#if UNIX
                LibSystem.ReleaseLock(l);
#else
                Kernel32.ReleaseSRWLockExclusive(l);
#endif
                return type;
            }
        }

        /// <summary>A name's FNV-1a hash, as NamedTable's, mixed (Mixed).</summary>
        static uint NameHash(string name)
        {
            uint hash = 2166136261;
            for (int i = 0; i < name.Length; i++) hash = (hash ^ (uint)name[i]) * 16777619u;
            return Mixed(hash);
        }

        /// <summary>A name's identity: its address, folded (Intrinsics.IdentityHash), mixed (Mixed).</summary>
        static uint IdentityHash(string name) => Mixed((uint)Intrinsics.IdentityHash(name));

        /// <summary>
        /// A hash's bits mixed, MurmurHash3's finalizer: the trees are ordered by the whole hash, which mixed is not the order
        /// of the literals' places in memory nor of the names' last chars, so that the trees stay about as deep as random ones.
        /// </summary>
        static uint Mixed(uint hash)
        {
            hash ^= hash >> 16;
            hash *= 0x85EBCA6Bu;
            hash ^= hash >> 13;
            hash *= 0xC2B2AE35u;
            hash ^= hash >> 16;
            return hash;
        }

        /// <summary>
        /// The type of an object, as its descriptor names it, a rectangular array's its own (RectangularArray.TypeName); a null object
        /// fails as .NET's GetType() does.
        /// </summary>
        public static RuntimeType OfObject(object? value)
        {
            if (value == null) throw new System.NullReferenceException();
            if (value is RectangularArray rectangular) return Of(rectangular.TypeName());
            var name = Intrinsics.TypeNameOf(value);
            var type = Of(name);
            // An object of a class gives its class's handle, where its descriptor names the type (not a box's, whose name is its value's).
            if (type._handle == 0 && Intrinsics.ClassHandleOf(value) is var handle && handle != 0 && Intrinsics.HandleName(handle) == name) type._handle = handle;
            return type;
        }

        /// <summary>typeof(C) of a class: the type of its runtime name, which keeps the class's handle (_handle).</summary>
        public static RuntimeType OfClass(string fullName, nint handle)
        {
            var type = Of(fullName);
            if (type._handle == 0) type._handle = handle;
            return type;
        }

        /// <summary>A class reference's Type (ClassRef&lt;T&gt;.Type): the type of the handle's class, by its descriptor's name; a null handle fails.</summary>
        public static RuntimeType OfHandle(nint handle)
        {
            if (handle == 0) throw new System.NullReferenceException();
            return OfClass(Intrinsics.HandleName(handle), handle);
        }

        /// <summary>
        /// .NET's BaseType: a class's, its descriptor's base (System.Object's null); another type's by its kind, as .NET's: an array's
        /// System.Array, an enum's System.Enum, a struct's and a primitive's System.ValueType, an interface's and a pointer's null, and
        /// System.Object's of string, System.ValueType and System.Array; NotSupportedException for a type the program's tables do not
        /// describe (a type parameter, a delegate, a class whose handle no typeof, GetType() or class reference has given).
        /// </summary>
        public RuntimeType? BaseType
        {
            get
            {
                if (_handle != 0) return Intrinsics.HandleParent(_handle) is var parent && parent != 0 ? OfHandle(parent) : null;
                if (_parameter == null)
                {
                    switch (Parse(_fullName, out var inner, out _, out _))
                    {
                        case ArrayName:
                            return Of("System.Array");
                        case PointerName:
                            return null;
                    }
                    switch (_fullName)
                    {
                        case "System.Object":
                            return null;
                        case "System.String":
                        case "System.ValueType":
                        case "System.Array":
                            return Of("System.Object");
                        case "System.Enum":
                            return Of("System.ValueType");
                    }
                    if (EnumUnderlying != null) return Of("System.Enum");
                    if (IsPrimitiveName(_fullName)) return Of("System.ValueType");
                    switch (Intrinsics.TypeKind(Parse(_fullName, out var definition, out _, out _) == InstanceName ? definition : _fullName))
                    {
                        case "struct":
                            return Of("System.ValueType");
                        case "interface":
                            return null;
                    }
                }
                throw new System.NotSupportedException("The base type of '" + ToString() + "' is not known natively: only a class's, a struct's, an interface's, an enum's, an array's and a primitive type's are.");
            }
        }

        /// <summary>Whether a runtime name is a primitive type's, as .NET's IsPrimitive says.</summary>
        internal static bool IsPrimitiveName(string name) => name switch
        {
            "System.Boolean" or "System.Char" or "System.SByte" or "System.Byte" or "System.Int16" or "System.UInt16" or "System.Int32" or "System.UInt32"
                or "System.Int64" or "System.UInt64" or "System.Single" or "System.Double" or "System.IntPtr" or "System.UIntPtr" => true,
            _ => false,
        };

        /// <summary>.NET's IsSubclassOf: whether the type derives from another, not the type itself; a class's by its descriptors' chain.</summary>
        public bool IsSubclassOf(RuntimeType? c)
        {
            if (c == null) throw new System.ArgumentNullException("type");
            if (c == this) return false;
            if (_handle != 0 && c._handle != 0)
            {
                for (nint at = Intrinsics.HandleParent(_handle); at != 0; at = Intrinsics.HandleParent(at))
                    if (at == c._handle) return true;
                return false;
            }
            for (var b = BaseType; b != null; b = b.BaseType)
                if (b == c) return true;
            return false;
        }

        /// <summary>
        /// .NET's IsAssignableFrom: whether a value of another type is a value of this one: the type itself, one derived from it, any type
        /// for System.Object, its value's type for a nullable one, and an array of references of a type assignable to the element type for
        /// an array of the same rank; NotSupportedException for an interface, whose implementations the program's tables do not tell.
        /// </summary>
        public bool IsAssignableFrom(RuntimeType? c)
        {
            if (c == null) return false;
            if (c == this || _parameter == null && _fullName == "System.Object") return true;
            if (_handle != 0) return c.IsSubclassOf(this);
            if (_parameter == null)
            {
                int kind = Parse(_fullName, out var inner, out var rank, out var arguments);
                if (kind == InstanceName && inner == "System.Nullable`1" && arguments.Length == 1) return Of(arguments[0]) == c;
                if (kind == ArrayName && Parse(c._fullName, out var otherInner, out var otherRank, out _) == ArrayName && rank == otherRank)
                {
                    var element = Of(otherInner);
                    bool reference = element._handle != 0 || otherInner == "System.String" || otherInner == "System.Object" || element.IsArray;
                    return reference && Of(inner).IsAssignableFrom(element);
                }
                if (kind != ArrayName && kind != PointerName && Intrinsics.TypeKind(kind == InstanceName ? inner : _fullName) == "interface")
                    throw new System.NotSupportedException("Whether '" + c.ToString() + "' implements the interface '" + ToString() + "' is not known natively.");
            }
            return c.IsSubclassOf(this);
        }

        /// <summary>.NET's IsInstanceOfType: whether an object, not null, is a value of the type.</summary>
        public bool IsInstanceOfType(object? o) => o != null && IsAssignableFrom(OfObject(o));

        /// <summary>typeof(X[,]) and of more dimensions: the type of the arrays of a rank of an element type, by the element type's runtime name.</summary>
        public static RuntimeType OfRectangular(string elementName, int rank) => Of(elementName + "[" + new string(',', rank - 1) + "]");

        // The structure of a runtime name: what its last part is.
        const int PlainName = 0, ArrayName = 1, PointerName = 2, InstanceName = 3;

        /// <summary>
        /// A runtime name's structure: a pointer's element (X*), an array's element and its rank (X[], X[,]), a generic
        /// instantiation's definition and its arguments (Box`1[System.Int32,System.String], arguments split where no
        /// bracket is open), or a plain name.
        /// </summary>
        static int Parse(string name, out string inner, out int rank, out string[] arguments)
        {
            inner = name;
            rank = 0;
            arguments = new string[0];
            if (name.Length > 0 && name[name.Length - 1] == '*')
            {
                inner = name.Substring(0, name.Length - 1);
                return PointerName;
            }
            if (name.Length == 0 || name[name.Length - 1] != ']') return PlainName;
            int depth = 0, open = name.Length - 1;
            for (; open >= 0; open--)
            {
                if (name[open] == ']') depth++;
                else if (name[open] == '[' && --depth == 0) break;
            }
            if (open <= 0) return PlainName;
            inner = name.Substring(0, open);
            var content = name.Substring(open + 1, name.Length - open - 2);
            bool commas = true;
            for (int i = 0; i < content.Length; i++)
                if (content[i] != ',') commas = false;
            if (commas)
            {
                rank = content.Length + 1;
                return ArrayName;
            }
            arguments = Split(content);
            return InstanceName;
        }

        /// <summary>Names separated by commas where no bracket is open.</summary>
        static string[] Split(string content)
        {
            int count = 1, depth = 0;
            for (int i = 0; i < content.Length; i++)
                if (content[i] == '[') depth++;
                else if (content[i] == ']') depth--;
                else if (content[i] == ',' && depth == 0) count++;
            var parts = new string[count];
            int start = 0, part = 0;
            depth = 0;
            for (int i = 0; i <= content.Length; i++)
            {
                if (i < content.Length && content[i] == '[') depth++;
                else if (i < content.Length && content[i] == ']') depth--;
                else if (i == content.Length || content[i] == ',' && depth == 0)
                {
                    parts[part++] = content.Substring(start, i - start);
                    start = i + 1;
                }
            }
            return parts;
        }

        public string RuntimeName => _fullName;

        /// <summary>The class's handle, or 0 (_handle).</summary>
        public nint Handle => _handle;

        public bool IsGenericParameter => _parameter != null;

        /// <summary>
        /// .NET's FullName: the runtime name, but a generic instantiation's arguments each in brackets with its assembly
        /// (List`1[[System.Int32, System.Private.CoreLib, ...]]); null for a type parameter.
        /// </summary>
        public string? FullName
        {
            get
            {
                if (_parameter != null) return null;
                switch (Parse(_fullName, out var inner, out var rank, out var arguments))
                {
                    case PointerName:
                        return Of(inner).FullName is { } pointed ? pointed + "*" : null;
                    case ArrayName:
                        return Of(inner).FullName is { } element ? element + "[" + new string(',', rank - 1) + "]" : null;
                    case InstanceName:
                        var text = new System.Text.StringBuilder(inner);
                        text.Append('[');
                        for (int i = 0; i < arguments.Length; i++)
                        {
                            if (i > 0) text.Append(',');
                            if (Of(arguments[i]).AssemblyQualifiedName is not { } qualified)
                            {
                                Object.Free(text);
                                return null;
                            }
                            text.Append('[').Append(qualified).Append(']');
                        }
                        var full = text.Append(']').ToString();
                        Object.Free(text);
                        return full;
                    default:
                        return _fullName;
                }
            }
        }

        /// <summary>FullName and the defining assembly's display name; null for a type parameter.</summary>
        public string? AssemblyQualifiedName => FullName is { } full ? full + ", " + AssemblyName : null;

        /// <summary>
        /// The display name of the assembly that defines the type, or its element's or definition's: the frontend's table's
        /// (Intrinsics.AssemblyOf) by its outermost type's name, else System.Private.CoreLib's under System and the
        /// program's otherwise.
        /// </summary>
        public string AssemblyName
        {
            get
            {
                var definition = Definition;
                int plus = definition.IndexOf('+');
                var outermost = plus < 0 ? definition : definition.Substring(0, plus);
                return Intrinsics.AssemblyOf(outermost) ?? Intrinsics.AssemblyOf(outermost.StartsWith("System.", StringComparison.Ordinal) ? "!corelib" : "!program")!;
            }
        }

        /// <summary>The plain name under the type: an array's or a pointer's element's, an instantiation's definition's, or the name itself.</summary>
        string Definition
        {
            get
            {
                var name = _fullName;
                while (true)
                    switch (Parse(name, out var inner, out _, out _))
                    {
                        case PlainName: return name;
                        default: name = inner; break;
                    }
            }
        }

        /// <summary>The name without its namespace and enclosing types (List`1, Int32[]); a type parameter's own.</summary>
        public override string Name
        {
            get
            {
                if (_parameter != null) return _parameter;
                switch (Parse(_fullName, out var inner, out var rank, out _))
                {
                    case PointerName: return Of(inner).Name + "*";
                    case ArrayName: return Of(inner).Name + "[" + new string(',', rank - 1) + "]";
                    case InstanceName: return Of(inner).Name;
                    default:
                        int start = 0;
                        for (int i = 0; i < _fullName.Length; i++)
                            if (_fullName[i] == '.' || _fullName[i] == '+') start = i + 1;
                        return _fullName.Substring(start);
                }
            }
        }

        /// <summary>The namespace of the outermost type, or of the element's or definition's; null for none.</summary>
        public string? Namespace
        {
            get
            {
                if (_parameter != null) return null;
                var definition = Definition;
                int plus = definition.IndexOf('+');
                var outermost = plus < 0 ? definition : definition.Substring(0, plus);
                int dot = outermost.LastIndexOf('.');
                return dot < 0 ? null : outermost.Substring(0, dot);
            }
        }

        public bool IsArray => _parameter == null && Parse(_fullName, out _, out _, out _) == ArrayName;

        public bool IsPointer => _parameter == null && Parse(_fullName, out _, out _, out _) == PointerName;

        /// <summary>An array's or a pointer's element; null for another type.</summary>
        public RuntimeType? ElementType => _parameter == null && Parse(_fullName, out var inner, out _, out _) is ArrayName or PointerName ? Of(inner) : null;

        public int ArrayRank
        {
            get
            {
                if (_parameter != null || Parse(_fullName, out _, out var rank, out _) != ArrayName) throw new ArgumentException("Must be an array type.");
                return rank;
            }
        }

        /// <summary>Whether the type is generic: an instantiation, or a definition (its name or an enclosing type's has an arity).</summary>
        public bool IsGenericType => _parameter == null && Parse(_fullName, out _, out _, out _) switch
        {
            InstanceName => true,
            PlainName => _fullName.IndexOf('`') >= 0,
            _ => false,
        };

        public bool IsGenericTypeDefinition => _parameter == null && Parse(_fullName, out _, out _, out _) == PlainName && _fullName.IndexOf('`') >= 0;

        /// <summary>An instantiation's arguments; none for another type.</summary>
        public RuntimeType[] GenericTypeArguments
        {
            get
            {
                if (_parameter != null || Parse(_fullName, out _, out _, out var arguments) != InstanceName) return new RuntimeType[0];
                var types = new RuntimeType[arguments.Length];
                for (int i = 0; i < arguments.Length; i++) types[i] = Of(arguments[i]);
                return types;
            }
        }

        /// <summary>
        /// A definition's type parameters, its enclosing types' first, named as the frontend's table names them
        /// (Intrinsics.TypeParameterNames), or T1, T2… for a definition outside it; none for another type.
        /// </summary>
        public RuntimeType[] GenericTypeParameters
        {
            get
            {
                if (!IsGenericTypeDefinition) return new RuntimeType[0];
                int count = 0;
                for (int i = 0; i < _fullName.Length; i++)
                    if (_fullName[i] == '`')
                    {
                        int arity = 0;
                        for (int k = i + 1; k < _fullName.Length && _fullName[k] >= '0' && _fullName[k] <= '9'; k++) arity = arity * 10 + (_fullName[k] - '0');
                        count += arity;
                    }
                var names = Intrinsics.TypeParameterNames(_fullName);
                var named = names == null ? null : Split(names);
                var parameters = new RuntimeType[count];
                for (int i = 0; i < count; i++)
                    parameters[i] = Parameter(_fullName, i, named != null && i < named.Length ? named[i] : "T" + Number.Format(i + 1));
                return parameters;
            }
        }

        /// <summary>An instantiation's definition, a definition itself; InvalidOperationException for another type.</summary>
        public RuntimeType GenericTypeDefinition
        {
            get
            {
                if (_parameter == null)
                    switch (Parse(_fullName, out var inner, out _, out _))
                    {
                        case InstanceName: return Of(inner);
                        case PlainName when _fullName.IndexOf('`') >= 0: return this;
                    }
                throw new InvalidOperationException("This operation is only valid on generic types.");
            }
        }

        /// <summary>The type a nested type is declared in, an instantiation's definition's (open, as .NET's gives it); null for another type.</summary>
        public RuntimeType? DeclaringType
        {
            get
            {
                if (_parameter != null) return null;
                switch (Parse(_fullName, out var inner, out _, out _))
                {
                    case InstanceName: return Of(inner).DeclaringType;
                    case PlainName:
                        int plus = _fullName.LastIndexOf('+');
                        return plus < 0 ? null : Of(_fullName.Substring(0, plus));
                    default: return null;
                }
            }
        }

        /// <summary>An enum's underlying type, by the frontend's table of the module's enums (Intrinsics.EnumUnderlying); null for another type.</summary>
        public RuntimeType? EnumUnderlying => _parameter == null && Intrinsics.EnumUnderlying(_fullName) is { } underlying ? Of(underlying) : null;

        /// <summary>.NET's ToString: the runtime name; a generic definition's with its parameters' names (List`1[T]).</summary>
        public override string ToString()
        {
            if (_parameter != null) return _parameter;
            if (!IsGenericTypeDefinition) return _fullName;
            var parameters = GenericTypeParameters;
            var names = new string[parameters.Length];
            for (int i = 0; i < parameters.Length; i++) names[i] = parameters[i].Name;
            return _fullName + "[" + string.Join(",", names) + "]";
        }
    }

    /// <summary>The members of .NET's Type that the core implements, on its stand-in.</summary>
    static class TypeMembers
    {
        static RuntimeType Of(System.Type type) => (RuntimeType)(object)type;

        static System.Type Type(RuntimeType type) => (System.Type)(object)type;

        static System.Type[] Types(RuntimeType[] types)
        {
            var result = new System.Type[types.Length];
            for (int i = 0; i < types.Length; i++) result[i] = Type(types[i]);
            return result;
        }

        public static string? get_FullName(this System.Type type) => Of(type).FullName;

        public static string? get_AssemblyQualifiedName(this System.Type type) => Of(type).AssemblyQualifiedName;

        public static string? get_Namespace(this System.Type type) => Of(type).Namespace;

        public static bool Equals(this System.Type type, System.Type? o) => (object)type == (object?)o;

        /// <summary>The program's one assembly (TO-DO "M9: Reflection and Attributes").</summary>
        public static System.Reflection.Assembly get_Assembly(this System.Type type) => (System.Reflection.Assembly)(object)RuntimeAssembly.Program;

        /// <summary>Whether a type is one of .NET's primitive types, by its runtime name.</summary>
        public static bool get_IsPrimitive(this System.Type type) => Of(type).RuntimeName switch
        {
            "System.Boolean" or "System.Char" or "System.SByte" or "System.Byte" or "System.Int16" or "System.UInt16" or "System.Int32" or "System.UInt32"
                or "System.Int64" or "System.UInt64" or "System.IntPtr" or "System.UIntPtr" or "System.Single" or "System.Double" => true,
            _ => false,
        };

        // The structure of the type, as its runtime name and the frontend's tables tell it (TO-DO "M6: Binder: Type Reflection").
        public static bool get_IsArray(this System.Type type) => Of(type).IsArray;

        public static bool get_IsPointer(this System.Type type) => Of(type).IsPointer;

        public static bool get_IsByRef(this System.Type type) => false;

        public static bool get_HasElementType(this System.Type type) => Of(type).ElementType != null;

        public static System.Type? GetElementType(this System.Type type) => Of(type).ElementType is { } element ? Type(element) : null;

        public static int GetArrayRank(this System.Type type) => Of(type).ArrayRank;

        public static bool get_IsGenericType(this System.Type type) => Of(type).IsGenericType;

        public static bool get_IsGenericTypeDefinition(this System.Type type) => Of(type).IsGenericTypeDefinition;

        public static bool get_IsConstructedGenericType(this System.Type type) => Of(type).IsGenericType && !Of(type).IsGenericTypeDefinition;

        public static bool get_IsGenericParameter(this System.Type type) => Of(type).IsGenericParameter;

        public static bool get_ContainsGenericParameters(this System.Type type) => Of(type).IsGenericTypeDefinition || Of(type).IsGenericParameter;

        public static System.Type GetGenericTypeDefinition(this System.Type type) => Type(Of(type).GenericTypeDefinition);

        public static System.Type[] get_GenericTypeArguments(this System.Type type) => Types(Of(type).GenericTypeArguments);

        /// <summary>An instantiation's arguments, or a definition's parameters.</summary>
        public static System.Type[] GetGenericArguments(this System.Type type) =>
            Types(Of(type).IsGenericTypeDefinition ? Of(type).GenericTypeParameters : Of(type).GenericTypeArguments);

        public static System.Type? get_DeclaringType(this System.Type type) => Of(type).DeclaringType is { } declaring ? Type(declaring) : null;

        public static bool get_IsNested(this System.Type type) => Of(type).DeclaringType != null;

        public static bool get_IsEnum(this System.Type type) => Of(type).EnumUnderlying != null;

        public static System.Type? get_BaseType(this System.Type type) => Of(type).BaseType is { } baseType ? Type(baseType) : null;

        public static bool IsSubclassOf(this System.Type type, System.Type c) => Of(type).IsSubclassOf((RuntimeType?)(object?)c);

        public static bool IsAssignableFrom(this System.Type type, System.Type? c) => Of(type).IsAssignableFrom((RuntimeType?)(object?)c);

        public static bool IsInstanceOfType(this System.Type type, object? o) => Of(type).IsInstanceOfType(o);

        public static System.Type GetEnumUnderlyingType(this System.Type type) =>
            Of(type).EnumUnderlying is { } underlying ? Type(underlying) : throw new ArgumentException("Type provided must be an Enum.", "enumType");
    }

    /// <summary>The members of .NET's TypeInfo, the same stand-in.</summary>
    static class TypeInfoMembers
    {
        public static System.Type AsType(this System.Reflection.TypeInfo type) => (System.Type)(object)type;

        public static System.Type[] get_GenericTypeParameters(this System.Reflection.TypeInfo type)
        {
            var parameters = ((RuntimeType)(object)type).GenericTypeParameters;
            var result = new System.Type[parameters.Length];
            for (int i = 0; i < parameters.Length; i++) result[i] = (System.Type)(object)parameters[i];
            return result;
        }
    }

    /// <summary>The static members of .NET's Type that the core implements: equality is identity, one object per type.</summary>
    static class StaticTypeMembers
    {
        public static bool op_Equality(System.Type? left, System.Type? right) => (object?)left == (object?)right;

        public static bool op_Inequality(System.Type? left, System.Type? right) => (object?)left != (object?)right;
    }

    /// <summary>The static members of .NET's Enum that the core implements over types.</summary>
    static partial class StaticEnumMembers
    {
        public static System.Type GetUnderlyingType(System.Type enumType)
        {
            if (enumType == null) throw new ArgumentNullException(nameof(enumType));
            return ((RuntimeType)(object)enumType).EnumUnderlying is { } underlying ? (System.Type)(object)underlying : throw new ArgumentException("Type provided must be an Enum.", nameof(enumType));
        }
    }

    /// <summary>
    /// The static members of .NET's Activator that the core implements (the object model's part 4, Documents/architecture/
    /// object-model-v1-draft.md, section 4.6): CreateInstance(Type) of a class, by its handle, which the type keeps once a typeof, a
    /// GetType() or a class reference has given it, and the program's table of its classes' public parameterless constructors
    /// (Intrinsics.CreateInstance); MissingMethodException with .NET's message for an abstract class and one without such a
    /// constructor, NotSupportedException for a type without a handle (a value type, an interface, a generic class).
    /// </summary>
    static class StaticActivatorMembers
    {
        public static object? CreateInstance(System.Type type)
        {
            if (type == null) throw new ArgumentNullException("type");
            var runtime = (RuntimeType)(object)type;
            var handle = runtime.Handle;
            if (handle != 0 && Intrinsics.CreateInstance(handle) is { } made) return made;
            var name = runtime.RuntimeName;
            if (Intrinsics.TypeKind(name) == "abstract") throw new MissingMethodException("Cannot dynamically create an instance of type '" + name + "'. Reason: Cannot create an abstract class.");
            if (handle != 0) throw new MissingMethodException("Cannot dynamically create an instance of type '" + name + "'. Reason: No parameterless constructor defined.");
            throw new NotSupportedException("Activator.CreateInstance of '" + name + "' is not supported natively: only a class's objects are made by it.");
        }
    }

    /// <summary>The members of .NET's MemberInfo, Type's base, that the core implements on Type's stand-in.</summary>
    static class MemberInfoMembers
    {
        public static string get_Name(this System.Reflection.MemberInfo member) => ((RuntimeMember)(object)member).Name;
    }
}
