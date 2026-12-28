// Helpers (TO-DO-PAS "Native Pascal: Helpers"). A helper's method is lowered as a method of the type it extends: a class
// helper's takes the object as its Self (Lowerer.Classes.cs), a class method of it the class reference; a record or
// type helper's takes the value it is called on by reference, as a record's method takes its record (Lowerer.Methods.cs),
// the value of a constant or a call held in a temporary for it, so that the method may change a variable it is called
// on, as Delphi's may. Its static and class methods are static functions. Which helper's member a name finds is the
// binder's (Binding/Binder.Helpers.cs); a helper's virtual methods are refused, as Delphi gives a helper no table.
using NativePascal.Frontend.Symbols;

namespace NativePascal.Frontend.Lowering;

sealed partial class Lowerer
{
    /// <summary>The type a helper's method or property extends; null for any other symbol (a helper's class var among them).</summary>
    static TypeSymbol? HelperOwner(Symbol symbol) =>
        symbol is RoutineSymbol or PropertySymbol && symbol.Container is TypeSymbol { TypeKind: TypeKind.Helper, ElementType: { } extended } ? extended : null;
}
