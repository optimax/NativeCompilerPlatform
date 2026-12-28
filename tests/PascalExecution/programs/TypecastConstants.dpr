program TypecastConstants;

{ A typecast's constant beyond its type's bounds, and an interface cast to and from a real of 8 bytes (TO-DO-PAS "Native
  Pascal: A Constant Pointer Cast to a Subrange", "Native Pascal: A Typecast Constant of an Enumeration Beyond Its Values"
  and "Native Pascal: string(nil), and Interfaces and Reals of 8 Bytes"), as dcc64 37.0 compiles them. A subrange's or an
  enumeration's typecast constant, of an integer or of a constant pointer, is taken whatever its value, in an assignment,
  a constant declared so, a typed constant, an argument and a function's result, its value cut to the type's size and
  signed as the type is (TColor(300) 44, TByteRange(-1) 255). Double(I), Currency(I) and IInterface(D) are the
  interface's 8 bytes, a round trip giving the interface back without a count of its own. }

{$APPTYPE CONSOLE}

type
  TSS = -5..5;
  TByteRange = 0..200;
  TColor = (Red, Green, Blue);
  TColorSub = Green..Blue;

  TCounted = class(TInterfacedObject)
  end;

const
  CP = Pointer(66);
  CQ = Pointer(3);
  CN = Pointer(-2);
  CBig = Int64($1234567890);
  CBigP = Pointer($1234567890);
  CS = TSS(66);
  CE = TColor(7);
  TC1: TSS = TSS(66);
  TC2: TColor = TColor(3);
  TC3: TByteRange = TByteRange(CBig);
  TC4: TSS = TSS(CP);
  TC5: TColorSub = TColorSub(0);

procedure Show(const Name: string; S: TSS; C: TColor);
begin
  WriteLn(Name, ' ', Ord(S), ' ', Ord(C));
end;

function Back: TSS;
begin
  Result := TSS(9);
end;

procedure Reals;
var
  O: TCounted;
  I, J: IInterface;
  U, V: IUnknown;
  D: Double;
  Cu: Currency;
begin
  O := TCounted.Create;
  I := O;
  D := Double(I);
  WriteLn('double count ', O.RefCount);
  J := IInterface(D);
  WriteLn('double back ', J = I, ' ', O.RefCount);
  J := nil;
  Cu := Currency(I);
  J := IInterface(Cu);
  WriteLn('currency back ', J = I, ' ', O.RefCount);
  J := nil;
  U := I;
  D := Double(U);
  V := IUnknown(D);
  WriteLn('unknown back ', V = U, ' ', O.RefCount);
  V := nil;
  U := nil;
  WriteLn('count ', O.RefCount);
end;

var
  B: TSS;
  C: TColor;
  CS2: TColorSub;
  R: TByteRange;

begin
  B := TSS(66);
  C := TColor(3);
  WriteLn('assign ', Ord(B), ' ', Ord(C));
  B := CS;
  C := CE;
  WriteLn('consts ', Ord(B), ' ', Ord(C));
  WriteLn('typed ', Ord(TC1), ' ', Ord(TC2), ' ', Ord(TC3), ' ', Ord(TC4), ' ', Ord(TC5));
  Show('args', TSS(66), TColor(300));
  Show('pointer', TSS(CP), TColor(CP));
  WriteLn('result ', Ord(Back));
  CS2 := TColorSub(0);
  R := TByteRange(-1);
  WriteLn('sub ', Ord(CS2), ' ', Ord(R));
  B := TSS(CBig);
  C := TColor(CBig);
  WriteLn('big ', Ord(B), ' ', Ord(C));
  B := TSS(CQ);
  WriteLn('pointers ', Ord(B), ' ', Ord(TSS(CN)), ' ', Ord(TByteRange(CBigP)), ' ', Ord(TSS(CBigP)));
  Reals;
end.

(* Output:
assign 66 3
consts 66 7
typed 66 3 144 66 0
args 66 44
pointer 66 66
result 9
sub 0 255
big -112 144
pointers 3 -2 144 -112
double count 1
double back TRUE 2
currency back TRUE 2
unknown back TRUE 3
count 1
*)
