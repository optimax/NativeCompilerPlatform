program SuccPredConstants;

{ Succ and Pred of integer constants as dcc64 37.0 folds them (TO-DO-PAS "Native Pascal: Succ and Pred of Typed Constants
  Folded as dcc64"): computed in the type Succ gives, an Integer for a type narrower than a Cardinal, a typecast's constant
  too (Byte(255), TR(10) of a subrange, High(Byte), a constant declared as Byte(255)), and untyped constants of their
  values: overloads rank them by their values, a variant takes the kind of their values, and one beyond a variable's type
  is assigned cut to it (W1012). }

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TR = 1..10;

const
  CB = Byte(255);
  CS = Succ(Byte(255));
  CP = Pred(Word(0));
  CT = Succ(TR(10));

procedure P(X: Byte); overload; begin Writeln('Byte ', X); end;
procedure P(X: ShortInt); overload; begin Writeln('ShortInt ', X); end;
procedure P(X: Word); overload; begin Writeln('Word ', X); end;
procedure P(X: SmallInt); overload; begin Writeln('SmallInt ', X); end;
procedure P(X: Integer); overload; begin Writeln('Integer ', X); end;
procedure P(X: Cardinal); overload; begin Writeln('Cardinal ', X); end;
procedure P(X: Int64); overload; begin Writeln('Int64 ', X); end;
procedure P(X: UInt64); overload; begin Writeln('UInt64 ', X); end;

var
  B: Byte; W: Word; I: Integer; V: Variant;
begin
  P(Succ(Byte(255))); P(Pred(Word(0))); P(Succ(Byte(3))); P(Pred(SmallInt(-32768))); P(Succ(Integer(5)));
  P(Succ(Cardinal(5))); P(Succ(Int64(5))); P(Succ(TR(10))); P(Succ(High(Byte))); P(Succ(CB)); P(CS); P(CP); P(CT);
  P(Succ(Cardinal(2147483647))); P(Pred(Cardinal(1))); P(Succ(ShortInt(127))); P(Pred(Byte(0)));
  Writeln(Succ(Byte(255)), ' ', Pred(Word(0)), ' ', CS, ' ', CP, ' ', CT, ' ', Succ(High(Word)), ' ', Pred(Low(SmallInt)));
  V := Succ(Byte(255)); Write(VarType(V), ' ');
  V := Pred(Word(0)); Write(VarType(V), ' ');
  V := Succ(Byte(3)); Write(VarType(V), ' ');
  V := CS; Write(VarType(V), ' ');
  V := CP; Write(VarType(V), ' ');
  V := Succ(Cardinal(5)); Write(VarType(V), ' ');
  V := Succ(Cardinal(2147483647)); Write(VarType(V), ' ');
  V := Succ(Int64(5)); Write(VarType(V), ' ');
  V := Succ(High(Word)); Writeln(VarType(V));
  B := Succ(Byte(255)); W := Pred(Word(0)); I := Succ(Byte(255)) * 2;
  Writeln(B, ' ', W, ' ', I, ' ', Succ(Byte(255)) + B, ' ', CS - 1, ' ', CP + 2);
end.
(* Output:
SmallInt 256
ShortInt -1
ShortInt 4
Integer -32769
ShortInt 6
ShortInt 6
ShortInt 6
ShortInt 11
SmallInt 256
SmallInt 256
SmallInt 256
ShortInt -1
ShortInt 11
Cardinal 2147483648
ShortInt 0
Byte 128
ShortInt -1
256 -1 256 -1 11 65536 -32769
18 16 17 18 16 17 19 20 19
0 65535 512 256 255 1
*)
