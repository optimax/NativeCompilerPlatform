// Microsoft's Windows metadata (Windows.Win32.winmd) read with System.Reflection.Metadata: its declarations indexed by
// name (functions and constants of each namespace's Apis class, types, enumerations' members), the types its signatures
// name, and the custom attributes the generator reads (GUIDs, typedefs, architectures, constants given as text). Only
// what Win64 (x64) has is indexed: a type declared once per architecture is taken in its x64 form.
using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;

namespace WinapiGenerator;

/// <summary>A type as a signature or a field names it.</summary>
abstract record TypeRef;
sealed record PrimitiveRef(PrimitiveTypeCode Code) : TypeRef;
sealed record DefinitionRef(TypeDefinitionHandle Handle) : TypeRef;
sealed record ExternalRef(string Namespace, string Name) : TypeRef;
sealed record PointerRef(TypeRef Element) : TypeRef;
sealed record ArrayRef(TypeRef Element, int Length) : TypeRef;
sealed record FunctionPointerRef : TypeRef;

enum Kind { Struct, Union, Enum, Typedef, Delegate, Interface, ComClass, Unsupported }

/// <summary>A declaration of the metadata, compared by identity.</summary>
abstract class Declaration(string name, string ns)
{
    public string Name { get; } = name;
    public string Namespace { get; } = ns;
    public override string ToString() => Namespace + "." + Name;
}

sealed class FunctionDeclaration(string name, string ns, MethodDefinitionHandle handle) : Declaration(name, ns)
{
    public MethodDefinitionHandle Handle { get; } = handle;
}

sealed class ConstantDeclaration(string name, string ns, FieldDefinitionHandle handle) : Declaration(name, ns)
{
    public FieldDefinitionHandle Handle { get; } = handle;
}

sealed class EnumMemberDeclaration(string name, string ns, TypeDefinitionHandle owner, FieldDefinitionHandle handle) : Declaration(name, ns)
{
    public TypeDefinitionHandle Owner { get; } = owner;
    public FieldDefinitionHandle Handle { get; } = handle;
}

sealed class TypeDeclaration(string name, string ns, TypeDefinitionHandle handle, Kind kind, TypeDeclaration? outer) : Declaration(name, ns)
{
    public TypeDefinitionHandle Handle { get; } = handle;
    public Kind Kind { get; } = kind;
    public TypeDeclaration? Outer { get; } = outer;
}

sealed class Winmd : IDisposable
{
    readonly FileStream stream;
    readonly PEReader pe;
    readonly Provider provider;
    readonly int archMask;
    readonly Dictionary<string, TypeDefinitionHandle> byFullName = new(StringComparer.Ordinal);
    readonly Dictionary<TypeDefinitionHandle, TypeDeclaration> types = new();

    public MetadataReader Md { get; }

