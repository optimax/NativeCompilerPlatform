// The debug data of a program's variables (TO-DO-PAS "Native Pascal: Debug Information From the Pascal Frontend"; debug
// information's part 3, Documents/architecture/native-debug-info-v1-draft.md, sections 4.2, 4.6 and 9): the module's listing with
// spans has each source variable's name, declaration and scope: a var section's locals and a function's parameters, Self and
// Result in the whole function, inline variables in their blocks (X and X$2 in two blocks, one in a repeat loop's and one in the
// main block's), a for var loop's variable in its loop and an exception handler's in its handler; an anonymous method's captured
// variables held by the frame's local and by the frame the anonymous method is given, the parameter its frame holds a copy of not
// described itself; no temporary described, and nothing of a routine compiled under {$L-} or {$D-}; and every statement lowered
// from the source spanned, every routine from its declaration's start to its end.
using NativeCompiler.FrontendContract;
using NativeCompiler.Hnir;
using NativeCompiler.Modules;
using NativePascal.Frontend;

namespace PascalSemantics;

static class DebugDataChecks
{
    const string Program = """
        program Debugged;

        uses System.SysUtils;

        type
          TCounter = class
            FCount: Integer;
            function Add(By: Integer): Integer;
          end;

        function TCounter.Add(By: Integer): Integer;
        begin
          Inc(FCount, By);
          Result := FCount;
        end;

        function Total(const Items: array of Integer; Scale: Integer): Integer;
        var
          Sum, I: Integer;
        begin
          Sum := 0;
          for I := 0 to High(Items) do
            Sum := Sum + Items[I] * Scale;
          begin
            var X := 1;
            Sum := Sum + X;
          end;
          begin
            var X: Integer := 2;
            Sum := Sum + X;
          end;
          for var K := 1 to 2 do
            Sum := Sum + K;
          try
            raise Exception.Create('odd');
          except
            on E: Exception do
              Sum := Sum + Length(E.Message);
          end;
          repeat
            var Step := 1;
            Inc(Sum, Step);
          until Sum > 0;
          Result := Sum;
        end;

        function MakeAdder(Seed: Integer): TFunc<Integer, Integer>;
        var
          Base: Integer;
        begin
          Base := Seed * 2;
          Result := function(V: Integer): Integer
            begin
              Result := V + Base + Seed;
            end;
        end;

        function Outer(const Step: Integer): Integer;
        var
          Count: Integer;

          procedure Bump;
          begin
            Inc(Count, Step);
          end;

        begin
          Count := 0;
          Bump;
          Result := Count;
        end;

        function Counted: Integer;

          procedure Fill;
          begin
            Result := 5;
          end;

        begin
          Fill;
        end;

        {$L-}
        function Hidden(N: Integer): Integer;
        var
          Twice: Integer;
        begin
          Twice := N * 2;
          Result := Twice;
        end;
        {$L+}

        {$D-}
        function Undebugged(N: Integer): Integer;
        begin
          Result := N + 1;
        end;
        {$D+}

        var
          Counter: TCounter;
        begin
          Counter := TCounter.Create;
          var Sum := Total([1, 2, 3], 2);
          WriteLn(Counter.Add(Sum) + MakeAdder(1)(2) + Outer(3) + Counted + Hidden(3) + Undebugged(4));
          Counter.Free;
        end.
        """;

    // A unit with a routine in an include file, written as a .nlib: its code's source files are both files, with their lines and
    // checksums, so that its code keeps its lines wherever it is joined (the draft's section 4.3), and its variables are described.
    const string Unit = "unit Shapes;\n\ninterface\n\nfunction Area(W, H: Integer): Integer;\nfunction Twice(N: Integer): Integer;\n\nimplementation\n\n"
        + "{$I Shapes.inc}\n\nfunction Twice(N: Integer): Integer;\nbegin\n  Result := N * 2;\nend;\n\nend.\n";
    const string Included = "function Area(W, H: Integer): Integer;\nvar\n  Product: Integer;\nbegin\n  Product := W * H;\n  Result := Product;\nend;\n";

