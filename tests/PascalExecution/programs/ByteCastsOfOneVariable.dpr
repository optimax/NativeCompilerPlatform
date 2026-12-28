program ByteCastsOfOneVariable;
{ Typecasts of one variable to two types of one byte, one signed and one not (an enumeration of negative values and one
  over 127, ShortInt and Byte), each widened by its own type's sign, as dcc64 37.0 widens them at -O0 (TO-DO-PAS "Native
  Pascal: A Signed Enumeration Cast of a Pointer Parameter Widened Without Its Sign, as dcc64"): Integer(TNeg(X)) of
  $FFFF0080 is -128 and Ord(TBig(X)) 128 wherever X is, a parameter, a local or a global, a pointer or an integer. At -O2,
  dcc64's optimizer widens the later of two such casts of one variable in a routine as it widened the first, of either
  sign (its program writes "param after unsigned 128 128", "param before unsigned -128 -128", "param bytes 128 128 128"
  and so on); npas widens each by its type at both levels (the Language Reference's section 15, point 2). Its expected
  output is dcc64's at -O0. }

{$APPTYPE CONSOLE}

type
  TBig = (d0, d1, d200 = 200);
  TNeg = (n0 = -5, n1 = 5);

var
  G: Pointer;

procedure AfterUnsigned(X: Pointer);
begin
  WriteLn('param after unsigned ', Ord(TBig(X)), ' ', Integer(TNeg(X)));
end;

procedure BeforeUnsigned(X: Pointer);
begin
  WriteLn('param before unsigned ', Integer(TNeg(X)), ' ', Ord(TBig(X)));
end;

procedure Bytes(X: Pointer);
begin
  WriteLn('param bytes ', Byte(X), ' ', ShortInt(X), ' ', Integer(ShortInt(X)));
end;

procedure Local(X: Pointer);
var
  L: Pointer;
begin
  L := X;
  WriteLn('local after unsigned ', Ord(TBig(L)), ' ', Integer(TNeg(L)));
end;

procedure Statements(X: Pointer);
var
  A, B: Integer;
begin
  A := Ord(TBig(X));
  B := Integer(TNeg(X));
  WriteLn('statements ', A, ' ', B);
end;

procedure IntegerParameter(X: Integer);
begin
  WriteLn('integer param ', Ord(TBig(X)), ' ', Integer(TNeg(X)), ' ', Byte(X), ' ', ShortInt(X));
end;

begin
  AfterUnsigned(Pointer($FFFF0080));
  BeforeUnsigned(Pointer($FFFF0080));
  Bytes(Pointer($FFFF0080));
  Local(Pointer($FFFF0080));
  Statements(Pointer($FFFF0080));
  IntegerParameter(Integer($FFFF0080));
  G := Pointer($FFFF0080);
  WriteLn('global after unsigned ', Ord(TBig(G)), ' ', Integer(TNeg(G)));
  WriteLn('global bytes ', Byte(G), ' ', ShortInt(G));
end.

(* Output:
param after unsigned 128 -128
param before unsigned -128 128
param bytes 128 -128 -128
local after unsigned 128 -128
statements 128 -128
integer param 128 -128 128 -128
global after unsigned 128 -128
global bytes 128 -128
*)
