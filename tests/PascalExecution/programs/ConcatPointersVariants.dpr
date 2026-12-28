program ConcatPointersVariants;

{ Concat of a character pointer and integers, and of a Variant with other values, its arguments joined left to right as +
  joins two operands, as dcc64 37.0 computes it (TO-DO-PAS "Native Pascal: Concat of a PChar or a Variant With an Integer
  Lowered", its probes): a PChar or a PAnsiChar beside an integer the pointer moved on, the integer before it too, a
  string after it joined to its characters; a Variant beside an integer, a real, a string, a Boolean or a Variant their
  sum or their join, of the kind the Variants' + gives it, Null beside an integer Null. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.Variants;

var
  PC, PC2: PChar;
  PA, PA2: PAnsiChar;
  V, V2: Variant;
  I: Integer;
  S: string;
  B: Byte;
  L: Int64;

begin
  PC := 'Hello';
  PA := 'World';
  I := 2;
  B := 1;
  L := 3;
  PC2 := Concat(PC, 2);
  Writeln(PC2);
  Writeln(Concat(PC, 1), ' ', Concat(PC, I), ' ', Concat(PC, B), ' ', Concat(PC, L), ' ', Concat(PC, 1, 2));
  PA2 := Concat(PA, 2);
  Writeln(PA2, ' ', Concat(PA, I));
  Writeln(Concat(2, PC), ' ', Concat(I, PC), ' ', Concat(1, PA));
  Writeln(Concat(PC, 'x'), ' ', Concat(PC, 2, 'x'));
  V := 10;
  V2 := Concat(V, 5);
  Writeln(V2, ' ', VarType(V2));
  Writeln(Concat(V, I), ' ', Concat(V, V), ' ', Concat(V, 1, 2));
  V := 'ab';
  Writeln(Concat(V, 'c'), ' ', VarType(Concat(V, 'c')), ' ', Concat(V, V));
  V := 1.5;
  Writeln(Concat(V, 2), ' ', Concat(2, V), ' ', Concat(I, V));
  S := Concat(V, 5);
  Writeln(S);
  V := 3;
  S := '7';
  Writeln(Concat(S, V), ' ', VarType(Concat(S, V)), ' ', Concat(V, S), ' ', Concat(S, S, V));
  Writeln(Concat(V, I, 2.5), ' ', Concat(V, True), ' ', VarType(Concat(V, True)));
  V := Null;
  Writeln(VarIsNull(Concat(V, 5)));
end.

(* Output:
llo
ello llo ello lo lo
rld rld
llo llo orld
Hellox llox
15 3
12 20 13
abc 258 abab
3.5 3.5 3.5
6.5
10 5 10 80
7.5 2 3
TRUE
*)
