program LibraryUser;
{ A Native Pascal library loaded by external (TO-DO-PAS "Native Pascal: Libraries"): MathLib's routines imported by their
  names, by a name of their own and by index; a PChar both ways; var parameters; a Boolean; the library's HInstance its
  module's handle, the program's its own; the library's initialization before the program, and its finalization after
  it, when Windows unloads it. }
uses
  Winapi.Windows;

function Add(A, B: Integer): Integer; external 'MathLib.dll';
function Doubled(X: Double): Double; external 'MathLib.dll' name 'Double';
function Greet(Name, Buffer: PChar; Size: Integer): Integer; external 'MathLib.dll';
procedure Swap(var A, B: Integer); external 'MathLib.dll';
function CallCount: Integer; external 'MathLib.dll' index 7;
function IsOddNumber(N: Integer): Boolean; external 'MathLib.dll' index 8;
function Instance: HINST; external 'MathLib.dll';

var
  Buffer: array[0..63] of Char;
  A, B: Integer;
  Name: string;
begin
  WriteLn('program: started');
  WriteLn('Add: ', Add(40, 2));
  WriteLn('Double: ', Doubled(1.25):0:2);
  Name := 'World';
  WriteLn('Greet: ', Greet(PChar(Name), @Buffer[0], Length(Buffer)), ' ', PChar(@Buffer[0]));
  A := 1;
  B := 2;
  Swap(A, B);
  WriteLn('Swap: ', A, ' ', B);
  WriteLn('IsOddNumber: ', IsOddNumber(7), ' ', IsOddNumber(8));
  WriteLn('CallCount: ', CallCount);
  WriteLn('HInstance: ', Instance = GetModuleHandle('MathLib.dll'), ' ', HInstance = GetModuleHandle(nil));
  WriteLn('program: ended');
end.

(* DLLs: MathLib *)
(* Output:
MathLib: initialization
MathLib: loaded, IsLibrary TRUE, HInstance set TRUE
program: started
Add: 42
Double: 2.50
Greet: 13 Hello, World!
Swap: 2 1
IsOddNumber: TRUE FALSE
CallCount: 4
HInstance: TRUE TRUE
program: ended
MathLib: unloading
MathLib: finalization after 2 lines
*)
