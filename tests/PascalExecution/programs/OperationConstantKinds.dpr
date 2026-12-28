program OperationConstantKinds;

{ The types of operations' constants as dcc64 37.0 gives them (TO-DO-PAS "Native Pascal: A Variant Given an 8-Byte
  Operation's Constant, as dcc64's"): an operation of 8 bytes keeps its type, a variant's varInt64 or varUInt64 and
  SizeOf 8 (Int64(5) + 1, UInt64(5) * 2, 5000000000 - 4999999999, and, or, xor, shl and shr of an Int64, a constant
  declared as one, parenthesized), and so does it as an operand of a variable's operation (B + (Int64(5) + 1) an Int64,
  U + (Int64(5) + 1) warned of with W1073), while overloads rank it by its value (a ShortInt); an operation of 4 bytes
  or fewer is untyped, of its value (Integer(5) + 1 a varByte, 3000000000 + 1 a varLongWord). - is untyped (-Int64(5)
  a varShortInt), + keeps its operation's type (+5 and +Byte(5) a varLongWord, +Integer(5) a varInteger, SizeOf 4; an
  overload of +Integer(5) an Integer, of +Byte(5) a ShortInt), not keeps an 8-byte typed operand's (not Int64(5) a
  varInt64 and an Int64 among overloads; not Integer(5) untyped), and not of a constant narrower than a Cardinal is an
  Integer's (not Byte(5) -6, assigned to a Byte W1012 and 250, where a variable's not B is 250). The output at the end
  is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses System.Variants;

const
  C1 = Int64(5) + 1;
  C2 = UInt64(5) * 2;
  C3 = Integer(5) + 1;
  C4 = Byte(5) + 1;
  C5 = -Int64(5);
  C6 = -(Int64(5) + 1);
  C7 = Cardinal(5) + 1;
  C8 = Int64(5) - 3 + 1;
  C9 = (Int64(5) + 1);
  C10 = C1 + 0;
  C11 = Int64(5) div 2;
  C12 = Int64(5) and 1;
  C13 = Int64(5) shl 1;
  C14 = not Int64(5);
  C15 = 5000000000 - 4999999999;
  C16 = 3000000000 - 2999999999;
  C17 = 3000000000 + 1;
  C18 = Byte(5) + Int64(1);
  C19 = Cardinal(5) + (-5);
  C20 = SmallInt(5) xor Int64(1);
  C21 = 1 shl Int64(2);
  C22 = Int64(1) shl 2;
  N1 = +Integer(5);
  N2 = not Integer(5);
  N3 = not Byte(5);
  N4 = +Byte(5);
  N5 = +5;
  N6 = +(-5);
  N7 = +(Int64(5) + 1);
  N8 = not (Int64(5) + 1);
  N9 = not -Int64(5);
  N10 = +-Int64(5);
  N11 = not Cardinal(5);
  N12 = +UInt64(5);
  R1 = 1 + +Int64(5);
  R2 = 1 + not Int64(5);
  R3 = Cardinal(1) + +5;
  R4 = UInt64(1) + +Byte(5);
  S1 = Succ(Int64(5) + 1);
  S2 = Succ(+Byte(5));
  T1: Int64 = Int64(5) + 1;

var
  V: Variant;
  B: Byte;
  W: Word;
  U: UInt64;

procedure Show(const N: string; const X: Variant);
begin
  WriteLn(N, ' ', VarType(X), ' ', VarToStr(X));
end;

procedure F(X: Byte); overload; begin WriteLn('Byte ', X); end;
procedure F(X: ShortInt); overload; begin WriteLn('ShortInt ', X); end;
procedure F(X: Integer); overload; begin WriteLn('Integer ', X); end;
procedure F(X: Int64); overload; begin WriteLn('Int64 ', X); end;
procedure F(X: UInt64); overload; begin WriteLn('UInt64 ', X); end;
procedure G(X: Byte); overload; begin WriteLn('G Byte ', X); end;
procedure G(X: Double); overload; begin WriteLn('G Double ', X); end;