    public static void Run(Checks c)
    {
        var folder = Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "debug-data")).FullName;
        var path = Path.Combine(folder, "Debugged.dpr");
        var frontend = new PascalFrontend();
        var built = frontend.Compile(new SourceModule("Debugged", [new SourceDocument(path, Program)]), new FrontendOptions(Verifier.PlatformCapabilities));
        var module = built.Module;
        c.Check(built.Succeeded && module is not null && Verifier.Verify(NlibJoin.Join(module, built.Join, built.WholeProgram).Module).IsEmpty,
            "a program with each kind of variable lowers, and its debug data verifies (NCP0041): " + string.Join("; ", built.Diagnostics));
        if (module is null) return;

        // The listing with spans, each place of the program `Debugged.dpr:line`, and the part of it a function's header begins.
        int LineOf(int offset) => Program.AsSpan(0, Math.Min(offset, Program.Length)).Count('\n') + 1;
        var listing = HnirText.Write(module, new HnirTextOptions { Locate = s => s.Document == path ? $"Debugged.dpr:{LineOf(s.Start)}" : $"{Path.GetFileName(s.Document)}@{s.Start}" });
        string FunctionListing(string function)
        {
            var at = listing.IndexOf($" {function}(", StringComparison.Ordinal);
            while (at >= 0 && string.CompareOrdinal(listing, listing.LastIndexOf('\n', at) + 1, "func ", 0, 5) != 0)
                at = listing.IndexOf($" {function}(", at + 1, StringComparison.Ordinal);
            if (at < 0) return "";
            var start = listing.LastIndexOf('\n', at) + 1;
            var end = listing.IndexOf("\n}\n", at, StringComparison.Ordinal);
            return listing[start..(end < 0 ? listing.Length : end + 3)];
        }
        var total = FunctionListing("Debugged.Total");
        string[] totalVariables =
        [
            "(Items: i32* = Items @Debugged.dpr:17, Items$high: i32, Scale: i32 = Scale @Debugged.dpr:17): i32", "  local Result: i32 = Result\n",
            "  local Sum: i32 = Sum @Debugged.dpr:19\n", "  local I: i32 = I @Debugged.dpr:19\n", "  local X: i32 = X @Debugged.dpr:25 in Debugged.dpr:24-27\n",
            "  local X$2: i32 = X @Debugged.dpr:29 in Debugged.dpr:28-31\n", "  local K: i32 = K @Debugged.dpr:32 in Debugged.dpr:32-33\n",
            "  local E: System.SysUtils.Exception = E @Debugged.dpr:37 in Debugged.dpr:37-38\n", "  local Step: i32 = Step @Debugged.dpr:41 in Debugged.dpr:40-43\n",
        ];
        c.Check(totalVariables.All(v => total.Contains(v, StringComparison.Ordinal)),
            "each source variable's name, declaration and scope: a var section's locals, Result and the parameters in the whole function, an open array's High "
            + "undescribed, X and X$2 in their blocks, a for var's variable in its loop, a handler's in its handler, a repeat loop's inline variable in the loop:\n" + total);
        var functions = module.Functions.ToDictionary(f => f.Name);
        var described = functions.TryGetValue("Debugged.Total", out var totalFunction) ? totalFunction.Locals.Where(l => l.Debug is not null).Select(l => l.Name).ToList() : [];
        c.Check(described.Order(StringComparer.Ordinal).SequenceEqual(["E", "I", "K", "Result", "Step", "Sum", "X", "X$2"]),
            "the frontend's temporaries are not described: " + string.Join(", ", described));
        c.Check(FunctionListing("Debugged.TCounter.Add").Contains("(Self: Debugged.TCounter = Self, By: i32 = By @Debugged.dpr:11): i32", StringComparison.Ordinal),
            "a method's Self and parameter:\n" + FunctionListing("Debugged.TCounter.Add"));
        c.Check(listing.Contains("  local Sum: i32 = Sum @Debugged.dpr:105 in Debugged.dpr:103-108\n", StringComparison.Ordinal),
            "the main block's inline variable in the main block:\n" + FunctionListing("$main"));

        // Captured variables, held by the frame's local and by the frame a function is given; a parameter or Result the frame holds a copy
        // of described by the copy only; a local or a const parameter only a nested routine uses, which the frame holds the address of, in
        // its own place (TO-DO-PAS "Native Pascal: A Const Interface Parameter a Nested Routine Uses").
        var (adder, anonymous) = (FunctionListing("Debugged.MakeAdder"), FunctionListing("Debugged.MakeAdder$anon1"));
        c.Check(adder.Contains(" Debugged.MakeAdder(Seed: i32): ", StringComparison.Ordinal)
            && adder.Contains("  local $frame: Debugged.MakeAdder$frame = $frame holds (Base = Base @Debugged.dpr:49, Seed = Seed @Debugged.dpr:47)\n", StringComparison.Ordinal)
            && anonymous.Contains("($given: Debugged.MakeAdder$frame = $given holds (Base = Base @Debugged.dpr:49, Seed = Seed @Debugged.dpr:47), V: i32 = V @Debugged.dpr:52): i32",
                StringComparison.Ordinal),
            "an anonymous method's captured local and parameter held by the frame's local and by the frame it is given, the parameter not described itself:\n" + adder + anonymous);
        var (outer, bump) = (FunctionListing("Debugged.Outer"), FunctionListing("Debugged.Outer.Bump"));
        c.Check(outer.Contains(" Debugged.Outer(Step: i32 = Step @Debugged.dpr:58): i32", StringComparison.Ordinal)
            && outer.Contains("  local $frame: Debugged.Outer$frame = $frame\n", StringComparison.Ordinal)
            && outer.Contains("  local Count: i32 = Count @Debugged.dpr:60\n", StringComparison.Ordinal)
            && bump.Contains("($given: Debugged.Outer$frame = $given): void", StringComparison.Ordinal),
            "a nested routine's const parameter and its local in their own places:\n" + outer + bump);
        var (counted, fill) = (FunctionListing("Debugged.Counted"), FunctionListing("Debugged.Counted.Fill"));
        c.Check(counted.Contains("  local $frame: Debugged.Counted$frame = $frame holds (Result = Result)\n", StringComparison.Ordinal)
            && counted.Contains("  local Result: i32\n", StringComparison.Ordinal)
            && fill.Contains("($given: Debugged.Counted$frame = $given holds (Result = Result)): void", StringComparison.Ordinal),
            "Result a nested routine sets held by the frames, the local Result not described:\n" + counted + fill);

        // {$L-} and {$D-}: nothing described.
        var (hidden, undebugged) = (FunctionListing("Debugged.Hidden"), FunctionListing("Debugged.Undebugged"));
        c.Check(hidden.Contains(" Debugged.Hidden(N: i32): i32", StringComparison.Ordinal) && hidden.Contains("  local Result: i32\n  local Twice: i32\n", StringComparison.Ordinal)
            && undebugged.Contains(" Debugged.Undebugged(N: i32): i32", StringComparison.Ordinal) && undebugged.Contains("  local Result: i32\n", StringComparison.Ordinal),
            "a routine compiled under {$L-} or {$D-} has no variable described:\n" + hidden + undebugged);

        // Every statement lowered from source spanned, a for loop's step and end test on the for's line, a repeat's end test on until's,
        // a handler's bookkeeping on its handler's, the return on the routine's end; every routine from its declaration's start to its end.
        (SortedSet<int> Lines, int Spanless) StatementLines(string function)
        {
            var lines = new SortedSet<int>();
            int spanless = 0;
            void Walk(Stmt s)
            {
                if (s.Span is { } span && span.Document == path) lines.Add(LineOf(span.Start));
                else if (s is not Block) spanless++;
                switch (s)
                {
                    case Block b: foreach (var inner in b.Statements) Walk(inner); break;
                    case If i: Walk(i.Then); if (i.Else is { } otherwise) Walk(otherwise); break;
                    case While w: Walk(w.Body); if (w.Step is { } step) Walk(step); break;
                    case BreakableBlock b: Walk(b.Body); break;
                    case Try t: Walk(t.Body); foreach (var handler in t.Catches) Walk(handler.Body); if (t.Finally is { } f) Walk(f); break;
                }
            }
            if (functions.TryGetValue(function, out var found)) Walk(found.Body);
            return (lines, spanless);
        }
        var (totalLines, totalSpanless) = StatementLines("Debugged.Total");
        var (mainLines, mainSpanless) = StatementLines("$main");
        // The main block's begin (103) too: System's _HoldOutput, called there (Lowerer.Context.cs, LowerMain).
        int[] totalStatements = [21, 22, 23, 25, 26, 29, 30, 32, 33, 34, 35, 37, 38, 40, 41, 42, 43, 44, 45], mainStatements = [103, 104, 105, 106, 107, 108];
        c.Check(totalSpanless == 0 && mainSpanless == 0 && totalLines.SetEquals(totalStatements) && mainLines.SetEquals(mainStatements),
            $"every statement lowered from the source has a span: Total's at {string.Join(",", totalLines)} ({totalSpanless} without), the main block's at "
            + $"{string.Join(",", mainLines)} ({mainSpanless} without)");
        (int, int)? LinesOf(string function) => functions.TryGetValue(function, out var f) && f.Span is { } s ? (LineOf(s.Start), LineOf(s.Start + s.Length - 1)) : null;
        c.Check(LinesOf("Debugged.Total") == (17, 45) && LinesOf("Debugged.TCounter.Add") == (11, 15) && LinesOf("Debugged.MakeAdder$anon1") == (52, 55)
            && LinesOf("Debugged.Outer.Bump") == (62, 65) && LinesOf("$main") == (103, 108),
            $"every routine spanned from its declaration's start to its end: Total {LinesOf("Debugged.Total")}, TCounter.Add {LinesOf("Debugged.TCounter.Add")}, "
            + $"the anonymous method {LinesOf("Debugged.MakeAdder$anon1")}, Bump {LinesOf("Debugged.Outer.Bump")}, the main block {LinesOf("$main")}");

        // A unit's .nlib (npas --emit-nlib): its code's source files, the unit's and its include file's, with their lines and checksums.
        var unitPath = Path.Combine(folder, "Shapes.pas");
        var includePath = Path.Combine(folder, "Shapes.inc");
        File.WriteAllText(unitPath, Unit);
        File.WriteAllText(includePath, Included);
        var nlib = Path.Combine(folder, "Shapes.nlib");
        var emitted = frontend.Compile(new SourceModule("Shapes", [new SourceDocument(unitPath, Unit)]), new FrontendOptions(Verifier.PlatformCapabilities) { EmitNlib = nlib });
        var code = File.Exists(nlib) ? UnitLibrary.Read(nlib).Library?.Code : null;
        var files = code?.SourceFiles.ToDictionary(f => f.Document) ?? [];
        bool Recorded(string file, string text) => files.TryGetValue(file, out var found) && SourceFiles.Of(file, text, File.ReadAllBytes(file)) is var expected
            && found.Checksum == expected.Checksum && found.LineLengths.SequenceEqual(expected.LineLengths) && found.LineLengths.Length == text.Count(ch => ch == '\n');
        var product = code?.Functions.FirstOrDefault(f => f.Name == "Shapes.Area")?.Locals.FirstOrDefault(l => l.Name == "Product")?.Debug;
        c.Check(emitted.Diagnostics.IsEmpty && Recorded(unitPath, Unit) && Recorded(includePath, Included)
            && product is { Name: "Product", Declared: { } declared, Scope: null } && declared.Document == includePath,
            $"a unit's .nlib has its code's source files, the unit's and its include file's, and its routine's variables: {string.Join("; ", emitted.Diagnostics)} "
            + $"files {string.Join(", ", files.Keys.Select(Path.GetFileName))}, Product {product}");
    }
}

