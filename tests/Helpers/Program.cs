// Checks of the Stage 0 helper library (TO-DO "M6: Stage 0 Helper Library"; Plan §4.7, §9.3, §16 item 22):
// Object.Free(o), o.Free() and Object.FreeAndNil(ref v) behave as Stage 0 promises on .NET, and C# binds them, and
// rejects FreeAndNil's arguments, as Plan §4.7's implementation notes say; Object.AcquireException (NC-006) is the
// identity in Stage 0. Returns 1 if any check fails.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

int checks = 0, failures = 0;
void Check(bool ok, string what)
{
    checks++;
    if (!ok) { failures++; Console.Error.WriteLine("CHECK failed: " + what); }
}
bool Throws(Action action)
{
    try { action(); return false; }
    catch (InvalidOperationException) { return true; }
}

// 1. Null is fine for both forms.
object? nothing = null;
Check(!Throws(() => Object.Free(null)) && !Throws(() => nothing.Free()), "Free of null does nothing");

// 2. A native class object is freed once; a second Free is reported (the debug check of NC-003.1, in Stage 0).
var person = new Person();
Check(!Throws(() => person.Free()), "o.Free() of a class object");
Check(Throws(() => Object.Free(person)), "a second Free of the same object is reported");

// 3. What only a native class object may be: strings, arrays, delegates and boxes are refused (NC-002).
Check(Throws(() => Object.Free("text")), "Free of a string is refused");
Check(Throws(() => Object.Free(new int[1])), "Free of an array is refused");
Check(Throws(() => Object.Free((Action)(() => { }))), "Free of a delegate is refused");
Check(Throws(() => Object.Free((object)5)), "Free of a box is refused");

// 3a. An array reached through an interface or object is left to its count natively, and so in Stage 0 (TO-DO "Native C#:
//     LINQ's Empty Arrays", the user's answer (b)): .NET's LINQ returns [] where the core returns an iterator to free.
int[] numbers = [1, 2];
IEnumerable<int> sequence = numbers;
object arrayObject = numbers;
Check(!Throws(() => Object.Free(sequence)) && !Throws(() => sequence.Free()) && !Throws(() => sequence.Free()), "Free of an array through an interface does nothing, twice too");
Check(!Throws(() => Object.Free(arrayObject)), "Free of an array through object does nothing");
Check(!Throws(() => numbers.Take(0).Free()) && !Throws(() => Array.Empty<int>().Where(n => n > 0).Free()), "Free of LINQ's empty arrays does nothing");
Check(Throws(() => numbers.Free()) && Throws(() => Object.Free((Array)numbers)), "Free of a statically typed array is refused");
int[]? noNumbers = null;
Check(!Throws(() => noNumbers.Free()) && !Throws(() => Object.Free(noNumbers)), "Free of a null array does nothing");
int[]? heldArray = [3];
Check(Throws(() => Object.FreeAndNil(ref heldArray)) && heldArray is null, "FreeAndNil of an array variable is refused, after clearing it");
IEnumerable<int>? heldSequence = numbers;
Check(!Throws(() => Object.FreeAndNil(ref heldSequence)) && heldSequence is null, "FreeAndNil of an array through an interface clears the variable");

// 4. FreeAndNil clears the variable, then frees: even when the Free fails, the variable is already null.
Person? p = new Person();
Object.FreeAndNil(ref p);
Check(p is null, "FreeAndNil clears the variable");
Object.FreeAndNil(ref p);
Check(p is null, "FreeAndNil of a null variable does nothing");
Person? alias = person;   // freed in 2
Check(Throws(() => Object.FreeAndNil(ref alias)) && alias is null, "the variable is cleared before the Free that fails");

// 5. C# binds both forms, infers T, and rejects what FreeAndNil cannot take (Plan §4.7, implementation notes).
//    The helper's metadata names System.Object through the System.Runtime facade, so the probe needs it too.
var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
string[] Errors(string body) =>
    CSharpCompilation.Create("probe",
            [CSharpSyntaxTree.ParseText("using System; class Person { } class Res : IDisposable { public void Dispose() { } }\n" + body,
                new CSharpParseOptions(LanguageVersion.CSharp14))],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
             MetadataReference.CreateFromFile(Path.Combine(runtime, "System.Runtime.dll")),
             MetadataReference.CreateFromFile(typeof(NativeObjectLifetime).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable))
        .GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.Id).ToArray();
var bound = Errors("class C { void M(Person p, Person? q) { Object.Free(p); p.Free(); q.Free(); Object.FreeAndNil(ref q); } }");
Check(bound.Length == 0, "Object.Free(o), o.Free() and Object.FreeAndNil(ref v) bind: " + string.Join(", ", bound));
Check(Errors("class C { Person? P { get; set; } void M() { Object.FreeAndNil(ref P); } }").Contains("CS0206"), "a property is rejected (CS0206)");
Check(Errors("class C { static readonly Person? F = null; void M() { Object.FreeAndNil(ref F); } }").Contains("CS0199"), "a static read-only field is rejected (CS0199)");
Check(Errors("class C { readonly Person? f = null; void M() { Object.FreeAndNil(ref f); } }").Contains("CS0192"), "an instance read-only field is rejected (CS0192)");
Check(Errors("class C { void M() { using (var r = new Res()) { Object.FreeAndNil(ref r); } } }").Contains("CS1657"), "a using variable is rejected (CS1657)");
Check(Errors("class C { void M() { int i = 0; Object.FreeAndNil(ref i); } }").Contains("CS0452"), "a value type is rejected (CS0452)");

// 6. Object.AcquireException keeps a caught exception natively (NC-006); in Stage 0 it returns it, and C# binds it.
var error = new InvalidOperationException("kept");
Check(ReferenceEquals(Object.AcquireException(error), error), "Object.AcquireException returns its argument in Stage 0");
Check(Errors("class C { Exception M(Exception e) => Object.AcquireException(e); }").Length == 0, "Object.AcquireException(e) binds with T inferred");

if (failures > 0)
{
    Console.Error.WriteLine($"FAIL: {failures} of {checks} checks failed");
    return 1;
}
Console.WriteLine($"PASS: {checks} checks: Free, FreeAndNil and AcquireException in Stage 0, and how C# binds and rejects them");
return 0;

sealed class Person;
