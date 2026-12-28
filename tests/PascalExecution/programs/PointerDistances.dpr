program PointerDistances;
{ Pointer arithmetic as dcc64 37.0 allows it (TO-DO-PAS "Native Pascal: Pointer Arithmetic as dcc64 Allows It"): an array
  of characters from 0 plus or minus an integer is the PChar or the PAnsiChar of its element there (A0 + I, I + A0, A0 -
  1), given to a routine's overloads as one; one pointer minus another is their distance in elements of the left one's
  target, of the right one's where the left one is untyped or nil, where either is a PChar, a PAnsiChar or such an array
  (PC - PA 4 and PA - PC -8 for 8 bytes, P - PC, PI - PC, nil - PC, PA - A0), or where both move (PB - PM, PM - PB). In a
  routine, a method, a unit's routine and the main block. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  PointerDistancesUnit;

type
{$POINTERMATH ON}
  PMathInt = ^Integer;
{$POINTERMATH OFF}

  TCounter = class
    Chars: array[0..7] of Char;
    procedure Show;
  end;

var
  Buf: array[0..63] of Byte;

procedure Take(P: PChar); overload;
begin
  WriteLn('PChar ', P^);
end;

procedure Take(P: PAnsiChar); overload;
begin
  WriteLn('PAnsiChar ', P^);
end;

procedure Arrays;
var
  A0: array[0..7] of Char;
  B0: array[0..7] of AnsiChar;
  PC: PChar;
  PA: PAnsiChar;
  I: Integer;
  B: Byte;
  N: NativeInt;
begin
  A0 := 'abcdefg';
  B0 := 'ABCDEFG';
  I := 2;
  B := 3;
  PC := A0 + I;
  Write(PC^);
  PC := A0 - 1 + 3;
  Write(PC^);
  PC := I + A0;
  Write(PC^);
  PC := A0 + B;
  WriteLn(PC^, ' ', (A0 + 3)^, ' ', (A0 + 3)[1], ' ', (B0 + 1)^);
  PC := @A0[5];
  PA := @B0[4];
  N := PC - A0;
  Write(N, ' ', A0 - PC, ' ', PA - B0, ' ', B0 - PA, ' ');
  PA := PAnsiChar(@A0[0]);
  WriteLn(PA - A0, ' ', A0 - PA, ' ', A0 - nil > 0, ' ', nil - A0 < 0);
  Take(A0 + 1);
  Take(B0 + 1);
end;

procedure Distances;
var
  PC: PChar;
  PA: PAnsiChar;
  PB: PByte;
  P: Pointer;
  PI: PInteger;
  PM: PMathInt;
begin
  PC := @Buf[8];
  PA := @Buf[0];
  PB := @Buf[4];
  P := @Buf[2];
  PI := @Buf[12];
  PM := @Buf[24];
  WriteLn('PC - PA ', PC - PA, ', PA - PC ', PA - PC, ', PC - PB ', PC - PB, ', PB - PC ', PB - PC);
  WriteLn('PC - P ', PC - P, ', P - PC ', P - PC, ', PC - PI ', PC - PI, ', PI - PC ', PI - PC);
  WriteLn('PM - PC ', PM - PC, ', PC - PM ', PC - PM, ', PB - PM ', PB - PM, ', PM - PB ', PM - PB);
  WriteLn('PC - @Buf ', PC - @Buf, ', nil - PC ', nil - PC < 0, ', PC - nil ', PC - nil > 0);
end;

procedure TCounter.Show;
var
  P: PChar;
begin
  Chars := 'method';
  P := Chars + 4;
  WriteLn('method ', P^, ' ', P - Chars, ' ', Chars - P);
end;

var
  A0: array[0..3] of Char;
  PC: PChar;
  C: TCounter;
begin
  Arrays;
  Distances;
  C := TCounter.Create;
  C.Show;
  C.Free;
  A0 := 'mai';
  PC := A0 + 2;
  WriteLn('main ', PC^, ' ', PC - A0, ' ', UnitDistances);
end.

(* Output:
cccd d e B
5 -5 4 -4 0 0 TRUE TRUE
PChar b
PAnsiChar B
PC - PA 4, PA - PC -8, PC - PB 2, PB - PC -4
PC - P 3, P - PC -3, PC - PI -2, PI - PC 1
PM - PC 4, PC - PM -8, PB - PM -20, PM - PB 5
PC - @Buf 4, nil - PC TRUE, PC - nil TRUE
method o 4 -4
main i 2 n 3 -1 0
*)
