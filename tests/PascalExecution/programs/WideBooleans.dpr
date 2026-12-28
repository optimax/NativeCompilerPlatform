program WideBooleans;
{ ByteBool, WordBool and LongBool as dcc64 37.0 stores and converts them (TO-DO-PAS "Native Pascal: ByteBool, WordBool and
  LongBool's True as All Ones"): a truth converted to one is all ones or 0 (from True, a Boolean variable, a comparison, not,
  and, or, xor, Odd, a constant typecast, another of them of a different size, a variant; assigned, in a field, a typed
  constant, passed, a default parameter, a result); the bits kept from one of the same type and from an integer's typecast;
  a typecast of a Boolean of the same size its bits; Ord and a widening typecast sign-extending; Booleans of any size
  compared as truths; a for loop of a ByteBool from False to True running no time, True being -1. dcc64 prints the same. }
{$APPTYPE CONSOLE}
uses
  System.Variants;
type
  TRec = record B: ByteBool; W: WordBool; L: LongBool; end;
const
  CW: WordBool = True;
  CA: array[0..1] of LongBool = (True, False);
  CB = ByteBool(True);
var
  B: ByteBool; W, W2: WordBool; L: LongBool; Flag: Boolean; X: Integer; R: TRec; I64: Int64; V: Variant;
procedure TakeW(Value: WordBool); begin WriteLn('param ', SmallInt(Value)); end;
procedure TakeB(Value: Boolean); begin WriteLn('boolparam ', Ord(Value), ' ', Value); end;
procedure Defaulted(Value: WordBool = True); begin WriteLn('default ', SmallInt(Value)); end;
function GetL: LongBool; begin Result := True; end;
function GetW(N: Integer): WordBool; begin Result := N > 0; end;
begin
  B := True; W := True; L := True;
  WriteLn('constants ', Byte(B), ' ', SmallInt(W), ' ', Integer(L));
  Flag := True;
  B := Flag; W := Flag; L := Flag;
  WriteLn('variables ', Byte(B), ' ', SmallInt(W), ' ', Integer(L));
  X := 5;
  B := X > 0; W := X > 0; L := X > 0;
  WriteLn('comparisons ', Byte(B), ' ', SmallInt(W), ' ', Integer(L));
  B := ByteBool(1); W := WordBool(2); L := LongBool(3);
  WriteLn('casts ', Byte(B), ' ', SmallInt(W), ' ', Integer(L), ' ', B, ' ', W, ' ', L, ' ', Ord(B), ' ', Ord(W), ' ', Ord(L));
  B := ByteBool(0); W := WordBool(0); L := LongBool(-5);
  WriteLn('constant casts ', Byte(B), ' ', SmallInt(W), ' ', Integer(L), ' ', Byte(CB), ' ', Integer(LongBool(True)));
  W := True;
  Flag := W;
  WriteLn('back ', Ord(Flag), ' ', Flag);
  R.B := True; R.W := True; R.L := True;
  WriteLn('fields ', Byte(R.B), ' ', SmallInt(R.W), ' ', Integer(R.L));
  WriteLn('typed ', SmallInt(CW), ' ', Integer(CA[0]), ' ', Integer(CA[1]));
  TakeW(True);
  Defaulted;
  WriteLn('result ', Integer(GetL), ' ', SmallInt(GetW(3)), ' ', SmallInt(GetW(-3)));
  B := True; W := True; L := True;
  B := not B; W := not W; L := not L;
  WriteLn('not ', Byte(B), ' ', SmallInt(W), ' ', Integer(L));
  W := False; L := not W; B := not B;
  WriteLn('not false ', SmallInt(not W), ' ', Integer(L), ' ', Byte(B));
  X := 1;
  B := ByteBool(X); W := WordBool(X); L := LongBool(X);
  WriteLn('integer casts ', Byte(B), ' ', SmallInt(W), ' ', Integer(L), ' ', Ord(B), ' ', Ord(W), ' ', Ord(L));
  WriteLn('truths ', B, ' ', W, ' ', L, ' ', not W);
  if W then WriteLn('if TRUE') else WriteLn('if FALSE');
  TakeB(W);
  L := B;
  WriteLn('other size ', Integer(L));
  W := WordBool(X); W := W;
  WriteLn('same type ', SmallInt(W));
  B := ByteBool(W); L := LongBool(W); W2 := WordBool(ByteBool(X));
  WriteLn('wide casts ', Byte(B), ' ', Integer(L), ' ', SmallInt(W2));
  Flag := True;
  B := ByteBool(Flag); W := WordBool(Flag); L := LongBool(Flag);
  WriteLn('boolean casts ', Byte(B), ' ', SmallInt(W), ' ', Integer(L));
  W := WordBool(X); L := True;
  WriteLn('operator casts ', SmallInt(W and W), ' ', SmallInt(W or False), ' ', Integer(L and L), ' ', Integer(not L));
  W := W and L; L := L or B; B := B xor B;
  WriteLn('operators ', SmallInt(W), ' ', Integer(L), ' ', Byte(B));
  L := Odd(X);
  WriteLn('odd ', Integer(L));
  W := WordBool(X); W2 := True;
  WriteLn('compared ', W = True, ' ', W = WordBool(-1), ' ', W = W2, ' ', Ord(W = True), ' ', L > False, ' ', W >= True, ' ', W <> False);
  L := True;
  I64 := Ord(L); WriteLn('ord ', I64, ' ', Ord(W) + Ord(True));
  WriteLn('widened ', Int64(L), ' ', Cardinal(L), ' ', Integer(ByteBool(L)), ' ', ShortInt(ByteBool(L)), ' ', Word(WordBool(L)));
  V := True; W := V; L := V;
  WriteLn('variant ', SmallInt(W), ' ', Integer(L));
  for B := False to True do Write(Byte(B), ' ');
  WriteLn('loop');
end.

(* Output:
constants 255 -1 -1
variables 255 -1 -1
comparisons 255 -1 -1
casts 255 -1 -1 TRUE TRUE TRUE -1 -1 -1
constant casts 0 0 -1 255 -1
back 1 TRUE
fields 255 -1 -1
typed -1 -1 0
param -1
default -1
result -1 -1 0
not 0 0 0
not false 1 -1 255
integer casts 1 1 1 1 1 1
truths TRUE TRUE TRUE FALSE
if TRUE
boolparam 1 TRUE
other size -1
same type 1
wide casts 255 -1 -1
boolean casts 1 -1 -1
operator casts 1 1 1 0
operators -1 -1 0
odd -1
compared TRUE TRUE TRUE 1 TRUE TRUE TRUE
ord -1 2
widened -1 4294967295 -1 -1 65535
variant -1 -1
loop
*)
