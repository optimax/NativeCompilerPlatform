program StringArgumentWarnings;

{ A value that is no constant given to a string parameter, as dcc64 37.0 warns of its conversion (TO-DO-PAS "Native
  Pascal: E2494 Lines and W1057 or W1058 Beside E2251"): UTF-16 text or a Variant to a byte string W1058, to a UTF8String
  W1057, to a short string W1058 (a Char's as 'string', a PChar's nothing); bytes to a string or a WideString W1057; a
  byte string to another of another code page W1057 to 'string', then from 'string' to it, nothing to or from a
  RawByteString; nothing for a constant that converts without loss. }

{$APPTYPE CONSOLE}

type
  TA1251 = type AnsiString(1251);
  TS10 = string[10];

procedure TS(const X: string); begin end;
procedure TA(const X: AnsiString); begin end;
procedure TA1(X: TA1251); begin end;
procedure TU(const X: UTF8String); begin end;
procedure TR(const X: RawByteString); begin end;
procedure TW(const X: WideString); begin end;
procedure TSS(const X: ShortString); begin end;
procedure T10(X: TS10); begin end;

function GetS: string; begin Result := 'g' end;

var
  S: string;
  A: AnsiString;
  A1: TA1251;
  U8: UTF8String;
  RB: RawByteString;
  W: WideString;
  SS: ShortString;
  S10: TS10;
  PC: PChar;
  PA: PAnsiChar;
  C: Char;
  AC: AnsiChar;
  V: Variant;
begin
  PC := nil;
  PA := nil;
  C := 'c';
  AC := 'a';
  TA(S);
  TA1(S);
  TU(S);
  TR(S);
  TSS(S);
  T10(S);
  TW(S);
  TA(PC);
  TR(PC);
  TU(PC);
  TSS(PC);
  TA(C);
  TSS(C);
  TS(C);
  TA(V);
  TU(V);
  TSS(V);
  TS(V);
  TA(W);
  TS(A);
  TW(A);
  TU(A);
  TA1(A);
  TR(A);
  TSS(A);
  TS(U8);
  TA(U8);
  TR(U8);
  TA(A1);
  TS(RB);
  TA(RB);
  TS(SS);
  TA(SS);
  TW(S10);
  TS(PA);
  TA(PA);
  TS(AC);
  TU(AC);
  TA(GetS);
  TA(S + 'x');
  TA('abc');
  TS('abc');
  TU('abc');
end.
