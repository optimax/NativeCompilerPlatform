// Resource strings (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups"). Native Pascal
// puts no string table in the program: a resource string named is its text, as a string constant's; @S is the address of
// its TResStringRec, a global whose Module is nil and whose Identifier $init sets to the address of its characters, which
// System's LoadResString reads as Delphi's Vcl.Buttons and SysUtils' CreateRes give it (BitBtnCaptions: array of Pointer
// = (nil, @SOKButton, …)). A unit's resource strings' TResStringRecs are its globals, in its .nlib too.
// An interface type's name as a true constant (Winapi.ShlObj's IDefViewID = IUnknown) is its GUID, as the name is where a
// TGUID is expected (Lowerer.Interfaces.cs, InterfaceGuid); both are lowered from the constant's value (Lowerer.Names.cs).
using NativeCompiler.Hnir;
using NativePascal.Aster.Syntax;
using NativePascal.Frontend.Symbols;
using H = NativeCompiler.Hnir;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>A resource string's TResStringRec: the global, made when first named, whose Identifier $init sets to its characters' address.</summary>
    string ResourceRecord(ConstantSymbol resource, SyntaxNode at)
    {
        bool made = globalNames.ContainsKey(resource);
        var record = SystemTypeSymbol("TResStringRec");
        var name = GlobalOf(resource, record, null, at);
        if (made || FromLibrary(resource)) return name;
        string? text = resource.ValueSyntax is { } syntax ? compilation.GetConstantValue(syntax) switch
        {
            string value => value,
            char value => value.ToString(),
            _ => null,
        } : null;
        if (text is null)
        {
            Refuse(at, "this resource string");
            return name;
        }
        var identifier = AllFields(TypeRelations.Root(record)).First(field => field.Name.Equals("Identifier", StringComparison.OrdinalIgnoreCase));
        var characters = LiteralChars(text, new PointerType(HType.Char), at);
        initContext ??= new FunctionContext(null);
        initStatements.Add(new Assign(FieldOf(new GlobalRef(name), record, identifier, at), new H.Convert(characters, Lower(identifier.Type, at))));
        return name;
    }
}
