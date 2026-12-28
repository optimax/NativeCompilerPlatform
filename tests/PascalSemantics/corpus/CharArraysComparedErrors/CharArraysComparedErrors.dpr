program CharArraysComparedErrors;

{$APPTYPE CONSOLE}

{ Static arrays and arrays of characters compared, as dcc64 37.0 takes and refuses them (TO-DO-PAS "Native Pascal:
  Character Arrays Compared With Pointers and Each Other", its probes): an array of characters on the left beside a
  static array of its size (one of another index, of another element type, of two dimensions) and a zero-based one beside
  a pointer or nil, in each order, compared; two static arrays of which the left one is no array of characters, of one
  type or not, and an array of characters beside one of another size or a record, E2015; beside a character E2008.
  dcc64's lines. Written for these checks. }

type
  TCA = array[0..3] of Char;
  TC1 = array[1..4] of Char;
  TCA5 = array[0..4] of Char;
  TAA = array[0..7] of AnsiChar;
  TAA4 = array[0..3] of AnsiChar;
  TB8 = array[0..7] of Byte;
  TW4 = array[0..3] of Word;
  TI2 = array[0..1] of Integer;
  TR = record X: Int64; end;
  TCC = array[0..1, 0..1] of Char;
  TBA = array[Boolean] of Char;
var
  A: TCA; C1: TC1; A5: TCA5; AA: TAA; AA4: TAA4; B8: TB8; W4: TW4; I2, I3: TI2; R: TR; CC: TCC; BA: TBA;
  P: Pointer; PC: PChar; PA: PAnsiChar; PI: PInteger; B: Boolean; S: string; Ch: Char;
begin
  B := B8 = W4;
  B := I2 = I3;
  B := B8 < W4;
  B := A = C1;
  B := A < C1;
  B := A = A5;
  B := A = R;
  B := A = CC;
  B := CC = CC;
  B := BA = BA;
  B := A = S;
  B := S = A;
  B := A = Ch;
  B := A = 'abcd';
  B := 'abcd' = A;
  B := AA4 = 'abcd';
  B := C1 = 'abcd';
  B := A >= A;
  B := A <= AA;
  B := AA > B8;
  B := B8 > AA;
  B := W4 = A;
  B := A = I2;
  B := P = A;
  B := A = nil;
  B := nil <> A;
  B := A = PA;
  B := AA = PC;
  B := A = PI;
  B := A < P;
  B := P > A;
  B := A < PC;
  B := AA4 = PA;
  if B then WriteLn;
end.
