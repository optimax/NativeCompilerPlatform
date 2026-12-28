program CharArrayJoins;

{ + of an array of AnsiChar and a character constant or another array of AnsiChar, as dcc64 37.0 types and reports it
  (TO-DO-PAS "Native Pascal: An Array of AnsiChar Joined to a Constant as a ShortString"): a ShortString where the
  characters it may hold (each array's count, each constant's length) are at most 254, an AnsiString beyond; such a
  join beside a character constant, a string constant, an array or another join again; E2008 where an array holds
  more than 255. A character constant that the ANSI code page holds no byte for is W1062 twice, as dcc64 warns before
  its first error. Beside a string constant, a bare array is a string. }

{$APPTYPE CONSOLE}

type
  TMyAnsi = type AnsiChar;

const
  KA: array[1..3] of AnsiChar = 'xyz';
  KC = 'k';
  KS = 'ks';
  KW = #300;

var
  A1: array[1..4] of AnsiChar;
  A0: array[0..3] of AnsiChar;
  A2: array[1..2] of AnsiChar;
  PA: packed array[1..4] of AnsiChar;
  MA: array[1..3] of TMyAnsi;
  A127: array[1..127] of AnsiChar;
  A128: array[1..128] of AnsiChar;
  A253: array[1..253] of AnsiChar;
  A254: array[1..254] of AnsiChar;
  A256: array[1..256] of AnsiChar;
  B256: array[0..255] of AnsiChar;
  F1: array[1..4] of Char;
  SS: ShortString;
  S5: string[5];
  AStr: AnsiString;
  RB: RawByteString;
  V: Variant;
  I: Integer;
  P: PAnsiChar;

procedure TakeSS(const X: ShortString); begin end;
procedure TakeA(const X: AnsiString); begin end;
procedure Which(const X: ShortString); overload; begin end;
procedure Which(const X: AnsiString); overload; begin end;

begin
  SS := A1 + #300;
  SS := #$0410 + A1;
  SS := A1 + KW;
  SS := (A1 + 'x') + #301;
  SS := A1 + #$20AC;
  SS := A1 + #200;
  AStr := A254 + #300;
  SS := A1 + 'x';
  SS := 'x' + A1;
  S5 := A0 + 'x';
  AStr := A1 + A1;
  RB := PA + 'x';
  V := A1 + MA;
  TakeSS(A1 + A0);
  TakeA(KA + KC);
  Which(A1 + 'x');
  Which(A128 + A128);
  I := Length(A1 + 'x');
  SS := A1 + 'x' + 'y' + A0 + 'yz';
  if A1 + 'x' = 'ab' then ;
  if A1 + 'x' = AStr then ;
  if A1 + 'x' = SS then ;
  I := 'x' + A1;
  I := A0 + 'x';
  I := A1 + 'x';
  I := A1 + A1;
  I := PA + 'x';
  I := A1 + A2;
  I := MA + AnsiChar('m');
  I := KA + KC;
  I := A1 + 'x' + 'y';
  I := 'x' + A1 + 'y';
  I := (A1 + 'x') + 'yz';
  I := '' + (A1 + 'x');
  I := (A1 + 'x') + (A0 + 'y');
  I := A1 + KS;
  I := 'xy' + A1;
  I := A1 + '';
  I := A127 + A127;
  I := A128 + A128;
  I := A253 + 'x';
  I := A254 + 'x';
  I := (A1 + 'x') + A254;
  I := (A128 + A128) + 'x';
  I := A256 + 'x';
  I := A1 + B256;
  I := (A1 + 'x') + A256;
  P := A1 + 'x';
  I := F1 + 'x';
  I := A1 * A1;
end.
