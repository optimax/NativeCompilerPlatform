program CharArraysBesideArrays;
{ Arrays of characters beside other static arrays, pointers and nil in +, Concat and comparisons, and typed pointers of two
  types compared, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Arrays of Characters Beside Arrays or Pointers in
  +, Concat and Comparisons, as dcc64", its probes): + of two static arrays E2008, of two arrays of AnsiChar a short join;
  two arrays of other sizes compared E2015; an array from 0 beside a pointer or nil in + and Concat E2015, one from another
  index E2008, in + and compared, and in Concat; two typed pointers of two types compared for equality E2010 naming both
  (an anonymous one 'Pointer'), two anonymous ones E2008, an untyped Pointer, nil and one type by two names compared, and
  their order taken. }

{$APPTYPE CONSOLE}

type
  TCA = array[0..3] of Char; TC1 = array[1..3] of Char; TAA = array[0..3] of AnsiChar; TA1 = array[1..3] of AnsiChar;
  TB0 = array[0..3] of Byte; TI2 = array[0..1] of Integer;
  PInt2 = ^Integer;
  PIntA = PInteger;
  TRec = record X: Integer; end;
  PRec = ^TRec;
  PRec2 = ^TRec;

var
  CA: TCA; C1: TC1; AA: TAA; A1: TA1; B0: TB0; I2: TI2;
  PC: PChar; PA: PAnsiChar; PW: PWideChar; PI: PInteger; P2: PInt2; PIA: PIntA; P: Pointer; PB: PByte; PS: PShortInt;
  Q, Q2: ^Integer; R1: PRec; R2: PRec2;
  S: string; B: Boolean; SS: ShortString;

begin
  S := CA + CA;
  S := CA + C1;
  S := C1 + C1;
  S := CA + AA;
  S := C1 + A1;
  S := CA + B0;
  S := B0 + CA;
  S := CA + I2;
  S := AA + A1;
  S := AA + AA;
  B := CA = C1;
  B := CA < C1;
  B := AA <> A1;
  B := C1 = A1;
  B := CA = B0;
  S := CA + PC;
  S := PC + CA;
  S := AA + PA;
  S := PA + AA;
  S := AA + PC;
  S := CA + PA;
  S := CA + P;
  S := P + AA;
  S := CA + nil;
  S := nil + CA;
  S := CA + PI;
  S := C1 + PC;
  S := PC + C1;
  S := C1 + PA;
  S := C1 + nil;
  S := C1 + P;
  S := C1 + PI;
  S := A1 + P;
  S := A1 + nil;
  S := nil + A1;
  S := A1 + PA;
  B := C1 = PC;
  B := C1 <> PC;
  B := PC < C1;
  B := C1 = PA;
  B := C1 = nil;
  B := nil = C1;
  B := C1 = P;
  B := A1 = P;
  B := A1 = nil;
  B := A1 = PI;
  S := Concat(CA, P);
  S := Concat(P, CA);
  S := Concat(AA, P);
  S := Concat(CA, nil);
  S := Concat(nil, AA);
  S := Concat(CA, PI);
  S := Concat(A1, nil);
  S := Concat(C1, P);
  S := Concat(SS, CA);
  B := PC = PA;
  B := PA <> PC;
  B := PI = P2;
  B := PI <> P2;
  B := PI = Q;
  B := Q = Q2;
  B := PB = PA;
  B := R1 = R2;
  B := PI = PS;
  B := PC = PW;
  B := PI = PIA;
  B := PC = P;
  B := P = PA;
  B := PI = nil;
  B := PC < PA;
  B := PI > P2;
  if B then WriteLn(S);
end.
