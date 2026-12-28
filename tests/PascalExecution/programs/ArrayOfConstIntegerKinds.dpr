program ArrayOfConstIntegerKinds;
{ Each integer's TVarRec kind in an array of const (TO-DO-PAS "Native Pascal: A Cardinal in an Array of Const as
  vtInteger"), as dcc64 37.0 gives it: an integer of 32 bits or fewer a vtInteger (0) of its 32 bits, a Cardinal and a
  LongWord too, one holding 3000000000, Cardinal(4), High(Cardinal), the constant 3000000000 and C + 1 among them, so
  that Format's %d of a Cardinal above MaxInt is negative and %u and %x its own digits; an 8-byte one a vtInt64 (16),
  Int64, UInt64, NativeInt, NativeUInt, an 8-byte subrange, 5000000000 and C + I. }

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TSR = 0..5000000000;
  TSC = 1..70000;
  TSB = 0..200;

procedure Show(const Args: array of const);
var
  I: Integer;
begin
  for I := 0 to High(Args) do
  begin
    if I > 0 then Write(' ');
    Write(Args[I].VType);
  end;
  Writeln;
end;

var
  B: Byte; S: ShortInt; W: Word; M: SmallInt; I: Integer; C, CB: Cardinal; L: Int64; U: UInt64;
  NI: NativeInt; NU: NativeUInt; LW: LongWord; LI: LongInt; SR: TSR; SC: TSC; SB: TSB;
begin
  B := 1; S := -1; W := 2; M := -2; I := 3; C := 4; CB := 3000000000; L := 5; U := 6; NI := 7; NU := 8; LW := 9; LI := 10;
  SR := 11; SC := 12; SB := 13;
  Show([B, S, W, M, I, C, CB, L, U, NI, NU, LW, LI]);
  Show([SR, SC, SB]);
  Show([Cardinal(4), SizeOf(I), 3000000000, 5, -5, 5000000000, High(Cardinal), Byte(3), UInt64(7)]);
  Show([C + 1, C + I, W + 1, W * W, U + 1, Ord('A')]);
  Writeln(Format('%d %u %x %d %u %x', [CB, CB, CB, C, C, C]));
  Writeln(Format('%d %u %x', [U, U, U]));
  Writeln(Format('%d %x', [NU, NU]));
  Writeln(Format('%d %d %u', [W * W, High(Cardinal), 3000000000]));
end.

(* Output:
0 0 0 0 0 0 0 16 16 16 16 0 0
16 0 0
0 0 0 0 0 16 0 0 16
0 16 0 0 16 0
-1294967296 3000000000 B2D05E00 4 4 4
6 6 6
8 8
4 -1 3000000000
*)
