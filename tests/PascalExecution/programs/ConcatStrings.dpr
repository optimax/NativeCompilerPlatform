program ConcatStrings;
{ Concat of strings as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: Concat of Strings Checked as dcc64's", its probes):
  one argument of another kind is that argument, of its type (I := Concat(5), Writeln(Concat(7)), a Double); strings
  joined with arrays of characters, PChars, Chars, Variants and AnsiStrings, a PChar or an array of characters first too.
  Written for these checks. }
{$APPTYPE CONSOLE}

var
  S: string;
  I: Integer;
  V: Variant;
  PC: PChar;
  C: Char;
  CA: array[0..2] of Char;
  R: Double;
  AS1: AnsiString;

begin
  I := Concat(5);
  Writeln(I);
  Writeln(Concat(7));
  R := Concat(2.5);
  Writeln(R:0:1);
  S := 'hello';
  PC := PChar(S);
  CA[0] := 'a'; CA[1] := 'b'; CA[2] := #0;
  C := 'z';
  Writeln(Concat(S, CA));
  Writeln(Concat(PC, S));
  Writeln(Concat(CA, S, C));
  V := 'var';
  Writeln(Concat(V));
  Writeln(Concat(S, V));
  Writeln(Concat(C, C, 'x'));
  Writeln(Concat(C));
  AS1 := 'ansi';
  Writeln(Concat(AS1, AS1));
end.

(* Output:
5
7
2.5
helloab
hellohello
abhelloz
var
hellovar
zzx
z
ansiansi
*)
