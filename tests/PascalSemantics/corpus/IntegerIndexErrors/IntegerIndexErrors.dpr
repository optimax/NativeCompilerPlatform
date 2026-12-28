program IntegerIndexErrors;

{ The index of a dynamic array, of a typed pointer that moves by it and of a string (TO-DO-PAS "Native Pascal: E2010 for an
  Index of Another Type Into a Dynamic Array or a String"), as dcc64 37.0 takes it: a value of any integer type, of any
  size; any other, a character, a real, a Boolean, an enumeration, a pointer, a string, an object, a variant, E2010 naming
  Int64 for a dynamic array's and a pointer's, Integer for a long string's and a string[N]'s, Byte for ShortString's; a
  procedure's call E2010 as a value's, without its arguments E2035; a function's procedural value its call. An integer
  constant: a dynamic array's below 0 or beyond an Int64 E1012, a long string's 0 E2157, below it or beyond an Int64 E1012,
  a short string's beyond 0 to its length and a pointer's beyond an Int64 W1012. A static array's index that is a variant
  E2010. The legal cases beside them. dcc64 names a real constant 'Double' and a Real 'Real', npas 'Extended' and 'Double'
  (none of them here). Each error on dcc64's line. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TInts = array of Integer;
  TInts2 = array of array of Integer;
  TStrings = array of string;
  TStatic = array[0..3] of Integer;
  TStr255 = string[255];
  TObj = class end;
  TProc0 = procedure;
  TFunc0 = function: Integer;

const
  CS = 'abc';

procedure Q; begin end;
procedure QA(A: Integer); begin end;
function F0: Integer; begin Result := 0; end;

var
  D: TInts;
  D2: TInts2;
  DS: TStrings;
  T: TStatic;
  S: string;
  A: AnsiString;
  W: WideString;
  RB: RawByteString;
  U8: UTF8String;
  SS: ShortString;
  S10: string[10];
  S255: TStr255;
  PC: PChar;
  PB: PByte;
  C: Char;
  AC: AnsiChar;
  X: Integer;
  I64: Int64;
  U64: UInt64;
  CA: Cardinal;
  NI: NativeInt;
  B: Byte;
  WO: Word;
  V: Variant;
  OV: OleVariant;
  E: TColor;
  R: Double;
  P: Pointer;
  O: TObj;
  BO: Boolean;
  PV: TProc0;
  FV: TFunc0;

begin
  X := D['a'];
  X := D[C];
  X := D[AC];
  X := D[R];
  X := D[True];
  X := D[BO];
  X := D[Red];
  X := D[E];
  X := D[P];
  X := D[S];
  X := D[O];
  X := D[V];
  X := D[OV];
  X := D[Q];
  X := D[QA];
  X := D[PV];
  X := D[High(UInt64)];
  X := D[-1];
  X := D[Low(Int64)];
  X := D2[1, 'a'];
  X := D2['a', 1];
  X := D2['a'][1];
  D['a'] := 1;
  X := D[I64];
  X := D[U64];
  X := D[CA];
  X := D[NI];
  X := D[B];
  X := D[WO];
  X := D[F0];
  X := D[FV];
  X := D[0];
  X := D[5000000000];
  X := D[High(Int64)];
  X := D[UInt64(5)];
  C := S['a'];
  C := S[C];
  C := S[R];
  C := S[True];
  C := S[Red];
  C := S[S];
  C := S[V];
  C := S[OV];
  C := S[Q];
  C := S[0];
  C := S[-1];
  C := S[Low(Int64)];
  C := S[High(UInt64)];
  S['a'] := 'x';
  AC := A['a'];
  AC := A[True];
  AC := A[0];
  AC := A[-1];
  C := W['a'];
  C := W[0];
  AC := RB['a'];
  AC := U8['a'];
  C := CS['a'];
  C := DS[1]['a'];
  C := DS[1, 'a'];
  C := S[I64];
  C := S[U64];
  C := S[CA];
  C := S[NI];
  C := S[F0];
  C := S[1];
  C := S[5000000000];
  C := S[High(Int64)];
  C := CS[1];
  AC := SS['a'];
  AC := SS[True];
  AC := SS[300];
  AC := SS[-1];
  AC := SS[High(UInt64)];
  AC := S10['a'];
  AC := S10[11];
  AC := S10[-1];
  AC := S255['a'];
  AC := SS[0];
  AC := SS[255];
  AC := SS[WO];
  AC := S10[0];
  AC := S10[10];
  C := PC['a'];
  C := PC[True];
  C := PC[V];
  C := PC[R];
  X := PB['a'];
  C := PC[High(UInt64)];
  C := PC[-1];
  C := PC[I64];
  X := T['a'];
  X := T[V];
  X := T[B];
end.
