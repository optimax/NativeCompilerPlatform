program OpenCharArraysGivenToStrings;
{ An open array of characters given to a string, as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: An Open Array of
  Characters Given to a String, as dcc64"): its characters up to its first #0, or all of them, as an array of characters
  from 0's, assigned to a string, an AnsiString, a WideString, a UTF8String, a RawByteString, an AnsiString(1251), a
  ShortString and a string[5] (cut to 5), typecast to each, given to a parameter of each, returned and written; an array
  of AnsiChar's bytes taken as they are into a byte string of any code page (a RawByteString's the system's), an array of
  Char's converted to it; ShortString(A) of an array of Char its first bytes, up to the first 0 byte; the overload it
  takes, a long string of its characters' size first, then a pointer to its characters, then the other strings. In a
  routine, a method of a unit's class and a function's result; each array here holds a #0, as dcc64 writes an array as
  a PChar, past its end to a #0. The same at -O0 and -O2. dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, OpenCharArraysGivenToStringsUnit;

type
  TA1251 = type AnsiString(1251);

procedure TakeS(const S: string);
begin
  WriteLn('string [', S, '] ', Length(S));
end;

procedure TakeA(const S: AnsiString);
begin
  WriteLn('AnsiString [', S, '] ', Length(S), ' ', StringCodePage(S));
end;

procedure TakeSS(const S: ShortString);
begin
  WriteLn('ShortString [', S, '] ', Length(S));
end;

procedure TakeW(const S: WideString);
begin
  WriteLn('WideString [', S, '] ', Length(S));
end;

procedure TakeU8(const S: UTF8String);
begin
  WriteLn('UTF8String [', S, '] ', Length(S), ' ', StringCodePage(S));
end;

procedure TakeValue(S: string);
begin
  S := S + '!';
  WriteLn('value [', S, '] ', Length(S));
end;

{ A byte string's bytes as numbers, and its code page. }
procedure Bytes(const Tag: string; const S: RawByteString);
var
  I: Integer;
begin
  Write(Tag, ' ', StringCodePage(S), ':');
  for I := 1 to Length(S) do
    Write(' ', Ord(S[I]));
  WriteLn;
end;

{ A string's characters as numbers. }
procedure Chars(const Tag: string; const S: string);
var
  I: Integer;
begin
  Write(Tag, ':');
  for I := 1 to Length(S) do
    Write(' ', Ord(S[I]));
  WriteLn;
end;

function AsString(const A: array of Char): string;
begin
  Result := A;
end;

function AsAnsi(const AA: array of AnsiChar): AnsiString;
begin
  Result := AA;
end;

procedure Given(const A: array of Char; const AA: array of AnsiChar);
var
  S: string;
  AnS: AnsiString;
  SS: ShortString;
  S5: string[5];
  WS: WideString;
  U8: UTF8String;
  R: RawByteString;
  T: TA1251;
begin
  S := A;
  WriteLn('S := A [', S, '] ', Length(S));
  S := AA;
  WriteLn('S := AA [', S, '] ', Length(S));
  AnS := A;
  WriteLn('AnS := A [', AnS, '] ', Length(AnS));
  AnS := AA;
  WriteLn('AnS := AA [', AnS, '] ', Length(AnS));
  SS := AA;
  WriteLn('SS := AA [', SS, '] ', Length(SS));
  S5 := AA;
  WriteLn('S5 := AA [', S5, '] ', Length(S5));
  WS := A;
  WriteLn('WS := A [', WS, '] ', Length(WS));
  WS := AA;
  WriteLn('WS := AA [', WS, '] ', Length(WS));
  U8 := AA;
  Bytes('U8 := AA', U8);
  U8 := A;
  Bytes('U8 := A', U8);
  R := AA;
  Bytes('R := AA', R);
  T := AA;
  Bytes('T := AA', T);
  T := A;
  Bytes('T := A', T);
  WriteLn('casts [', string(A), '] [', string(AA), '] [', AnsiString(AA), '] [', AnsiString(A), '] [', WideString(A),
    '] [', WideString(AA), '] [', ShortString(AA), '] [', ShortString(A), ']');
  Bytes('UTF8String(AA)', UTF8String(AA));
  Bytes('UTF8String(A)', UTF8String(A));
  Bytes('RawByteString(AA)', RawByteString(AA));
  Bytes('TA1251(AA)', TA1251(AA));
  Chars('string(AA)', string(AA));
  TakeS(A);
  TakeS(AA);
  TakeA(AA);
  TakeA(A);
  TakeSS(AA);
  TakeW(A);
  TakeW(AA);
  TakeU8(AA);
  TakeValue(A);
  TakeValue(AA);
  WriteLn('results [', AsString(A), '] [', AsAnsi(AA), ']');
  WriteLn('Write [', A, '] [', AA, ']');
  Write(A);
  Write(AA);
  WriteLn;
  WriteLn(A:6, '|', AA:6, '|', A:1, '|');
end;

{ Characters beyond ASCII, as numbers. }
procedure Beyond(const A: array of Char; const AA: array of AnsiChar);
var
  S: string;
  AnS: AnsiString;
  SS: ShortString;
  WS: WideString;
  U8: UTF8String;
  T: TA1251;
begin
  S := A;
  Chars('S := A', S);
  S := AA;
  Chars('S := AA', S);
  AnS := A;
  Bytes('AnS := A', AnS);
  AnS := AA;
  Bytes('AnS := AA', AnS);
  SS := AA;
  Bytes('SS := AA', AnsiString(SS));
  WS := A;
  Chars('WS := A', WS);
  WS := AA;
  Chars('WS := AA', WS);
  U8 := AA;
  Bytes('U8 := AA', U8);
  U8 := A;
  Bytes('U8 := A', U8);
  T := AA;
  Bytes('T := AA', T);
  T := A;
  Bytes('T := A', T);
  Chars('string(A)', string(A));
  Bytes('AnsiString(A)', AnsiString(A));
  Bytes('ShortString(A)', AnsiString(ShortString(A)));
  Bytes('UTF8String(A)', UTF8String(A));
  Bytes('TA1251(A)', TA1251(A));
end;

procedure SA(const S: string); overload; begin WriteLn('SA string ', S); end;
procedure SA(const S: AnsiString); overload; begin WriteLn('SA AnsiString ', S); end;
procedure SW(const S: string); overload; begin WriteLn('SW string ', S); end;
procedure SW(const S: WideString); overload; begin WriteLn('SW WideString ', S); end;
procedure HA(const S: ShortString); overload; begin WriteLn('HA ShortString ', S); end;
procedure HA(const S: AnsiString); overload; begin WriteLn('HA AnsiString ', S); end;
procedure UA(const S: UTF8String); overload; begin WriteLn('UA UTF8String ', S); end;
procedure UA(const S: AnsiString); overload; begin WriteLn('UA AnsiString ', S); end;
procedure VS(const V: Variant); overload; begin WriteLn('VS Variant'); end;
procedure VS(const S: string); overload; begin WriteLn('VS string ', S); end;
procedure PS(P: PChar); overload; begin WriteLn('PS PChar ', P); end;
procedure PS(const S: string); overload; begin WriteLn('PS string ', S); end;
procedure PA(P: PChar); overload; begin WriteLn('PA PChar ', P); end;
procedure PA(const S: AnsiString); overload; begin WriteLn('PA AnsiString ', S); end;
procedure PW(P: PChar); overload; begin WriteLn('PW PChar ', P); end;
procedure PW(const S: WideString); overload; begin WriteLn('PW WideString ', S); end;
procedure PU(P: PChar); overload; begin WriteLn('PU PChar ', P); end;
procedure PU(const S: UTF8String); overload; begin WriteLn('PU UTF8String ', S); end;
procedure QA(P: PAnsiChar); overload; begin WriteLn('QA PAnsiChar ', P); end;
procedure QA(const S: AnsiString); overload; begin WriteLn('QA AnsiString ', S); end;
procedure QS(P: PAnsiChar); overload; begin WriteLn('QS PAnsiChar ', P); end;
procedure QS(const S: string); overload; begin WriteLn('QS string ', S); end;
procedure QH(P: PAnsiChar); overload; begin WriteLn('QH PAnsiChar ', P); end;
procedure QH(const S: ShortString); overload; begin WriteLn('QH ShortString ', S); end;
procedure QU(P: PAnsiChar); overload; begin WriteLn('QU PAnsiChar ', P); end;
procedure QU(const S: UTF8String); overload; begin WriteLn('QU UTF8String ', S); end;
procedure QW(P: PAnsiChar); overload; begin WriteLn('QW PAnsiChar ', P); end;
procedure QW(const S: WideString); overload; begin WriteLn('QW WideString ', S); end;
procedure PV(P: PChar); overload; begin WriteLn('PV PChar ', P); end;
procedure PV(const V: Variant); overload; begin WriteLn('PV Variant'); end;

{ The overload an open array of characters takes. }
procedure Chosen(const A: array of Char; const AA: array of AnsiChar);
begin
  SA(AA);
  SA(A);
  SW(A);
  SW(AA);
  HA(AA);
  UA(AA);
  VS(A);
  VS(AA);
  PS(A);
  PA(A);
  PW(A);
  PU(A);
  PV(A);
  QA(AA);
  QS(AA);
  QH(AA);
  QU(AA);
  QW(AA);
end;

var
  Shower: TShower;
begin
  Given(['a', 'b', #0, 'z'], ['p', 'q', #0, 'z']);
  Given(['x', 'y', #0], ['m', 'n', #0]);
  Given(['l', 'o', 'n', 'g', 'e', 'r', #0], ['L', 'O', 'N', 'G', 'E', 'R', #0]);
  Given([#0], [#0]);
  Beyond(['h', #$00E9, #$0418, #0], ['h', #$E9, #$C8, #0]);
  Beyond([#$0141, #$00FF, 'z'], [#$80, #$FF, 'z']);
  Chosen(['a', 'b', #0], ['p', 'q', #0]);
  Shower := TShower.Create;
  Shower.Show(['u', 'n', 'i', 't', #0], ['a', 'n', 's', 'i', #0]);
  WriteLn(Shower.Text);
  Shower.Free;
end.
(* Output:
S := A [ab] 2
S := AA [pq] 2
AnS := A [ab] 2
AnS := AA [pq] 2
SS := AA [pq] 2
S5 := AA [pq] 2
WS := A [ab] 2
WS := AA [pq] 2
U8 := AA 65001: 112 113
U8 := A 65001: 97 98
R := AA 1252: 112 113
T := AA 1251: 112 113
T := A 1251: 97 98
casts [ab] [pq] [pq] [ab] [ab] [pq] [pq] [a]
UTF8String(AA) 65001: 112 113
UTF8String(A) 65001: 97 98
RawByteString(AA) 1252: 112 113
TA1251(AA) 1251: 112 113
string(AA): 112 113
string [ab] 2
string [pq] 2
AnsiString [pq] 2 1252
AnsiString [ab] 2 1252
ShortString [pq] 2
WideString [ab] 2
WideString [pq] 2
UTF8String [pq] 2 65001
value [ab!] 3
value [pq!] 3
results [ab] [pq]
Write [ab] [pq]
abpq
    ab|    pq|ab|
S := A [xy] 2
S := AA [mn] 2
AnS := A [xy] 2
AnS := AA [mn] 2
SS := AA [mn] 2
S5 := AA [mn] 2
WS := A [xy] 2
WS := AA [mn] 2
U8 := AA 65001: 109 110
U8 := A 65001: 120 121
R := AA 1252: 109 110
T := AA 1251: 109 110
T := A 1251: 120 121
casts [xy] [mn] [mn] [xy] [xy] [mn] [mn] [x]
UTF8String(AA) 65001: 109 110
UTF8String(A) 65001: 120 121
RawByteString(AA) 1252: 109 110
TA1251(AA) 1251: 109 110
string(AA): 109 110
string [xy] 2
string [mn] 2
AnsiString [mn] 2 1252
AnsiString [xy] 2 1252
ShortString [mn] 2
WideString [xy] 2
WideString [mn] 2
UTF8String [mn] 2 65001
value [xy!] 3
value [mn!] 3
results [xy] [mn]
Write [xy] [mn]
xymn
    xy|    mn|xy|
S := A [longer] 6
S := AA [LONGER] 6
AnS := A [longer] 6
AnS := AA [LONGER] 6
SS := AA [LONGER] 6
S5 := AA [LONGE] 5
WS := A [longer] 6
WS := AA [LONGER] 6
U8 := AA 65001: 76 79 78 71 69 82
U8 := A 65001: 108 111 110 103 101 114
R := AA 1252: 76 79 78 71 69 82
T := AA 1251: 76 79 78 71 69 82
T := A 1251: 108 111 110 103 101 114
casts [longer] [LONGER] [LONGER] [longer] [longer] [LONGER] [LONGER] [l]
UTF8String(AA) 65001: 76 79 78 71 69 82
UTF8String(A) 65001: 108 111 110 103 101 114
RawByteString(AA) 1252: 76 79 78 71 69 82
TA1251(AA) 1251: 76 79 78 71 69 82
string(AA): 76 79 78 71 69 82
string [longer] 6
string [LONGER] 6
AnsiString [LONGER] 6 1252
AnsiString [longer] 6 1252
ShortString [LONGER] 6
WideString [longer] 6
WideString [LONGER] 6
UTF8String [LONGER] 6 65001
value [longer!] 7
value [LONGER!] 7
results [longer] [LONGER]
Write [longer] [LONGER]
longerLONGER
longer|LONGER|longer|
S := A [] 0
S := AA [] 0
AnS := A [] 0
AnS := AA [] 0
SS := AA [] 0
S5 := AA [] 0
WS := A [] 0
WS := AA [] 0
U8 := AA 1252:
U8 := A 1252:
R := AA 1252:
T := AA 1252:
T := A 1252:
casts [] [] [] [] [] [] [] []
UTF8String(AA) 1252:
UTF8String(A) 1252:
RawByteString(AA) 1252:
TA1251(AA) 1252:
string(AA):
string [] 0
string [] 0
AnsiString [] 0 1252
AnsiString [] 0 1252
ShortString [] 0
WideString [] 0
WideString [] 0
UTF8String [] 0 1252
value [!] 1
value [!] 1
results [] []
Write [] []

      |      | |
S := A: 104 233 1048
S := AA: 104 233 200
AnS := A 1252: 104 233 63
AnS := AA 1252: 104 233 200
SS := AA 1252: 104 233 200
WS := A: 104 233 1048
WS := AA: 104 233 200
U8 := AA 65001: 104 233 200
U8 := A 65001: 104 195 169 208 152
T := AA 1251: 104 233 200
T := A 1251: 104 101 200
string(A): 104 233 1048
AnsiString(A) 1252: 104 233 63
ShortString(A) 1252: 104
UTF8String(A) 65001: 104 195 169 208 152
TA1251(A) 1251: 104 101 200
S := A: 321 255 122
S := AA: 8364 255 122
AnS := A 1252: 76 255 122
AnS := AA 1252: 128 255 122
SS := AA 1252: 128 255 122
WS := A: 321 255 122
WS := AA: 8364 255 122
U8 := AA 65001: 128 255 122
U8 := A 65001: 197 129 195 191 122
T := AA 1251: 128 255 122
T := A 1251: 76 121 122
string(A): 321 255 122
AnsiString(A) 1252: 76 255 122
ShortString(A) 1252: 65 1 255
UTF8String(A) 65001: 197 129 195 191 122
TA1251(A) 1251: 76 121 122
SA AnsiString pq
SA string ab
SW string ab
SW string pq
HA AnsiString pq
UA UTF8String pq
VS string ab
VS string pq
PS string ab
PA PChar ab
PW WideString ab
PU PChar ab
PV PChar ab
QA AnsiString pq
QS PAnsiChar pq
QH PAnsiChar pq
QU UTF8String pq
QW PAnsiChar pq
unit ansi
unit/ansi/ansi/unit
*)
