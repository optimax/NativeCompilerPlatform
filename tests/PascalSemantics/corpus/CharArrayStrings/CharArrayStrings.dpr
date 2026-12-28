program CharArrayStrings;

{ Arrays of characters of one index given to strings, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: Character
  Arrays Assigned to a String as dcc64"): any such array, whatever its bounds, is taken by a long string; an array of
  AnsiChar given to a string or a WideString is W1057, an array of Char given to a byte string W1058, to a UTF8String
  W1057, each naming the element type and the string's; a typecast warns of nothing. A short string takes only an
  array of AnsiChar, and any other value given to one is E2008. }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);
  TLow = 'a'..'z';
  TMyAnsi = type AnsiChar;
  TCyrillic = type AnsiString(1251);
  TS = string;

const
  K: array[1..3] of Char = 'abc';
  KA: array[1..3] of AnsiChar = 'xyz';

var
  F1: array[1..4] of Char;
  F0: array[0..3] of Char;
  FE: array[TE] of Char;
  FC: array['a'..'c'] of Char;
  FN: array[-1..2] of Char;
  PF: packed array[1..4] of Char;
  L1: array[1..3] of TLow;
  A1: array[1..4] of AnsiChar;
  A0: array[0..3] of AnsiChar;
  MA: array[1..3] of TMyAnsi;
  PA: packed array[1..4] of AnsiChar;
  Sq: array[0..1, 0..1] of AnsiChar;
  IA: array[1..4] of Integer;
  DA: array of AnsiChar;
  S: string;
  T: TS;
  AStr: AnsiString;
  U8: UTF8String;
  RB: RawByteString;
  C: TCyrillic;
  WS: WideString;
  SS: ShortString;
  S5: string[5];
  I: Integer;
  D: Double;
  O: TObject;

procedure TakeS(const X: string); begin end;
procedure TakeA(const X: AnsiString); begin end;
procedure TakeSS(X: ShortString); begin end;
procedure Q; begin end;

function GetA: AnsiString;
begin
  Result := F1;
end;

function GetS: string;
begin
  Exit(A1);
end;

function GetSS: ShortString;
begin
  Result := F1;
end;

begin
  S := F1;
  S := F0;
  S := FE;
  S := FC;
  S := FN;
  S := PF;
  S := K;
  WS := F1;
  AStr := A1;
  U8 := A1;
  RB := A1;
  C := A1;
  SS := A1;
  SS := A0;
  S5 := PA;
  S5 := KA;
  TakeS(F1);
  TakeA(A1);
  TakeSS(A1);
  S := string(F1);
  S := string(A1);
  AStr := AnsiString(F1);
  U8 := UTF8String(A1);
  WS := WideString(A1);
  SS := ShortString(F1);
  SS := ShortString(A1);
  S := A1;
  S := A0;
  S := MA;
  S := KA;
  T := A1;
  WS := A1;
  AStr := F1;
  AStr := F0;
  AStr := L1;
  U8 := F1;
  RB := F1;
  C := F1;
  TakeS(A1);
  TakeA(F1);
  SS := F1;
  SS := F0;
  S5 := F1;
  SS := Sq;
  SS := IA;
  SS := DA;
  TakeSS(F1);
  TakeSS(F0);
  SS := I;
  SS := D;
  SS := O;
  SS := nil;
  SS := Q;
  TakeSS(Q);
  TakeSS(3);
  SS := 5;
end.
