// System.Rtti's directive (TO-DO-PAS "Native Pascal: System.Rtti"): {$RTTI INHERIT|EXPLICIT [METHODS(set)] [FIELDS(set)]
// [PROPERTIES(set)]} sets, for the types declared after it, which visibilities' members System.Rtti describes: a set
// constructor of vcPrivate, vcProtected, vcPublic and vcPublished, with ranges, or DefaultMethodRttiVisibility,
// DefaultFieldRttiVisibility and DefaultPropertyRttiVisibility; a kind left out keeps its setting; Delphi's defaults (all
// fields, public and published methods and properties) where no directive is. A directive of any other form is E1030.
// uses System.Rtti binds the unit (NP0003 before it was given). Programs compiled from memory.
using NativePascal.Aster;
using NativePascal.Aster.Syntax;
using NativePascal.Aster.Text;
using NativePascal.Frontend.Binding;
using NativePascal.Frontend.Symbols;

namespace PascalSemantics;

static class RttiChecks
{
    const string Program = """
        program Described;
        uses System.Rtti;
        type
          TPlain = class
            F: Integer;
          end;
        {$RTTI EXPLICIT METHODS([vcPublic]) FIELDS([vcPrivate..vcProtected, vcPublished]) PROPERTIES([])}
          TNarrow = class
            F: Integer;
          end;
        {$RTTI INHERIT FIELDS([])}
          TInherit = class(TNarrow)
          end;
        {$rtti explicit methods(DefaultMethodRttiVisibility) fields(DefaultFieldRttiVisibility) properties(DefaultPropertyRttiVisibility)}
          TDefault = record
            F: Integer;
          end;
        begin
        end.
        """;

    const string Errors = """
        program Undescribed;
        {$RTTI}
        {$RTTI SOMETIMES}
        {$RTTI EXPLICIT METHODS([vcPublic)}
        {$RTTI EXPLICIT METHODS([vcNowhere])}
        {$RTTI EXPLICIT FIELDS(vcPublic)}
        {$RTTI EXPLICIT PROPERTIES([vcPublished..vcPrivate])}
        {$RTTI EXPLICIT METHODS([]) EVENTS([])}
        {$RTTI INHERIT METHODS([]);}
        begin
        end.
        """;

    public static void Run(Checks c)
    {
        var compilation = PascalCompilation.Create(SourceText.From(Program, @"C:\PascalSemantics\Described.dpr"), new CompilationOptions());
        c.Equal("", string.Join(" ", compilation.Diagnostics.Select(d => d.Id)), "the RTTI directives' program: " + string.Join("; ", compilation.Diagnostics));

        string Mask(string type, string kind)
        {
            var symbol = compilation.MainUnit!.Interface.Find(type)?.OfType<TypeSymbol>().FirstOrDefault();
            var settings = symbol?.Declaration?.FirstToken()?.Settings;
            if (settings is null) return "?";
            return (settings.RttiIsExplicit ? "E" : "I") + string.Concat(settings.RttiVisibilities(kind).Select(visible => visible ? '1' : '0'));
        }
        // Each mask: EXPLICIT or INHERIT, then private, protected, public and published.
        c.Equal("I0011 I1111 I0011", Mask("TPlain", CompilerSettings.RttiMethods) + " " + Mask("TPlain", CompilerSettings.RttiFields) + " "
            + Mask("TPlain", CompilerSettings.RttiProperties), "Delphi's defaults before any directive");
        c.Equal("E0010 E1101 E0000", Mask("TNarrow", CompilerSettings.RttiMethods) + " " + Mask("TNarrow", CompilerSettings.RttiFields) + " "
            + Mask("TNarrow", CompilerSettings.RttiProperties), "EXPLICIT with a set, a range and an empty set");
        c.Equal("I0010 I0000 I0000", Mask("TInherit", CompilerSettings.RttiMethods) + " " + Mask("TInherit", CompilerSettings.RttiFields) + " "
            + Mask("TInherit", CompilerSettings.RttiProperties), "INHERIT with one kind, the others kept");
        c.Equal("E0011 E1111 E0011", Mask("TDefault", CompilerSettings.RttiMethods) + " " + Mask("TDefault", CompilerSettings.RttiFields) + " "
            + Mask("TDefault", CompilerSettings.RttiProperties), "the Default constants, in lower case");

        var errors = PascalCompilation.Create(SourceText.From(Errors, @"C:\PascalSemantics\Undescribed.dpr"), new CompilationOptions());
        c.Equal("E1030 E1030 E1030 E1030 E1030 E1030 E1030 E1030", string.Join(" ", errors.Diagnostics.Select(d => d.Id)),
            "the RTTI directive's malformed forms: " + string.Join("; ", errors.Diagnostics));

        foreach (var name in (string[])["System.Rtti", "Rtti"])
        {
            var rtti = PascalCompilation.Create(SourceText.From($"program R; uses {name}; begin end.", @"C:\PascalSemantics\R.dpr"), new CompilationOptions());
            c.Equal("", string.Join(" ", rtti.Diagnostics.Select(d => d.Id)), "uses " + name + ": " + string.Join("; ", rtti.Diagnostics));
        }
    }
}
