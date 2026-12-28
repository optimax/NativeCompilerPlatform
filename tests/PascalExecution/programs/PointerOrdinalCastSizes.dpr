program PointerOrdinalCastSizes;

{ Typecasts between pointers and Booleans, characters and enumerations (TO-DO-PAS "Native Pascal: A Pointer Cast to a
  Boolean, a Character or an Enumeration"; beside PointerOrdinalCasts), as dcc64 37.0 makes them: a pointer cast to a
  Boolean, a ByteBool, a WordBool, a LongBool, an AnsiChar, a Char or an enumeration of 1, 2 or 4 bytes keeps its low
  bytes, of a parameter, a global, a local, a property's reader, a function's result and a list's item (the VCL's
  Boolean(BreakList[0])); a Boolean of any size tests the bytes it keeps (Boolean($100) False, WordBool($100) True); each
  of them cast to a pointer is widened by its sign (a ByteBool's $80 $FFFFFFFFFFFFFF80, a Char's $F000 61440, an enumeration's by its values' sign);
  and constants (Boolean(nil), Pointer(True), Pointer('A')). Where a pointer's low byte is neither 0 nor 1, Boolean(P) is
  True in npas, whose Boolean holds False or True only, so that only Ord(Boolean(P)) <> 0 is written (the Language
  Reference's section 16, item 17). A signed enumeration's cast of a global pointer is widened by its sign
  (Integer(TNeg(P)) -128 of $FFFF0080), as dcc64's; after Ord(TBig(X)) of the parameter in Reads, dcc64's -O2 widens it
  as that cast's byte, 128, so that the parameter's is not written (the Language Reference's section 15, point 2;
  ByteCastsOfOneVariable). Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.Classes;

type
  TE1 = (a0, a1, a2);
{$Z2}
  TE2 = (b0, b1, b2);
{$Z4}
  TE4 = (c0, c1, c2);
{$Z1}
  TBig = (d0, d1, d200 = 200);
  TNeg = (n0 = -5, n1 = 5);

  THolder = class
  private
    FItems: array[0..3] of Pointer;
    function GetItem(Index: Integer): Pointer;
    procedure SetItem(Index: Integer; Value: Pointer);
  public
    property Items[Index: Integer]: Pointer read GetItem write SetItem; default;
  end;

function THolder.GetItem(Index: Integer): Pointer;
begin
  Result := FItems[Index];
end;

procedure THolder.SetItem(Index: Integer; Value: Pointer);
begin
  FItems[Index] := Value;
end;

function Make(X: NativeUInt): Pointer;
begin
  Result := Pointer(X);
end;

var
  P: Pointer;
  B: Boolean;
  BB: ByteBool;
  WB: WordBool;
  LB: LongBool;
  AC: AnsiChar;
  C: Char;
  E1: TE1;
  E2: TE2;
  E4: TE4;
  EB: TBig;
  EN: TNeg;
  List: TList;
  H: THolder;

procedure Reads(const What: string; X: Pointer);
begin
  WriteLn(What, ' Boolean ', Ord(Boolean(X)) <> 0, ' ', Boolean(X));
  WriteLn(What, ' wide ', Ord(ByteBool(X)), ' ', Ord(WordBool(X)), ' ', Ord(LongBool(X)), ' ', WordBool(X), ' ', LongBool(X));
  WriteLn(What, ' chars ', Ord(AnsiChar(X)), ' ', Ord(Char(X)));
  WriteLn(What, ' enums ', Ord(TE1(X)), ' ', Integer(TE2(X)), ' ', Integer(TE4(X)), ' ', Ord(TBig(X)));
  if Boolean(X) then Write(What, ' if Boolean yes') else Write(What, ' if Boolean no');
  if WordBool(X) then Write(' WordBool yes') else Write(' WordBool no');
  if LongBool(X) then WriteLn(' LongBool yes') else WriteLn(' LongBool no');
end;

procedure Locals;
var
  LP: Pointer;
  LBB: ByteBool;
  LWB: WordBool;
  LE2: TE2;
  LEN: TNeg;
  LB1: Boolean;
  LC: Char;
begin
  LP := Pointer($12345680);
  LB1 := Boolean(LP);
  LC := Char(LP);
  LE2 := TE2(LP);
  WriteLn('local read ', Ord(LB1) <> 0, ' ', Ord(LC), ' ', Integer(LE2), ' ', Ord(TE1(LP)), ' ', Integer(TE4(LP)));
  PByte(@LBB)^ := $85;
  PWord(@LWB)^ := $8005;
  PWord(@LE2)^ := $8001;
  LEN := n0;
  LB1 := True;
  WriteLn('local back ', NativeUInt(Pointer(LBB)), ' ', NativeUInt(Pointer(LWB)), ' ', NativeUInt(Pointer(LE2)), ' ',
    NativeUInt(Pointer(LEN)), ' ', NativeUInt(Pointer(LB1)), ' ', NativeUInt(Pointer(LC)));
end;

begin
  Reads('p1', Pointer($12345601));
  Reads('p100', Pointer($100));
  Reads('pbig', Pointer($1234567800000000));
  Reads('pmixed', Pointer($FFFF0080));
  Reads('nil', nil);
  P := Pointer($ABCDEF0102);
  B := Boolean(P); BB := ByteBool(P); WB := WordBool(P); LB := LongBool(P);
  WriteLn('global read ', Ord(B) <> 0, ' ', Ord(BB), ' ', Ord(WB), ' ', Ord(LB), ' ', Ord(AnsiChar(P)), ' ', Ord(Char(P)), ' ',
    Ord(TE1(P)), ' ', Integer(TE2(P)), ' ', Integer(TE4(P)));
  P := Pointer($FFFF0080);
  WriteLn('global signed ', Integer(TNeg(P)), ' ', SmallInt(TNeg(P)), ' ', Integer(ShortInt(P)));
  PByte(@BB)^ := 5;
  PWord(@WB)^ := 5;
  PCardinal(@LB)^ := 5;
  WriteLn('wide5 ', NativeUInt(Pointer(BB)), ' ', NativeUInt(Pointer(WB)), ' ', NativeUInt(Pointer(LB)));
  PByte(@BB)^ := $80;
  PWord(@WB)^ := $8000;
  PCardinal(@LB)^ := $80000000;
  WriteLn('wide80 ', NativeUInt(Pointer(BB)), ' ', NativeUInt(Pointer(WB)), ' ', NativeUInt(Pointer(LB)));
  B := True;
  WriteLn('Boolean ', NativeUInt(Pointer(B)), ' ', NativeUInt(Pointer(not B)));
  AC := AnsiChar($F0);
  C := Char($F000);
  WriteLn('chars ', NativeUInt(Pointer(AC)), ' ', NativeUInt(Pointer(C)));
  PByte(@E1)^ := $F0;
  PWord(@E2)^ := $F000;
  PCardinal(@E4)^ := $F0000000;
  EB := d200;
  EN := n0;
  WriteLn('enums ', NativeUInt(Pointer(E1)), ' ', NativeUInt(Pointer(E2)), ' ', NativeUInt(Pointer(E4)), ' ', NativeUInt(Pointer(EB)),
    ' ', NativeUInt(Pointer(EN)));
  Locals;
  List := TList.Create;
  List.Add(Pointer(True));
  List.Add(Pointer(False));
  B := True;
  List.Add(Pointer(B));
  WB := True;
  List.Add(Pointer(WB));
  C := 'Z';
  List.Add(Pointer(C));
  E1 := a2;
  List.Add(Pointer(E1));
  List.Add(Pointer($1234));
  WriteLn('list ', Ord(Boolean(List[0])), ' ', Ord(Boolean(List[1])), ' ', Ord(Boolean(List[2])), ' ', NativeInt(List[3]), ' ',
    Ord(Char(List[4])), ' ', Ord(TE1(List[5])));
  WriteLn('list2 ', Ord(WordBool(List[6])), ' ', Ord(Char(List[6])), ' ', Ord(AnsiChar(List[6])), ' ', Ord(TE1(List[6])), ' ',
    Integer(TE4(List[6])));
  B := Boolean(List[0]);
  List.Delete(0);
  WriteLn('B ', B, ' ', List.Count);
  if Boolean(List[0]) then WriteLn('if list yes') else WriteLn('if list no');
  List.Free;
  H := THolder.Create;
  H[0] := Pointer(WB);
  H[3] := Make($4142);
  WriteLn('holder ', Ord(WordBool(H[0])), ' ', Ord(Boolean(H[0])) <> 0, ' ', Ord(AnsiChar(H[3])), ' ', Ord(Char(H[3])), ' ',
    Ord(TE1(H[3])));
  H.Free;
  WriteLn('func ', Ord(Boolean(Make(1))), ' ', Ord(Boolean(Make($100))), ' ', Ord(WordBool(Make($10000))), ' ', Ord(Char(Make($41))),
    ' ', Ord(TE1(Make(2))));
  if Boolean(Make($200)) then WriteLn('if make yes') else WriteLn('if make no');
  E1 := TE1(Make(1));
  WriteLn('assigned ', Ord(E1));
  WriteLn('const ', Ord(Boolean(Pointer(0))), ' ', Ord(Boolean(nil)), ' ', Ord(LongBool(nil)), ' ', NativeUInt(Pointer(True)), ' ',
    NativeUInt(Pointer('A')), ' ', NativeUInt(Pointer(a2)), ' ', NativeUInt(Pointer(n0)));
end.
(* Output:
p1 Boolean TRUE TRUE
p1 wide 1 22017 305419777 TRUE TRUE
p1 chars 1 22017
p1 enums 1 22017 305419777 1
p1 if Boolean yes WordBool yes LongBool yes
p100 Boolean FALSE FALSE
p100 wide 0 256 256 TRUE TRUE
p100 chars 0 256
p100 enums 0 256 256 0
p100 if Boolean no WordBool yes LongBool yes
pbig Boolean FALSE FALSE
pbig wide 0 0 0 FALSE FALSE
pbig chars 0 0
pbig enums 0 0 0 0
pbig if Boolean no WordBool no LongBool no
pmixed Boolean TRUE TRUE
pmixed wide -128 128 -65408 TRUE TRUE
pmixed chars 128 128
pmixed enums 128 128 -65408 128
pmixed if Boolean yes WordBool yes LongBool yes
nil Boolean FALSE FALSE
nil wide 0 0 0 FALSE FALSE
nil chars 0 0
nil enums 0 0 0 0
nil if Boolean no WordBool no LongBool no
global read TRUE 2 258 -839974654 2 258 2 258 -839974654
global signed -128 -128 -128
wide5 5 5 5
wide80 18446744073709551488 18446744073709518848 18446744071562067968
Boolean 1 0
chars 240 61440
enums 240 61440 4026531840 200 18446744073709551611
local read TRUE 22144 22144 128 305419904
local back 18446744073709551493 18446744073709518853 32769 18446744073709551611 1 22144
list 1 0 1 -1 90 2
list2 4660 4660 52 52 4660
B TRUE 6
if list no
holder -1 TRUE 66 16706 66
func 1 0 0 65 2
if make no
assigned 1
const 0 0 0 1 65 2 18446744073709551611
*)