begin
  V := Int64(5) + 1; Show('Int64(5)+1', V);
  V := UInt64(5) * 2; Show('UInt64(5)*2', V);
  V := Integer(5) + 1; Show('Integer(5)+1', V);
  V := -Int64(5); Show('-Int64(5)', V);
  V := High(Int64); Show('High(Int64)', V);
  V := C1; Show('C1', V);
  V := C2; Show('C2', V);
  V := C3; Show('C3', V);
  V := C4; Show('C4', V);
  V := C5; Show('C5', V);
  V := C6; Show('C6', V);
  V := C7; Show('C7', V);
  V := C8; Show('C8', V);
  V := C9; Show('C9', V);
  V := C10; Show('C10', V);
  V := C11; Show('C11', V);
  V := C12; Show('C12', V);
  V := C13; Show('C13', V);
  V := C14; Show('C14', V);
  V := C15; Show('C15', V);
  V := C16; Show('C16', V);
  V := C17; Show('C17', V);
  V := C18; Show('C18', V);
  V := C19; Show('C19', V);
  V := C20; Show('C20', V);
  V := C21; Show('C21', V);
  V := C22; Show('C22', V);
  V := N1; Show('N1', V);
  V := N2; Show('N2', V);
  V := N3; Show('N3', V);
  V := N4; Show('N4', V);
  V := N5; Show('N5', V);
  V := N6; Show('N6', V);
  V := N7; Show('N7', V);
  V := N8; Show('N8', V);
  V := N9; Show('N9', V);
  V := N10; Show('N10', V);
  V := N11; Show('N11', V);
  V := N12; Show('N12', V);
  V := R1; Show('R1', V);
  V := R2; Show('R2', V);
  V := R3; Show('R3', V);
  V := R4; Show('R4', V);
  V := S1; Show('S1', V);
  V := S2; Show('S2', V);
  V := T1; Show('T1', V);
  WriteLn(SizeOf(C1), ' ', SizeOf(C3), ' ', SizeOf(C5), ' ', SizeOf(C7), ' ', SizeOf(C12), ' ', SizeOf(C14), ' ', SizeOf(C15), ' ', SizeOf((Int64(5) - 4)));
  WriteLn(SizeOf(N1), ' ', SizeOf(N2), ' ', SizeOf(N3), ' ', SizeOf(N4), ' ', SizeOf(N5), ' ', SizeOf(N8), ' ', SizeOf(N9), ' ', SizeOf(C17));
  B := 1; W := 1; U := 1;
  V := B + (Int64(5) + 1); Show('B+(Int64(5)+1)', V);
  V := B + C15; Show('B+C15', V);
  V := U + (Int64(5) + 1); Show('U+(Int64(5)+1)', V);
  V := B + +Integer(5); Show('B++Integer(5)', V);
  V := B + +5; Show('B++5', V);
  V := B + not Int64(5); Show('B+not Int64(5)', V);
  V := W + not Byte(5); Show('W+not Byte(5)', V);
  V := U + N5; Show('U+N5', V);
  V := B + N5; Show('B+N5', V);
  B := not Byte(5);
  WriteLn(B, ' ', not Byte(5), ' ', not Word(5), ' ', not ShortInt(5));
  F(Int64(5) + 1); F(UInt64(5) + 1); F(-Int64(5)); F(Int64(5));
  F(+Integer(5)); F(+Byte(5)); F(+5); F(not Byte(5)); F(not Integer(5)); F(not Int64(5)); F(+Int64(5)); F(not (Int64(5) + 1));
  G(Int64(5) + 1);
end.

(* Output:
Int64(5)+1 20 6
UInt64(5)*2 21 10
Integer(5)+1 17 6
-Int64(5) 16 -5
High(Int64) 20 9223372036854775807
C1 20 6
C2 21 10
C3 17 6
C4 17 6
C5 16 -5
C6 16 -6
C7 17 6
C8 20 3
C9 20 6
C10 20 6
C11 20 2
C12 20 1
C13 20 10
C14 20 -6
C15 20 1
C16 17 1
C17 19 3000000001
C18 20 6
C19 20 0
C20 20 4
C21 17 4
C22 20 4
N1 3 5
N2 16 -6
N3 16 -6
N4 19 5
N5 19 5
N6 3 -5
N7 20 6
N8 20 -7
N9 17 4
N10 3 -5
N11 19 4294967290
N12 21 5
R1 20 6
R2 20 -5
R3 17 6
R4 21 6
S1 20 7
S2 17 6
T1 20 6
8 1 1 1 8 8 8 8
4 1 1 4 4 8 1 4
B+(Int64(5)+1) 20 7
B+C15 20 2
U+(Int64(5)+1) 21 7
B++Integer(5) 3 6
B++5 19 6
B+not Int64(5) 20 -5
W+not Byte(5) 3 -5
U+N5 21 6
B+N5 19 6
250 -6 -6 -6
ShortInt 6
ShortInt 6
ShortInt -5
Int64 5
Integer 5
ShortInt 5
ShortInt 5
ShortInt -6
ShortInt -6
Int64 -6
Int64 5
ShortInt -7
G Byte 6
*)
