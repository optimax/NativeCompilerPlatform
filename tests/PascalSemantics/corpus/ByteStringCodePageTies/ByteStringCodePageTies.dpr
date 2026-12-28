program ByteStringCodePageTies;

{ Overloads of byte strings that dcc64 37.0 ranks alike for bytes given to them (TO-DO-PAS "Native Pascal: Byte String
  Overload Choices as dcc64's"): a RawByteString beside any other byte string neither takes as it is, an AnsiString(1252)
  among them; two AnsiString(N)s of other code pages; two short strings that both hold a short string. E2251 for each. }

{$APPTYPE CONSOLE}

type
  TA1252 = type AnsiString(1252);
  TA1251 = type AnsiString(1251);
  TS10 = string[10];
  TS20 = string[20];
  TAC5 = array[0..4] of AnsiChar;

const
  K200 = #200;

procedure AR(const X: AnsiString); overload; begin end;
procedure AR(const X: RawByteString); overload; begin end;
procedure UR(const X: UTF8String); overload; begin end;
procedure UR(const X: RawByteString); overload; begin end;
procedure R8(const X: RawByteString); overload; begin end;
procedure R8(const X: TA1252); overload; begin end;
procedure N2(const X: TA1252); overload; begin end;
procedure N2(const X: TA1251); overload; begin end;
procedure S2(const X: TS20); overload; begin end;
procedure S2(const X: ShortString); overload; begin end;

var
  A: AnsiString;
  A8: TA1252;
  A1: TA1251;
  U: UTF8String;
  SS: ShortString;
  S10: TS10;
  PA: PAnsiChar;
  AC: AnsiChar;
  Arr: TAC5;
begin
  AR(A8);
  AR(U);
  AR(SS);
  AR(PA);
  AR(AC);
  AR(Arr);
  AR(#200);
  AR(K200);
  UR(A8);
  UR(Arr);
  UR(#200);
  UR(S10);
  R8(A);
  R8(A1);
  N2(A);
  N2(U);
  S2(S10);
end.
