# AsterSyntax

TO-DO-PAS "Aster: The Syntax Tree": writes the syntax node classes of Aster, the Native Pascal parser, and in the same way those of Caesar, the Native C parser (`src\frontends\c\NativeC.Parser\Syntax`). Aster's are `src\frontends\pascal\NativePascal.Parser\Syntax\SyntaxNodes.Generated.cs`, and the node kinds between the markers `// <nodes>` and `// </nodes>` of `SyntaxKind.cs`, from `Syntax\Syntax.txt`.

```bash
python tools/AsterSyntax/generate.py            # write them
python tools/AsterSyntax/generate.py --check    # write nothing; exit 1 if either file is stale
```

Run it after `Syntax.txt` changes, then build. `--check` is among the Pascal line's checks after each task (`implementation-pas.md`, section 3).

## What it writes

- For each `abstract Name : Base` line, an abstract partial class with a protected constructor taking the kind and the slots.
- For each `node Name : Base` line, a sealed partial class: a constructor taking its children in source order, which it passes to `SyntaxNode` as its slots with the kind `Name` without `Syntax`, and a property per child reading its slot (`token`, `token?`, `node`, `node?`, `list` for a `SyntaxList<T>`, `seplist` for a `SeparatedSyntaxList<T>`, `tokens` for a `SyntaxTokenList`). A parameter named after a C# keyword gets an `@`.
- The text after ` -- ` on a line becomes the class's or property's summary.
- It checks that each base is an abstract class of the file, that names end in `Syntax`, that a node's fields are unique, and that each field's type is a class of the file.

The generated file keeps the line ends the file had; `--check` compares without them. The generator is Python (3.11 or later) so that it needs no build; nothing of the compiler runs it.
