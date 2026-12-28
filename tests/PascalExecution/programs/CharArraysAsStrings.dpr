program CharArraysAsStrings;

// Arrays of characters of one index given to strings, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: Character
// Arrays Assigned to a String as dcc64"): one whose index starts at 0 (an Integer's, an enumeration's, Boolean's) is its
// characters up to its first #0; one whose index starts elsewhere is all its characters, #0 among them. An array of
// Char is converted to a byte string's code page; an array of AnsiChar's bytes are a byte string's as they are, in its
// code page, and converted from the system's code page to a string; a short string takes only an array of AnsiChar, but
// ShortString(F) of an array of Char is its first bytes, as many as it has characters.

{$APPTYPE CONSOLE}

type
  TE = (eA, eB, eC);
  TCyrillic = type AnsiString(1251);

var
  F1: array[1..8] of Char;
  F0: array[0..7] of Char;
  A1: array[1..8] of AnsiChar;
  A0: array[0..7] of AnsiChar;
  FE: array[TE] of Char;
  FB: array[Boolean] of Char;
  FC: array['a'..'c'] of Char;
  FN: array[-1..2] of Char;
  W4: array[1..4] of Char;
  W0: array[0..3] of Char;
  B4: array[1..4] of AnsiChar;
  B0: array[0..3] of AnsiChar;
  S: string;
  T: AnsiString;
  U8: UTF8String;
  RB: RawByteString;
  C: TCyrillic;
  WS: WideString;
  SS: ShortString;
  S5: string[5];
  I: Integer;

procedure Show(const Name: string; const X: string);
var
  J: Integer;
begin
  Write(Name, ' ', Length(X), ':');
  for J := 1 to Length(X) do Write(' ', Ord(X[J]));
  WriteLn;
end;

procedure ShowBytes(const Name: string; const X: RawByteString);
var
  J: Integer;
begin
  Write(Name, ' ', Length(X), ' ', StringCodePage(X), ':');
  for J := 1 to Length(X) do Write(' ', Ord(X[J]));
  WriteLn;
end;

procedure ShowShort(const Name: string; const X: ShortString);
var
  J: Integer;
begin
  Write(Name, ' ', Length(X), ':');
  for J := 1 to Length(X) do Write(' ', Ord(X[J]));
  WriteLn;
end;

function GetS: string;
begin
  Result := F1;
end;

function GetShort: ShortString;
begin
  Result := B4;
end;