    /// <summary>Every declaration by its name, ignoring case.</summary>
    public Dictionary<string, List<Declaration>> ByName { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Types by their name's letters and digits alone, ignoring case (RTL_CRITICAL_SECTION as RTLCRITICALSECTION).</summary>
    public Dictionary<string, List<TypeDeclaration>> TypesByLetters { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Winmd(string path, int archMask = 2)
    {
        this.archMask = archMask;
        stream = File.OpenRead(path);
        pe = new PEReader(stream);
        Md = pe.GetMetadataReader();
        provider = new Provider(this);
        Index();
    }

    public void Dispose()
    {
        pe.Dispose();
        stream.Dispose();
    }

    public string String(StringHandle handle) => Md.GetString(handle);

    public static string Letters(string name) => new(name.Where(char.IsLetterOrDigit).ToArray());

    void Index()
    {
        foreach (var handle in Md.TypeDefinitions)
        {
            var type = Md.GetTypeDefinition(handle);
            if (!type.GetDeclaringType().IsNil) continue;
            var ns = String(type.Namespace);
            var name = String(type.Name);
            if (ns.Length == 0 || !SupportsArch(type.GetCustomAttributes())) continue;
            if (name == "Apis")
            {
                foreach (var methodHandle in type.GetMethods())
                {
                    var method = Md.GetMethodDefinition(methodHandle);
                    if (!SupportsArch(method.GetCustomAttributes())) continue;
                    Add(new FunctionDeclaration(String(method.Name), ns, methodHandle));
                }
                foreach (var fieldHandle in type.GetFields())
                {
                    var field = Md.GetFieldDefinition(fieldHandle);
                    Add(new ConstantDeclaration(String(field.Name), ns, fieldHandle));
                }
                continue;
            }
            if (byFullName.ContainsKey(ns + "." + name)) continue;
            Register(handle, ns + "." + name);
            var declaration = TypeOf(handle);
            Add(declaration);
            var letters = Letters(name);
            if (!TypesByLetters.TryGetValue(letters, out var list)) TypesByLetters[letters] = list = [];
            list.Add(declaration);
            if (declaration.Kind == Kind.Enum)
                foreach (var fieldHandle in type.GetFields())
                {
                    var field = Md.GetFieldDefinition(fieldHandle);
                    if ((field.Attributes & FieldAttributes.Static) == 0) continue;
                    Add(new EnumMemberDeclaration(String(field.Name), ns, handle, fieldHandle));
                }
        }
    }

    void Register(TypeDefinitionHandle handle, string fullName)
    {
        byFullName.TryAdd(fullName, handle);
        foreach (var nested in Md.GetTypeDefinition(handle).GetNestedTypes())
            Register(nested, fullName + "/" + String(Md.GetTypeDefinition(nested).Name));
    }

    void Add(Declaration declaration)
    {
        if (!ByName.TryGetValue(declaration.Name, out var list)) ByName[declaration.Name] = list = [];
        list.Add(declaration);
    }

    /// <summary>The declaration of a type definition, nested ones included.</summary>
    public TypeDeclaration TypeOf(TypeDefinitionHandle handle)
    {
        if (types.TryGetValue(handle, out var known)) return known;
        var type = Md.GetTypeDefinition(handle);
        var outerHandle = type.GetDeclaringType();
        var outer = outerHandle.IsNil ? null : TypeOf(outerHandle);
        var declaration = new TypeDeclaration(String(type.Name), outer?.Namespace ?? String(type.Namespace), handle, KindOf(type), outer);
        types[handle] = declaration;
        return declaration;
    }

    Kind KindOf(TypeDefinition type)
    {
        if ((type.Attributes & TypeAttributes.ClassSemanticsMask) == TypeAttributes.Interface) return Kind.Interface;
        var baseName = BaseName(type);
        if (baseName == "System.Enum") return Kind.Enum;
        if (baseName == "System.MulticastDelegate") return Kind.Delegate;
        if (baseName != "System.ValueType") return Kind.Unsupported;
        if (HasAttribute(type.GetCustomAttributes(), "NativeTypedefAttribute") || HasAttribute(type.GetCustomAttributes(), "MetadataTypedefAttribute"))
            return Kind.Typedef;
        if (type.GetFields().Count == 0 && HasAttribute(type.GetCustomAttributes(), "GuidAttribute")) return Kind.ComClass;
        if ((type.Attributes & TypeAttributes.LayoutMask) == TypeAttributes.ExplicitLayout) return Kind.Union;
        return Kind.Struct;
    }

    string BaseName(TypeDefinition type)
    {
        if (type.BaseType.IsNil) return "";
        if (type.BaseType.Kind == HandleKind.TypeReference)
        {
            var reference = Md.GetTypeReference((TypeReferenceHandle)type.BaseType);
            return String(reference.Namespace) + "." + String(reference.Name);
        }
        return "";
    }

    // Custom attributes.

    public string AttributeName(CustomAttribute attribute)
    {
        switch (attribute.Constructor.Kind)
        {
            case HandleKind.MemberReference:
            {
                var member = Md.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                if (member.Parent.Kind == HandleKind.TypeReference) return String(Md.GetTypeReference((TypeReferenceHandle)member.Parent).Name);
                if (member.Parent.Kind == HandleKind.TypeDefinition) return String(Md.GetTypeDefinition((TypeDefinitionHandle)member.Parent).Name);
                return "";
            }
            case HandleKind.MethodDefinition:
            {
                var method = Md.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor);
                return String(Md.GetTypeDefinition(method.GetDeclaringType()).Name);
            }
            default:
                return "";
        }
    }

    /// <summary>The value blob of the first attribute of the name, its prolog (01 00) skipped, or null.</summary>
    public byte[]? Attribute(CustomAttributeHandleCollection handles, string name)
    {
        foreach (var handle in handles)
        {
            var attribute = Md.GetCustomAttribute(handle);
            if (AttributeName(attribute) != name) continue;
            var blob = Md.GetBlobBytes(attribute.Value);
            return blob.Length >= 2 ? blob[2..] : [];
        }
        return null;
    }

    public bool HasAttribute(CustomAttributeHandleCollection handles, string name) => Attribute(handles, name) is not null;

    public static string FullNameOf(TypeDeclaration type) =>
        type.Outer is { } outer ? FullNameOf(outer) + "/" + type.Name : type.Namespace + "." + type.Name;

    public TypeDeclaration? FindByFullName(string fullName) =>
        byFullName.TryGetValue(fullName, out var handle) ? TypeOf(handle) : null;

    public FunctionDeclaration? FindFunction(string ns, string name) =>
        ByName.TryGetValue(name, out var list)
            ? list.OfType<FunctionDeclaration>().FirstOrDefault(f => f.Namespace == ns && f.Name == name)
            : null;

    bool SupportsArch(CustomAttributeHandleCollection handles)
    {
        // SupportedArchitectureAttribute(Architecture): None 0, X86 1, X64 2, Arm64 4.
        var value = Attribute(handles, "SupportedArchitectureAttribute");
        return value is null || value.Length < 4 || (BitConverter.ToInt32(value, 0) & archMask) != 0;
    }

    /// <summary>The GUID a GuidAttribute gives (uint, ushort, ushort, 8 bytes), or null.</summary>
    public Guid? GuidOf(CustomAttributeHandleCollection handles)
    {
        var value = Attribute(handles, "GuidAttribute");
        if (value is null || value.Length < 16) return null;
        return new Guid(BitConverter.ToUInt32(value, 0), BitConverter.ToUInt16(value, 4), BitConverter.ToUInt16(value, 6),
            value[8], value[9], value[10], value[11], value[12], value[13], value[14], value[15]);
    }

    /// <summary>The first argument of an attribute that takes a string (a SerString: its length packed, then UTF-8), or null.</summary>
    public string? StringArgument(CustomAttributeHandleCollection handles, string name)
    {
        var value = Attribute(handles, name);
        if (value is null || value.Length == 0 || value[0] == 0xFF) return null;
        int length, offset;
        if ((value[0] & 0x80) == 0) { length = value[0]; offset = 1; }
        else if ((value[0] & 0xC0) == 0x80) { length = ((value[0] & 0x3F) << 8) | value[1]; offset = 2; }
        else { length = ((value[0] & 0x1F) << 24) | (value[1] << 16) | (value[2] << 8) | value[3]; offset = 4; }
        return Encoding.UTF8.GetString(value, offset, Math.Min(length, value.Length - offset));
    }

    // Signatures.

    public MethodSignature<TypeRef> SignatureOf(MethodDefinitionHandle handle) => Md.GetMethodDefinition(handle).DecodeSignature(provider, null);

    public TypeRef FieldType(FieldDefinitionHandle handle) => Md.GetFieldDefinition(handle).DecodeSignature(provider, null);

    /// <summary>A type reference as a definition of this metadata where it is one, else as an external type.</summary>
    public TypeRef Resolve(TypeReferenceHandle handle)
    {
        if (byFullName.TryGetValue(FullName(handle), out var definition)) return new DefinitionRef(definition);
        var reference = Md.GetTypeReference(handle);
        return new ExternalRef(String(reference.Namespace), String(reference.Name));
    }

    public TypeRef Resolve(EntityHandle handle) => handle.Kind switch
    {
        HandleKind.TypeDefinition => new DefinitionRef((TypeDefinitionHandle)handle),
        HandleKind.TypeReference => Resolve((TypeReferenceHandle)handle),
        _ => new FunctionPointerRef(),
    };

    string FullName(TypeReferenceHandle handle)
    {
        var reference = Md.GetTypeReference(handle);
        var name = String(reference.Name);
        if (reference.ResolutionScope.Kind == HandleKind.TypeReference) return FullName((TypeReferenceHandle)reference.ResolutionScope) + "/" + name;
        return String(reference.Namespace) + "." + name;
    }

    /// <summary>A typedef's or an enumeration's one instance field (Value, value__).</summary>
    public TypeRef? ValueField(TypeDefinitionHandle handle)
    {
        foreach (var fieldHandle in Md.GetTypeDefinition(handle).GetFields())
        {
            var field = Md.GetFieldDefinition(fieldHandle);
            if ((field.Attributes & FieldAttributes.Static) == 0) return FieldType(fieldHandle);
        }
        return null;
    }

    sealed class Provider(Winmd winmd) : ISignatureTypeProvider<TypeRef, object?>
    {
        public TypeRef GetArrayType(TypeRef element, ArrayShape shape) => new ArrayRef(element, shape.Sizes.Length > 0 ? shape.Sizes[0] : 0);
        public TypeRef GetByReferenceType(TypeRef element) => new PointerRef(element);
        public TypeRef GetFunctionPointerType(MethodSignature<TypeRef> signature) => new FunctionPointerRef();
        public TypeRef GetGenericInstantiation(TypeRef generic, ImmutableArray<TypeRef> arguments) => new FunctionPointerRef();
        public TypeRef GetGenericMethodParameter(object? context, int index) => new FunctionPointerRef();
        public TypeRef GetGenericTypeParameter(object? context, int index) => new FunctionPointerRef();
        public TypeRef GetModifiedType(TypeRef modifier, TypeRef unmodified, bool isRequired) => unmodified;
        public TypeRef GetPinnedType(TypeRef element) => element;
        public TypeRef GetPointerType(TypeRef element) => new PointerRef(element);
        public TypeRef GetPrimitiveType(PrimitiveTypeCode code) => new PrimitiveRef(code);
        public TypeRef GetSZArrayType(TypeRef element) => new ArrayRef(element, 0);
        public TypeRef GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind) => new DefinitionRef(handle);
        public TypeRef GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind) => winmd.Resolve(handle);
        public TypeRef GetTypeFromSpecification(MetadataReader reader, object? context, TypeSpecificationHandle handle, byte rawTypeKind) => new FunctionPointerRef();
    }
}
