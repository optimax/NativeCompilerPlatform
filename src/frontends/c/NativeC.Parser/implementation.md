# NativeC.Parser — Implementation

**Caesar**, the Native C parser: C17 source to a full-fidelity syntax tree, as Roslyn's parser is for C# and Aster for Pascal. The design is `Documents\architecture\native-c-v1-draft.md`, sections 2 and 3; the state is in this folder's `HANDOFF.md`.

## Rules

- **No references.** Caesar references nothing of the platform: the frontend, tools and checks use it. Its diagnostics (`CaesarDiagnostic`, codes `NCC10xx` for the lexer and the preprocessor) are its own; the frontend passes them on.
- **Namespaces:** `NativeC.Caesar`, with `NativeC.Caesar.Text` and `NativeC.Caesar.Syntax`; the assembly is `NativeC.Parser`, after its folder.
- **Compilable natively,** as Aster is: no reflection, no LINQ, and no capturing lambda where code runs for each token.
- Nothing is copied from another C compiler or library.

## Tokens and Trivia

- **Fidelity:** every character of a file is in one token's text or one trivia, so a file's tokens and trivia put together are the file. A token's trailing trivia is its line's white space and comments and the line end; the rest before a token is its leading trivia, where directives (`DirectiveTrivia`), text a conditional leaves out (`DisabledTextTrivia`) and macros' uses (`MacroUseTrivia`, one for each token of the use) are.
- **Included files** are spliced: each token and trivia has the file it is in as its `Source`, and each file comes back from its own.
- **A token of a macro** has an `Expansion`: the outermost macro's name and the place of its use, where messages point (`Location`). Its `Position` and `Source` are those of the text it was written in. `WriteTo` leaves its text out, which the file does not have.
- **Splices** (a backslash at a line's end) stay in `Text` and are left out of `ValueText`.
- **Values:** `IntegerValue` and `FloatingValue` (rounded once to its type, hexadecimal ones too), and `LiteralText` for character constants and strings, whose units are asked for in 1, 2 or 4 bytes, since `wchar_t` is the target's.
- **Names of C23** (`bool`, `true`, `nullptr`) and `u8'x'` are not keywords or literals: the dialect is C17.

## The Preprocessor

- **Three files:** `Preprocessor.cs` reads files and directives, `Preprocessor.Macros.cs` defines and expands, `Preprocessor.Conditions.cs` evaluates `#if`.
- **Expansion** is Prosser's algorithm: each token carries a `HideSet`, the macros it is not to be expanded as again, an immutable list that tokens share. A use's result is put back before the tokens that follow and read again with them, so a function-like macro's arguments may come from the file after it. A directive between a macro's name and its `(`, or in its arguments, is carried out.
- **Beyond C17:** `, ## __VA_ARGS__` as in GNU C, `#elifdef`, `#elifndef`, `#warning` and `__has_include` as in C23, `__COUNTER__`, `#pragma once`.
- **`#pragma pack`** and `_Pragma("pack(…)")` set the `Pack` of the tokens after them, for the layout of structs; other pragmas do nothing.
- **`__DATE__` and `__TIME__`** are the options', not the clock's, so that a build can be repeated.
- **Headers** are looked for in the including file's folder (a quoted name), then the include folders, then the system's.

## The Tree and the Parser

- **Nodes** are generated (`Syntax\SyntaxNodes.Generated.cs`, and the node kinds in `SyntaxKind.cs`) from `Syntax\Syntax.txt` by `tools\AsterSyntax\generate.py`, which writes Aster's too. Change `Syntax.txt`, never the generated file, and run the tool. A node's children are its slots in source order; lists are nodes. A node's constructor makes it its child nodes' parent; tokens have none.
- **`SyntaxTree.Parse`** gives a translation unit's tree, the diagnostics of the lexer, the preprocessor and the parser (`NCC11xx`) in the order they were read, and the files included.
- **The parser** is recursive descent that looks ahead and never goes back. It recurses as deep as the source nests, so a caller runs it on a large stack; chains of operators and commas are loops.
- **`typedef` names** are the one thing of names it knows: scopes of ordinary identifiers, each a `typedef` or not. A name is declared as its declarator ends, before its initializer; a parameter's scope is its prototype's, and, for a definition, its body's too. In specifiers a `typedef` name is a type only where none was named before it (`unsigned T;` declares `T`).
- **An unknown type's name** (`Foo x;`) is taken as a type and reported once, so that the declaration is still read. A declaration without a type is `NCC1104`.
- **What C allows less of** than the grammar here is the frontend's to refuse: the left of an assignment, the combinations of type words, where `static` and qualifiers may stand in an array.
- **Errors:** one for each token the parser is at. A token expected and not there is a missing one, without text; tokens passed over are trivia of the next. So a source with errors comes back whole too.
- **Words of other compilers** that headers for Windows use are read: `__declspec(…)`, `__attribute__((…))` and `[[…]]` with their tokens as they are, `__cdecl`, `__stdcall`, `__fastcall`, `__inline`. `__builtin_va_arg`, `__builtin_offsetof` and `__builtin_va_list` are what Native C's own headers use.

## Checks

`tests\CaesarParser` returns 1 if any check fails. `LexerChecks`: each form of a token with its value and trivia, and sources given back; `PreprocessorChecks`: macros, the standard's examples 3, 4, 5 and 7 of 6.10.3, conditionals, includes, the other directives, with their diagnostics, and each source given back; `ParserChecks`: expressions with their operations in parentheses, declarators in cdecl's words, `typedef` names, statements, errors and where they are reported, a sample cut or added to at every place, deep nesting, and a large source whose time must not grow worse than its size.
