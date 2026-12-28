# Exception Lifetime v1 — Draft

**Status:** Decided (2026-10-31: the user's answer in TO-DO "M8: Freeing Handled Exceptions", as recommended; the acquiring call is `Object.AcquireException`), and implemented in M8 except what section 3 lists. Details NC-006's rule that "exception objects have runtime-owned active lifetimes; explicit retention is required to keep an exception beyond its active handling context" ([decision record](../decisions/NC-006-native-exceptions.md)); milestone M8 (Plan §7, §13). Companion to the [strings and lifetime draft](strings-and-lifetime-v1-draft.md).

NC-006 says that the runtime owns an exception while it is active, and that the program must retain one explicitly to keep it longer. It does not say when the active lifetime ends, who frees the object then, or how a program retains it. Before M8, the platform never freed an exception object: every exception a program threw and handled leaked.

## 1. The rule proposed

Delphi's rule, which NC-006's wording already follows: the runtime frees an exception once nothing handles it any more, unless the program has acquired it.

1. **Throwing gives the exception to the runtime.** From `throw e` on, the runtime owns `e`. The platform's own exceptions (`NullReferenceException` for a null access, `DivideByZeroException`, …) belong to the runtime from their creation. An exception object that is created but not thrown is an ordinary native object, which its creator frees.
2. **A catch clause holds what it caught.** While a clause that took an exception runs, the exception stays alive, and its variable can be used.
3. **The runtime frees it when handling ends.** That happens when the clause completes, by reaching its end or by leaving with `return`, `break`, `continue` or `goto`. It also happens when the clause is left by another exception and a handler takes that one.
4. **A rethrow keeps it alive.** `throw;`, or `throw e;` with the caught object, makes the exception active again. The clause that catches it next holds it, and handling ends there.
5. **A replaced exception is freed.** An exception that a `finally` replaces with another one (C#'s rule: the new exception continues, the old one is lost) is freed when a handler takes the replacement. The same holds for an exception that a filter raises and that makes the filter decline (C#: the filter is false).
6. **Acquiring keeps it.** `Object.AcquireException(e)` (Delphi's `AcquireExceptionObject`) takes the exception out of the runtime's hands: handling no longer frees it, and the program frees it with `Object.Free` like any native object, or throws it again, which gives it back to the runtime.
7. **An inner exception belongs to its outer one.** `new WrapperException(message, e)` acquires `e`, and `Exception`'s destructor frees `InnerException`. C#'s common wrapping pattern, `catch (IOException e) { throw new ParseError("…", e); }`, then neither leaks nor dangles.
8. **Freeing an exception the runtime owns is an error.** In debug builds, NC-003.1's registry reports it as it reports a double free, whether it happens through `Object.Free(e)` inside the clause or through a reference kept past the clause.

| Case | Who frees the exception, and when |
|---|---|
| `catch (E e) { … }` completes, or is left by `return`, `break`, `continue`, `goto` | the runtime, at that exit |
| `catch (E e) { throw; }`, or `throw e;` | the runtime, when the clause that catches it again completes |
| `catch (E e) { throw new F(); }` | the runtime frees `e` when a handler takes the `F` |
| `catch (E e) { throw new F("…", e); }` | the `F`'s destructor, through `InnerException` |
| `finally { throw new F(); }` while `E` unwinds | the runtime frees `E` when a handler takes the `F` |
| an exception inside a filter, which declines | the runtime, when a handler takes the exception being filtered, or another one, above where the filter's was raised |
| `catch (E e) { saved = Object.AcquireException(e); }` | the program, with `Object.Free(saved)` |
| unhandled: the process ends | nobody |

## 2. Why this rule

- It is NC-006's own wording: an active lifetime owned by the runtime, and explicit retention beyond it.
- Ported C# code does not free exceptions; under this rule it needs no change unless it keeps an exception past its clause. Such code is rare in the parser.
- Delphi programmers know the rule and the escape hatch, and Native C#'s explicit `Free` and `FreeAndNil` already follow Delphi.
- It costs nothing on the normal path. The work happens when an exception is thrown and caught, which C# code treats as exceptional.

The alternatives:

- **(b) The program frees every exception it catches.** This is simple for the platform, but every ported `catch` leaks unless it is edited, and it contradicts NC-006's runtime-owned lifetimes.
- **(c) Counted exceptions.** Exceptions would be reference-counted like strings, so that storing one retains it. But native classes are not counted (NC-001), user exception classes derive from `Exception`, and a field of a class type is a plain reference. This changes the type model for one hierarchy.

## 3. How it is implemented

M8 implements rules 1 to 4, 6 and 7, and TO-DO "Native C#: Exceptions a Finally Replaces" rule 5. A clause's hold is in the exception itself, since it lives in the clause's own frame: an unwind that removes the frame runs the clause's `finally`, which releases the hold. An exception that no clause holds, a replaced one or one a filter raised, ends with the unwinding that carried it, and that needs the per-thread records with stack positions first sketched here.

- **State.** `System.Exception` (native-core source, `runtime\NativeCore\System\Exception.cs`) has an internal field, the atomic count of its owners: each thread it is in flight on, each clause that holds it, each task and outer exception that keeps it, and a bit of its own while it is acquired; whoever's change ends the count frees it, so that owners letting go on two threads free it once (TO-DO "Native C#: The Other Exception Owners That Let Go on Two Threads"). Each thread has two lists in `NativeCore.ExceptionLifetime` (`runtime\NativeCore\NativeCore\ExceptionLifetime.cs`), of its exceptions in flight and of its filters' acceptances, each entry with a stack position: the room left on the stack there, the platform's `StackAvailable`, which it measures in a function of its own that the function asking calls, so a throw and a handler of one function measure the same. The C# frontend calls `ExceptionLifetime`, and all of it is ordinary Native C#.
- **Throw.** Every `throw e;`, throw expression and switch-expression failure passes the object through `Thrown`: in flight, raised at this position, and no longer acquired (rule 6: throwing gives it back). `throw;` throws the clause's hidden local (below) through it. The platform's failures go through it too: the frontend makes, for each failure class the backend raises, a constructor `$raised()` that calls the class's constructor and then `Thrown` (`Module.Failures`).
- **Filters.** Every clause's filter is `Accepted(e, condition, position)`, with the clause's `when`, or true: where the condition holds, the runtime notes that this clause took `e` and where its filter ran, and counts `e`'s flight from there. Windows runs filters in the first pass, and the backend's filter binds the clause's variable then; a `finally` run in the second pass may raise another exception, whose own first pass reaches the same clause and binds its variable again. The clause therefore takes its exception from these notes.
- **Catch.** The frontend keeps each clause's exception in a hidden local (`$caught<n>`). The clause's body calls `Caught`, which gives the exception accepted last by a filter that ran below the handler's frame and drops the notes before it there, dispatches that a later exception cut short. The hidden local and the clause's variable are bound to what it gives: not in flight, one hold more. The clause's block then runs in a `try` whose `finally` calls `Released` (one hold fewer). `Released` frees the exception when no clause holds it, it is not in flight again and it is not acquired. Every exit of the clause runs that `finally`: its end, `return`, `break`, `continue`, `goto`, and another exception. Windows runs it in the second pass, once a handler has taken the other exception, so an outer filter still sees the first one, as an inner exception for instance.
- **Replaced exceptions** (rule 5). `Caught` also ends the flight of every other exception in flight that was raised at or below the handler's frame: the unwinding that would have carried it on is gone. It frees each that nothing holds, acquired or keeps: one that a `finally` replaced, and one that a filter raised and the backend's filter handler swallowed.
- **Another language's handler** (TO-DO "Platform: A Catch of Any Object, for Pascal's Catch-Alls"; `pascal-csharp-across-draft.md`, 8.8 and 8.10). A Pascal catch-all is HNIR's catch of any object, which hands what it takes to `System.Object`'s `Caught` role, the core's `ExceptionLifetime.CaughtElsewhere`: a C# exception's flight ends there, and the Pascal handler holds it and frees it by Delphi's rule (as its handling ends, unless kept), through HNIR's `Free`, which runs `~Exception`. Without it, the exception would stay on the thread's list, and the next C# clause entered at or above where it was raised would free it as one a `finally` replaced, a second time. `raise;` in the Pascal handler throws it on without `Thrown`, so a C# clause that catches it then holds and frees it as rule 3 has it, and a C# `finally` that replaces it loses it (a leak). A C# exception that a C# clause still holds and that its code throws again into a Pascal catch-all is freed there while the C# clause holds it; the platform does not detect it.
- **Acquire.** `Object.AcquireException(e)` is in the helper library (`src\frontends\csharp\NativeCSharp.Helpers`): the identity in Stage 0, and natively the core's `Acquire`. Its `T` is constrained to a class, since natively `System.Exception` is the core's; the frontend refuses an argument that is not a native exception.
- **Inner exceptions.** `Exception(message, inner)` acquires `inner`, and `~Exception` lets go of it (`Disowned`): it frees it, unless a clause still holds it or it is in flight, in which case its handling frees it when it ends.
- **Not implemented, and a limit:**
  - Rule 8's debug check: `Object.Free(e)` inside the clause that holds `e` is a double free when the clause ends, not a reported error, until NC-003.1's registry exists natively.
  - A failed construction's exception, which the platform's own clause (`$new.<constructor>`) throws on without `Thrown`, counts its flight from where the constructor raised it until a clause's filter accepts it again. A handler inside a `when` of a filter run meanwhile, at a frame above that place, would end its flight early and free it: that takes a constructor that raised further down the stack than the dispatcher's frames reach.
- **Stage 0.** On the CLR, `Object.AcquireException` returns its argument and does nothing else, and the garbage collector reclaims exceptions. A program that follows the rule behaves alike in both stages.
- **Tests.** `tests\NativeExecution`: `exception-freeing`, a native-only fixture whose exception class counts its destructor's runs, checks each case at the moment the rule frees it; `exception-freeing-results` agrees with the CLR and leaves nothing alive natively. A `Released` that frees an exception thrown again makes them fail. `exception-replacing` checks rule 5 the same way: a `finally` replacing an exception, a rethrow and a double replacement, a filter's exception, and the platform's failures replaced, replacing and in a filter; `exception-replacing-results` agrees with the CLR, including a clause whose variable a nested dispatch bound again (a `finally` that catches an exception which reached the outer clause's filter first), and leaves nothing alive.

## 4. Open points

- Whether the frontend should warn when a caught exception's variable is stored in a field, an array element or a captured variable, or returned, without being acquired. Such a warning would be an approximation, since it cannot follow every alias.
- Threads: the state in an exception assumes one thread handles it at a time. Native C# has no threads yet.
- Exceptions across native modules (Plan §16, item 8): which module's runtime owns an exception that crosses a module boundary.
