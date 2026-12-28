program PointerArithmeticRule;
{ + and - of a typed pointer as dcc64 37.0 allows them (TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It"):
  outside POINTERMATH only System's PChar, PAnsiChar, PWideChar, PByte, PUTF8Char (PAnsiChar's other name),
  MarshaledString and MarshaledAString move, a type that names one too (PAlias, and TDistinctPChar, whose sum is of its
  own type); a program's own pointer to Char, AnsiChar, WideChar, a character type or subrange of its own, Byte or
  Integer, and System's PShortInt and PWord, are E2015 for +, - and a difference, where Inc and Dec move any typed
  pointer. A pointer type declared under POINTERMATH moves wherever it is used, and every typed pointer moves under it.
  An array of characters from 0 moves as a PChar or a PAnsiChar by an integer of 4 bytes or fewer; one minus another
  pointer is their distance where either is a PChar, a PAnsiChar or such an array and the other a pointer, nil or such
  an array, or where both move; any other static array beside a number is E2008 in + and E2015 in - and *, and a pointer
  minus anything else E2015. In a routine, a method and the main block. On dcc64's lines and messages. }

{$APPTYPE CONSOLE}

type
  TMyChar = Char;
  TSubChar = 'a'..'z';
  TMyAnsi = type AnsiChar;
  PMyChar = ^Char;
  PMyAnsi = ^AnsiChar;
  PMyWide = ^WideChar;
  PMyOwn = ^TMyChar;
  PMySub = ^TSubChar;
  PMyTypeAnsi = ^TMyAnsi;
  PMyByte = ^Byte;
  PMyInt = ^Integer;
  TDistinctPChar = type PChar;
  PAlias = PChar;
{$POINTERMATH ON}
  PMathChar = ^Char;
  PMathInt = ^Integer;
{$POINTERMATH OFF}

  TMover = class
    P: PMyChar;
    Q: PChar;
    procedure Move;
  end;

var
  Buffer: array[0..63] of Byte;

procedure SystemPointers;
var
  PC: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
  PB: PByte;
  PU: PUTF8Char;
  MS: MarshaledString;
  MA: MarshaledAString;
  PL: PAlias;
  DP: TDistinctPChar;
  N: NativeInt;
  I: Integer;
begin
  PC := @Buffer;
  PA := @Buffer;
  PW := @Buffer;
  PB := @Buffer;
  PU := @Buffer;
  MS := @Buffer;
  MA := @Buffer;
  PL := @Buffer;
  DP := @Buffer;
  PC := PC + 1;
  PC := 1 + PC;
  PC := PC - 1;
  N := PC - PC;
  PA := PA + 1;
  PA := PA - 1;
  N := N + (PA - PA);
  PW := PW + 1;
  PB := PB + 1;
  PB := PB - 1;
  N := N + (PB - PB);
  PU := PU + 1;
  PU := PU - 1;
  N := N + (PU - PU) + (PU - PA);
  PU := PA;
  PA := PU;
  MS := MS + 1;
  MA := MA + 1;
  PL := PL + 1;
  DP := DP + 1;
  DP := 1 + DP;
  DP := DP - 1;
  PC := DP + 1;
  N := N + (DP - DP) + (DP - PC);
  I := DP + 1;
  I := PU + 1;
  I := PL + 1;
  WriteLn(N, PC^, PA^, PW^, PB^, PU^, MS^, MA^, PL^, DP^, PU[1], I);
end;

procedure ProgramPointers;
var
  MC: PMyChar;
  MA: PMyAnsi;
  MW: PMyWide;
  MO: PMyOwn;
  MS: PMySub;
  MT: PMyTypeAnsi;
  MB: PMyByte;
  MI: PMyInt;
  PI8: PShortInt;
  PW16: PWord;
  PM: PMathChar;
  PN: PMathInt;
  N: NativeInt;
begin
  MC := @Buffer;
  MA := @Buffer;
  MW := @Buffer;
  MO := @Buffer;
  MS := @Buffer;
  MT := @Buffer;
  MB := @Buffer;
  MI := @Buffer;
  PI8 := @Buffer;
  PW16 := @Buffer;
  PM := @Buffer;
  PN := @Buffer;
  MC := MC + 1;
  MC := 1 + MC;
  MC := MC - 1;
  N := MC - MC;
  MA := MA + 1;
  MW := MW - 1;
  MO := MO + 1;
  MS := MS + 1;
  MT := MT + 1;
  MB := MB + 1;
  MI := MI + 1;
  PI8 := PI8 + 1;
  PW16 := PW16 - 1;
  PM := PM + 1;
  PN := PN + 1;
  N := PN - PN;
  Inc(MC);
  Dec(MC);
  Inc(MA, 2);
  Inc(MO);
  Inc(MS);
  Inc(MB);
  Inc(MI);
  Dec(MI, 2);
  Inc(PI8);
  Dec(PW16);
  WriteLn(N, MC^, MA^, MW^, MO^, MS^, MT^, MB^, MI^, PI8^, PW16^, PM[1], PN[1]);
end;

{$POINTERMATH ON}
procedure UnderPointerMath;
var
  MC: PMyChar;
  MO: PMyOwn;
  MB: PMyByte;
  MI: PMyInt;
  PW16: PWord;
  N: NativeInt;
begin
  MC := @Buffer;
  MO := @Buffer;
  MB := @Buffer;
  MI := @Buffer;
  PW16 := @Buffer;
  MC := MC + 1;
  MC := MC - 1;
  N := MC - MC;
  MO := MO + 1;
  MB := 1 + MB;
  MI := MI + 2;
  N := N + (MI - MI);
  PW16 := PW16 - 1;
  WriteLn(N, MC^, MO^, MB^, MI^, PW16^, MC[1], MI[1]);
end;
{$POINTERMATH OFF}

procedure ArraysAndDistances;
var
  A0: array[0..7] of Char;
  B0: array[0..7] of AnsiChar;
  A1: array[1..8] of Char;
  Y0: array[0..7] of Byte;
  I0: array[0..3] of Integer;
  PC: PChar;
  PA: PAnsiChar;
  PB: PByte;
  P: Pointer;
  PI, PI2: PInteger;
  PM: PMathInt;
  I: Integer;
  I64: Int64;
  N: NativeInt;
  S: string;
begin
  A0 := 'abcdefg';
  B0 := 'ABCDEFG';
  I := 1;
  I64 := 1;
  PC := @A0;
  PA := @B0;
  PB := @Buffer;
  P := @Buffer;
  PI := @Buffer;
  PI2 := @Buffer;
  PM := @Buffer;
  S := 'x';
  PC := A0 + I;
  PC := I + A0;
  PC := A0 - 1;
  PA := B0 + 2;
  N := PA - A0;
  N := N + (A0 - PA) + (A0 - P) + (PI - A0) + (nil - A0) + (A0 - nil);
  N := N + (PC - PA) + (PA - PC) + (P - PC) + (PI - PC) + (nil - PC) + (PC - nil);
  N := N + (PB - PM) + (PM - PB) + (PC - B0);
  I := A0 + 1;
  I := B0 + 1;
  PC := A1 + 1;
  PC := 1 + A1;
  PB := Y0 + 1;
  N := I0 - 1;
  N := I0 * 2;
  PC := A0 + I64;
  PC := A0 - I64;
  PC := I64 + A0;
  PC := A0 + 1.5;
  PC := 1 - A0;
  N := B0 - A0;
  N := A0 - A0;
  N := PC - A1;
  N := P - P;
  N := PI - PI2;
  N := PM - PI;
  N := PB - P;
  N := PB - nil;
  N := P - nil;
  N := PB - I0;
  N := S - PC;
  PC := PC + nil;
  WriteLn(N, PC^, PA^, I, S);
end;

procedure TMover.Move;
begin
  P := @Buffer;
  Q := @Buffer;
  P := P + 1;
  Q := Q + 1;
  Inc(P);
  WriteLn(P^, Q^);
end;

var
  GC: PMyChar;
  GB: PMyByte;
  GP: PChar;
  GN: NativeInt;
  M: TMover;
begin
  SystemPointers;
  ProgramPointers;
  UnderPointerMath;
  M := TMover.Create;
  M.Move;
  M.Free;
  GC := @Buffer;
  GB := @Buffer;
  GP := @Buffer;
  GC := GC + 1;
  GB := GB - 1;
  GN := GC - GC;
  GP := GP + 2;
  Inc(GC);
  Dec(GB);
  WriteLn(GN, GC^, GB^, GP^);
end.
