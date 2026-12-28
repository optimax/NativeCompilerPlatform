program OleVariantOperators;

{ Operators on OleVariants, as dcc64 37.0 types and converts them (TO-DO-PAS "Native Pascal: Operators on OleVariants as
  dcc64's"): an operation on a variant is of its first variant operand's type, an OleVariant where the left operand is
  one, or the right one and the left is no variant, which overloads take; the other operand converted to it, beside an
  OleVariant to OLE's kinds (a string an OleStr, a Cardinal an Integer), two variants as they are; a character an OleStr
  as an operand and in Variant(C); OleVariant(X) OLE's kinds; an element of a variant array a Variant, an OleVariant's
  too; a string stored into an array of variants an OleStr. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

procedure Show(const Title: string; const V: Variant);
begin
  WriteLn(Title, ': ', VarTypeAsText(VarType(V)), ' ', VarToStr(V));
end;

procedure ShowO(const Title: string; const O: OleVariant);
begin
  WriteLn(Title, ': ', VarTypeAsText(VarType(O)), ' ', VarToStr(O));
end;

procedure Q(const X: Variant); overload; begin WriteLn(' Q Variant ', VarTypeAsText(VarType(X)), ' ', VarToStr(X)); end;
procedure Q(const X: OleVariant); overload; begin WriteLn(' Q OleVariant ', VarTypeAsText(VarType(X)), ' ', VarToStr(X)); end;

procedure R(X: Integer); overload; begin WriteLn(' R Integer'); end;
procedure R(const X: Variant); overload; begin WriteLn(' R Variant'); end;
procedure R(const X: OleVariant); overload; begin WriteLn(' R OleVariant'); end;

procedure Overloads;
var
  V, W: Variant;
  O, O2: OleVariant;
  B: Byte;
  I: Integer;
  S: string;
  D: Double;
  Bo: Boolean;
begin
  O := 6; O2 := 3; V := 2; W := 4; B := 3; I := 5; S := '7'; D := 1.5; Bo := True;
  Write('O + 1'); Q(O + 1);
  Write('1 + O'); Q(1 + O);
  Write('B + O'); Q(B + O);
  Write('I + O'); Q(I + O);
  Write('S + O'); Q(S + O);
  Write('D + O'); Q(D + O);
  Write('Bo + O'); Q(Bo + O);
  Write('O + V'); Q(O + V);
  Write('V + O'); Q(V + O);
  Write('O + O2'); Q(O + O2);
  Write('V + W'); Q(V + W);
  Write('1 - O'); Q(1 - O);
  Write('V - O'); Q(V - O);
  Write('O - V'); Q(O - V);
  Write('2 * O'); Q(2 * O);
  Write('V * O'); Q(V * O);
  Write('2 / O'); Q(2 / O);
  Write('V / O'); Q(V / O);
  Write('O div 2'); Q(O div 2);
  Write('V div O'); Q(V div O);
  Write('O mod 4'); Q(O mod 4);
  Write('3 and O'); Q(3 and O);
  Write('V and O'); Q(V and O);
  Write('O or 1'); Q(O or 1);
  Write('V xor O'); Q(V xor O);
  Write('1 shl O'); Q(1 shl O);
  Write('V shr O'); Q(V shr O);
  Write('-O'); Q(-O);
  Write('not O'); Q(not O);
  Write('-V'); Q(-V);
  Write('(O + V) + V'); Q((O + V) + V);
  Write('V + (O + V)'); Q(V + (O + V));
  Write('(V + O) + O'); Q((V + O) + O);
  Write('-(V + O)'); Q(-(V + O));
  Write('-(O + V)'); Q(-(O + V));
  Write('R O + 1'); R(O + 1);
  Write('R 1 + O'); R(1 + O);
  Write('R V + O'); R(V + O);
  Write('R O + V'); R(O + V);
  Write('R B + O'); R(B + O);
  Write('R not O'); R(not O);
end;

const
  CQ = 'q';
  CQQ = 'qq';

procedure Joined;
var
  V, W, U: Variant;
  O, O2: OleVariant;
  S: string;
  C: Char;
  WS: WideString;
  A: AnsiString;
  AC: AnsiChar;
  OE: OleVariant;
begin
  V := 'v'; W := VarAsType('w', varOleStr); O := 'o'; S := 's'; C := 'c'; WS := 'ws'; A := 'a'; AC := 'x';
  U := VarAsType('u', varString); OE := Unassigned;
  Show('q + V', 'q' + V);
  Show('qq + V', 'qq' + V);
  Show('CQ + V', CQ + V);
  Show('CQQ + V', CQQ + V);
  Show('S + V', S + V);
  Show('C + V', C + V);
  Show('V + C', V + C);
  Show('WS + V', WS + V);
  Show('A + V', A + V);
  Show('AC + V', AC + V);
  Show('q + W', 'q' + W);
  Show('qq + W', 'qq' + W);
  Show('S + W', S + W);
  Show('C + W', C + W);
  Show('W + q', W + 'q');
  Show('W + S', W + S);
  Show('q + U', 'q' + U);
  Show('U + q', U + 'q');
  Show('q + O', 'q' + O);
  Show('qq + O', 'qq' + O);
  Show('S + O', S + O);
  Show('C + O', C + O);
  Show('A + O', A + O);
  Show('WS + O', WS + O);
  Show('O + S', O + S);
  Show('O + V', O + V);
  Show('V + O', V + O);
  Show('O + U', O + U);
  Show('U + O', U + O);
  Show('W + V', W + V);
  Show('V + W', V + W);
  Show('S + OE', S + OE);
  Show('OE + S', OE + S);
  Show('S + (V + O)', S + (V + O));
  Write('q + V'); Q('q' + V);
  Write('S + V'); Q(S + V);
  Write('q + O'); Q('q' + O);
  Write('A + O'); Q(A + O);
  O2 := S + V; ShowO('O2 := S + V', O2);
  O2 := O + S; ShowO('O2 := O + S', O2);
  V := S + O; Show('V := S + O', V);
  V := 'q' + W; Show('V := q + W', V);
  V := C; Show('V := C', V);
  Show('Variant(C)', Variant(C));
  Show('Variant(''x'')', Variant('x'));
  Show('Variant(AC)', Variant(AC));
  Show('Variant(S)', Variant(S));
end;

procedure Converted;
var
  V, VC: Variant;
  O, ON: OleVariant;
  C: Cardinal;
  N: Int64;
  B: Byte;
  S: string;
begin
  O := 6; C := 3000000000; N := 3000000000; B := 200; S := 's';
  Show('C + O', C + O);
  Show('O + C', O + C);
  Show('C - O', C - O);
  Show('C xor O', C xor O);
  Show('N + O', N + O);
  Show('B + O', B + O);
  V := 2;
  Show('C + V', C + V);
  ON := N;
  Write('C = ON '); WriteLn(C = ON);
  Write('ON = C '); WriteLn(ON = C);
  Write('C < ON '); WriteLn(C < ON);
  Show('ON - C', ON - C);
  Write('Q(C + O)'); Q(C + O);
  VC := C;
  Show('O + VC', O + VC);
  Show('O * VC', O * VC);
  Write('ON = VC '); WriteLn(ON = VC);
  Show('OleVariant(B)', OleVariant(B));
  Show('OleVariant(C)', OleVariant(C));
  Show('OleVariant(S)', OleVariant(S));
  V := B;
  Show('OleVariant(V)', OleVariant(V));
  Write('Q(OleVariant(B))'); Q(OleVariant(B));
  Write('Q(Variant(B))'); Q(Variant(B));
end;

procedure Elements;
var
  V, W: Variant;
  O, O2: OleVariant;
  S: string;
  Ch: Char;
  A: AnsiString;
  B: Byte;
  C: Cardinal;
  I: Integer;
begin
  S := 's'; Ch := 'c'; A := 'a'; B := 200; C := 3000000000;
  O := VarArrayCreate([0, 6], varVariant);
  V := VarArrayCreate([0, 6], varVariant);
  O[0] := B; V[0] := B;
  O[1] := 'str'; V[1] := 'str';
  O[2] := S; V[2] := S;
  O[3] := Ch; V[3] := Ch;
  O[4] := A; V[4] := A;
  W := 'w';
  O[5] := W; V[5] := W;
  O[6] := C; V[6] := C;
  for I := 0 to 6 do
  begin
    Show('O[' + IntToStr(I) + ']', O[I]);
    Show('V[' + IntToStr(I) + ']', V[I]);
  end;
  ShowO('ShowO(O[0])', O[0]);
  ShowO('ShowO(V[0])', V[0]);
  ShowO('ShowO(O[6])', O[6]);
  Write('Q(O[0])'); Q(O[0]);
  Write('Q(O[0] + 1)'); Q(O[0] + 1);
  O2 := O[0]; ShowO('O2 := O[0]', O2);
  W := O[0]; Show('W := O[0]', W);
  ShowO('ShowO(VarArrayGet(O, [0]))', VarArrayGet(O, [0]));
  VarArrayPut(V, S, [2]);
  Show('VarArrayPut(V, S, [2])', V[2]);
  O := VarArrayCreate([0, 1], varInteger);
  O[0] := B;
  Show('Integer array [0]', O[0]);
end;

begin
  Overloads;
  Joined;
  Converted;
  Elements;
end.

(* Output:
O + 1 Q OleVariant Integer 7
1 + O Q OleVariant Integer 7
B + O Q OleVariant Integer 9
I + O Q OleVariant Integer 11
S + O Q OleVariant Double 13
D + O Q OleVariant Double 7.5
Bo + O Q OleVariant Integer 5
O + V Q OleVariant Integer 8
V + O Q Variant Integer 8
O + O2 Q OleVariant Integer 9
V + W Q Variant Integer 6
1 - O Q OleVariant Integer -5
V - O Q Variant Integer -4
O - V Q OleVariant Integer 4
2 * O Q OleVariant Integer 12
V * O Q Variant Integer 12
2 / O Q OleVariant Double 0.333333333333333
V / O Q Variant Double 0.333333333333333
O div 2 Q OleVariant Integer 3
V div O Q Variant Integer 0
O mod 4 Q OleVariant Integer 2
3 and O Q OleVariant Integer 2
V and O Q Variant Integer 2
O or 1 Q OleVariant Integer 7
V xor O Q Variant Integer 4
1 shl O Q OleVariant Integer 64
V shr O Q Variant Integer 0
-O Q OleVariant Integer -6
not O Q OleVariant Integer -7
-V Q Variant Smallint -2
(O + V) + V Q OleVariant Integer 10
V + (O + V) Q Variant Integer 10
(V + O) + O Q Variant Integer 14
-(V + O) Q Variant Integer -8
-(O + V) Q OleVariant Integer -8
R O + 1 R OleVariant
R 1 + O R OleVariant
R V + O R Variant
R O + V R OleVariant
R B + O R OleVariant
R not O R OleVariant
q + V: OleStr qv
qq + V: UnicodeString qqv
CQ + V: OleStr qv
CQQ + V: UnicodeString qqv
S + V: UnicodeString sv
C + V: OleStr cv
V + C: UnicodeString vc
WS + V: OleStr wsv
A + V: String av
AC + V: String xv
q + W: OleStr qw
qq + W: UnicodeString qqw
S + W: UnicodeString sw
C + W: OleStr cw
W + q: OleStr wq
W + S: OleStr ws
q + U: OleStr qu
U + q: String uq
q + O: OleStr qo
qq + O: OleStr qqo
S + O: OleStr so
C + O: OleStr co
A + O: OleStr ao
WS + O: OleStr wso
O + S: OleStr os
O + V: OleStr ov
V + O: UnicodeString vo
O + U: OleStr ou
U + O: String uo
W + V: OleStr wv
V + W: UnicodeString vw
S + OE: OleStr s
OE + S: OleStr s
S + (V + O): UnicodeString svo
q + V Q Variant OleStr qv
S + V Q Variant UnicodeString sv
q + O Q OleVariant OleStr qo
A + O Q OleVariant OleStr ao
O2 := S + V: OleStr sv
O2 := O + S: OleStr os
V := S + O: OleStr so
V := q + W: OleStr qw
V := C: UnicodeString c
Variant(C): OleStr c
Variant('x'): OleStr x
Variant(AC): String x
Variant(S): UnicodeString s
C + O: Integer -1294967290
O + C: Integer -1294967290
C - O: Integer -1294967302
C xor O: Integer -1294967290
N + O: Int64 3000000006
B + O: Integer 206
C + V: Int64 3000000002
C = ON FALSE
ON = C FALSE
C < ON TRUE
ON - C: Int64 4294967296
Q(C + O) Q OleVariant Integer -1294967290
O + VC: Int64 3000000006
O * VC: Int64 18000000000
ON = VC TRUE
OleVariant(B): Integer 200
OleVariant(C): Integer -1294967296
OleVariant(S): OleStr s
OleVariant(V): Integer 200
Q(OleVariant(B)) Q OleVariant Integer 200
Q(Variant(B)) Q Variant Byte 200
O[0]: Byte 200
V[0]: Byte 200
O[1]: OleStr str
V[1]: OleStr str
O[2]: OleStr s
V[2]: OleStr s
O[3]: OleStr c
V[3]: OleStr c
O[4]: OleStr a
V[4]: OleStr a
O[5]: OleStr w
V[5]: OleStr w
O[6]: Cardinal 3000000000
V[6]: Cardinal 3000000000
ShowO(O[0]): Integer 200
ShowO(V[0]): Integer 200
ShowO(O[6]): Double 3000000000
Q(O[0]) Q Variant Byte 200
Q(O[0] + 1) Q Variant Integer 201
O2 := O[0]: Integer 200
W := O[0]: Byte 200
ShowO(VarArrayGet(O, [0])): Integer 200
VarArrayPut(V, S, [2]): OleStr s
Integer array [0]: Integer 200
*)
