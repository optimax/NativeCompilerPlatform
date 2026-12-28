program LibraryLoader;
{ A Native Pascal library loaded by LoadLibrary (TO-DO-PAS "Native Pascal: Libraries"): its initialization when it is
  loaded, its exports found by GetProcAddress by their names and by index, and its finalization when FreeLibrary unloads
  it, before the program goes on. Its exports called through what GetProcAddress gives (TO-DO-PAS "Native Pascal: Calls
  Through GetProcAddress"): a Pointer cast to a procedural type, or given to one with @F := P, by name and by index,
  with integers, a Double, a PChar both ways, var parameters and a Boolean; nil where the export is not found; and a
  routine of a Windows DLL called so. The program holds its output, redirected, until its buffer of 128 bytes is full and
  until its end, as dcc64 37.0's program does, and the library writes its own at the end of each WriteLn (TO-DO-PAS
  "Native Pascal: A Text File's Buffer at Its End and Output's Buffer for Write Without a File"): the library's lines come
  where the program's buffer stood when they were written. }
uses
  Winapi.Windows;

type
  TAdd = function(A, B: Integer): Integer;
  TTwice = function(X: Double): Double;
  TGreet = function(Name, Buffer: PChar; Size: Integer): Integer;
  TSwap = procedure(var A, B: Integer);
  TCount = function: Integer;
  TIsOdd = function(N: Integer): Boolean;
  TStrLen = function(Text: PChar): Integer; stdcall;

var
  Handle: HMODULE;
  Add: TAdd;
  Twice: TTwice;
  Greet: TGreet;
  Swap: TSwap;
  Count: TCount;
  IsOdd: TIsOdd;
  StrLength: TStrLen;
  Buffer: array[0..31] of Char;
  X, Y: Integer;
begin
  WriteLn('program: loading');
  Handle := LoadLibrary('MathLib.dll');
  WriteLn('program: loaded ', Handle <> 0, ', IsLibrary ', IsLibrary);
  WriteLn('Add found: ', GetProcAddress(Handle, 'Add') <> nil);
  WriteLn('Double found: ', GetProcAddress(Handle, 'Double') <> nil, ', Twice not: ', GetProcAddress(Handle, 'Twice') = nil);
  WriteLn('index 7 is CallCount: ', GetProcAddress(Handle, PAnsiChar(NativeUInt(7))) = GetProcAddress(Handle, 'CallCount'));
  WriteLn('index 8 is IsOddNumber: ', GetProcAddress(Handle, PAnsiChar(NativeUInt(8))) = GetProcAddress(Handle, 'IsOddNumber'));

  Add := TAdd(GetProcAddress(Handle, 'Add'));
  WriteLn('Add(40, 2) = ', Add(40, 2));
  @Twice := GetProcAddress(Handle, 'Double');
  WriteLn('Double(1.25) = ', Twice(1.25):0:2);
  Greet := TGreet(GetProcAddress(Handle, 'Greet'));
  WriteLn('Greet: ', Greet('World', Buffer, Length(Buffer)), ' ', Buffer);
  @Swap := GetProcAddress(Handle, 'Swap');
  X := 1;
  Y := 2;
  Swap(X, Y);
  WriteLn('Swap: ', X, ' ', Y);
  Count := TCount(GetProcAddress(Handle, PAnsiChar(NativeUInt(7))));
  IsOdd := TIsOdd(GetProcAddress(Handle, PAnsiChar(NativeUInt(8))));
  WriteLn('by index: CallCount ', Count(), ', IsOddNumber ', IsOdd(3), ' ', IsOdd(4));
  Add := TAdd(GetProcAddress(Handle, 'Twice'));
  WriteLn('not found: ', Assigned(Add), ' ', @Add = nil);

  StrLength := TStrLen(GetProcAddress(GetModuleHandle('kernel32.dll'), 'lstrlenW'));
  WriteLn('lstrlenW: ', StrLength('Native Pascal'));

  WriteLn('program: freeing');
  WriteLn('program: freed ', FreeLibrary(Handle));
  WriteLn('program: ended');
end.

(* DLLs: MathLib *)
(* Output:
MathLib: initialization
MathLib: loaded, IsLibrary TRUE, HInstance set TRUE
program: loading
program: loaded TRUE, IsLibrary FALSE
Add found: TRUE
Double found: TRUE, Twice not: TRUE
index 7 is CallCount: TRUE
index 8 is IsOddNumber: TRUE
Add(40, 2) = 42
Double(1.25) = 2.50
Greet: 13 Hello, World!
Swap: 2 1
by index: CalMathLib: unloading
MathLib: finalization after 2 lines
lCount 4, IsOddNumber TRUE FALSE
not found: FALSE TRUE
lstrlenW: 13
program: freeing
program: freed TRUE
program: ended
*)