begin
  for I := 1 to 8 do F1[I] := Chr(Ord('a') + I - 1);
  for I := 0 to 7 do F0[I] := Chr(Ord('A') + I);
  for I := 1 to 8 do A1[I] := AnsiChar(Ord('p') + I - 1);
  for I := 0 to 7 do A0[I] := AnsiChar(Ord('P') + I);
  FE[eA] := 'x'; FE[eB] := 'y'; FE[eC] := 'z';
  FB[False] := 'f'; FB[True] := 't';
  FC['a'] := 'k'; FC['b'] := #0; FC['c'] := 'm';
  FN[-1] := 'q'; FN[0] := 'r'; FN[1] := 's'; FN[2] := 't';
  S := F1; Show('F1', S);
  S := F0; Show('F0', S);
  S := A1; Show('A1', S);
  S := A0; Show('A0', S);
  S := FE; Show('FE', S);
  S := FB; Show('FB', S);
  S := FC; Show('FC', S);
  S := FN; Show('FN', S);
  F1[4] := #0; F0[4] := #0; A1[4] := #0; A0[4] := #0;
  S := F1; Show('F1 #0', S);
  S := F0; Show('F0 #0', S);
  S := A1; Show('A1 #0', S);
  S := A0; Show('A0 #0', S);
  FE[eB] := #0; FB[False] := #0;
  S := FE; Show('FE #0', S);
  S := FB; Show('FB #0', S);
  F1[1] := #0;
  S := F1; Show('F1 #0 first', S);
  F1[1] := #$263A; F1[4] := 'd';
  Show('GetS', GetS);
  Show('string(F1)', string(F1));
  Show('argument', F1);
  WS := A1; Show('WideString', WS);

  W4[1] := #$E9; W4[2] := #$416; W4[3] := #$263A; W4[4] := 'd';
  T := W4; ShowBytes('AnsiString', T);
  U8 := W4; ShowBytes('UTF8String', U8);
  RB := W4; ShowBytes('RawByteString', RB);
  C := W4; ShowBytes('AnsiString(1251)', C);
  ShowBytes('AnsiString(W4)', AnsiString(W4));
  B4[1] := #$E9; B4[2] := #$C6; B4[3] := 'c'; B4[4] := #0;
  U8 := B4; ShowBytes('UTF8String of AnsiChar', U8);
  C := B4; ShowBytes('AnsiString(1251) of AnsiChar', C);
  RB := B4; ShowBytes('RawByteString of AnsiChar', RB);
  S := B4; Show('string of AnsiChar', S);
  B0[0] := #$E9; B0[1] := #$C6; B0[2] := #0; B0[3] := 'x';
  U8 := B0; ShowBytes('UTF8String of AnsiChar #0', U8);
  C := B0; ShowBytes('AnsiString(1251) of AnsiChar #0', C);

  SS := A1; ShowShort('ShortString', SS);
  S5 := A1; ShowShort('string[5]', S5);
  SS := A0; ShowShort('ShortString #0', SS);
  A1[4] := 'd';
  ShowShort('ShortString argument', A1);
  B4[1] := 'a'; B4[2] := 'b'; B4[3] := 'c'; B4[4] := 'd';
  ShowShort('GetShort', GetShort);
  ShowShort('ShortString(B4)', ShortString(B4));
  W4[1] := 'a'; W4[2] := #$263A; W4[3] := #0; W4[4] := 'd';
  ShowShort('ShortString(W4)', ShortString(W4));
  W0[0] := 'a'; W0[1] := #$E9; W0[2] := #0; W0[3] := 'd';
  ShowShort('ShortString(W0)', ShortString(W0));
end.

(* Output:
F1 8: 97 98 99 100 101 102 103 104
F0 8: 65 66 67 68 69 70 71 72
A1 8: 112 113 114 115 116 117 118 119
A0 8: 80 81 82 83 84 85 86 87
FE 3: 120 121 122
FB 2: 102 116
FC 3: 107 0 109
FN 4: 113 114 115 116
F1 #0 8: 97 98 99 0 101 102 103 104
F0 #0 4: 65 66 67 68
A1 #0 8: 112 113 114 0 116 117 118 119
A0 #0 4: 80 81 82 83
FE #0 1: 120
FB #0 0:
F1 #0 first 8: 0 98 99 0 101 102 103 104
GetS 8: 9786 98 99 100 101 102 103 104
string(F1) 8: 9786 98 99 100 101 102 103 104
argument 8: 9786 98 99 100 101 102 103 104
WideString 8: 112 113 114 0 116 117 118 119
AnsiString 4 1252: 233 63 63 100
UTF8String 8 65001: 195 169 208 150 226 152 186 100
RawByteString 4 1252: 233 63 63 100
AnsiString(1251) 4 1251: 101 198 79 100
AnsiString(W4) 4 1252: 233 63 63 100
UTF8String of AnsiChar 4 65001: 233 198 99 0
AnsiString(1251) of AnsiChar 4 1251: 233 198 99 0
RawByteString of AnsiChar 4 1252: 233 198 99 0
string of AnsiChar 4: 233 198 99 0
UTF8String of AnsiChar #0 2 65001: 233 198
AnsiString(1251) of AnsiChar #0 2 1251: 233 198
ShortString 8: 112 113 114 0 116 117 118 119
string[5] 5: 112 113 114 0 116
ShortString #0 4: 80 81 82 83
ShortString argument 8: 112 113 114 100 116 117 118 119
GetShort 4: 97 98 99 100
ShortString(B4) 4: 97 98 99 100
ShortString(W4) 4: 97 0 58 38
ShortString(W0) 1: 97
*)
