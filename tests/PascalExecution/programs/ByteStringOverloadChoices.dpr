program ByteStringOverloadChoices;

{ Overloads of byte strings, short strings and characters given bytes, as dcc64 37.0 chooses among them (TO-DO-PAS
  "Native Pascal: Byte String Overload Choices as dcc64's"): a byte string by its code page, a UTF8String first, then
  an AnsiString, then an AnsiString(N), those alike; a short string that holds a short string or a character before
  any long string; a character literal of #128 to #255, or a constant declared as one, as an AnsiChar, Chr(200) and
  WideChar(#200) as a Char. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

type
  TA1252 = type AnsiString(1252);
  TA1251 = type AnsiString(1251);
  TS5 = string[5];
  TS10 = string[10];
  TS20 = string[20];
  TAC5 = array[0..4] of AnsiChar;
  TAC5b = array[1..5] of AnsiChar;

const
  K200 = #200;
  K65 = #65;

procedure AU(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure AU(const X: UTF8String); overload; begin Write(' UTF8') end;
procedure A8(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure A8(const X: TA1252); overload; begin Write(' 1252') end;
procedure U8(const X: UTF8String); overload; begin Write(' UTF8') end;
procedure U8(const X: TA1252); overload; begin Write(' 1252') end;
procedure N2(const X: TA1252); overload; begin Write(' 1252') end;
procedure N2(const X: TA1251); overload; begin Write(' 1251') end;
procedure AR(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure AR(const X: RawByteString); overload; begin Write(' Raw') end;
procedure SA(const X: ShortString); overload; begin Write(' Short') end;
procedure SA(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure S20A(const X: TS20); overload; begin Write(' S20') end;
procedure S20A(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure S20U(const X: TS20); overload; begin Write(' S20') end;
procedure S20U(const X: UTF8String); overload; begin Write(' UTF8') end;
procedure S5A(const X: TS5); overload; begin Write(' S5') end;
procedure S5A(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure S5S(const X: TS5); overload; begin Write(' S5') end;
procedure S5S(const X: ShortString); overload; begin Write(' Short') end;
procedure SW(const X: string); overload; begin Write(' string') end;
procedure SW(const X: WideString); overload; begin Write(' Wide') end;
procedure SAs(const X: string); overload; begin Write(' string') end;
procedure SAs(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure CA(X: Char); overload; begin Write(' Char') end;
procedure CA(X: AnsiChar); overload; begin Write(' AnsiChar') end;
procedure CAS(X: Char); overload; begin Write(' Char') end;
procedure CAS(const X: AnsiString); overload; begin Write(' Ansi') end;
procedure CS(X: Char); overload; begin Write(' Char') end;
procedure CS(const X: string); overload; begin Write(' string') end;

var
  A: AnsiString;
  A8v: TA1252;
  A1: TA1251;
  U: UTF8String;
  RB: RawByteString;
  SS: ShortString;
  S10: TS10;
  S5v: TS5;
  PA: PAnsiChar;
  AC: AnsiChar;
  Arr: TAC5;
  Arb: TAC5b;
begin
  A := 'a'; A8v := 'a'; A1 := 'a'; U := 'a'; RB := 'a'; SS := 'a'; S10 := 'a'; S5v := 'a'; AC := 'a';
  PA := PAnsiChar(A);
  Arr[0] := 'a'; Arr[1] := #0; Arb[1] := 'a'; Arb[2] := #0;
  Write('AU'); AU(A); AU(A8v); AU(A1); AU(U); AU(RB); AU(SS); AU(S10); AU(PA); AU(AC); AU(Arr); AU(Arb); AU(#200); AU(K200); WriteLn;
  Write('A8'); A8(A); A8(A8v); A8(A1); A8(U); A8(RB); A8(SS); A8(AC); A8(Arr); A8(#200); WriteLn;
  Write('U8'); U8(A); U8(A8v); U8(A1); U8(RB); U8(SS); U8(Arr); WriteLn;
  Write('N2'); N2(A8v); N2(A1); WriteLn;
  Write('AR'); AR(A); AR(RB); WriteLn;
  Write('SA'); SA(SS); SA(S10); SA(AC); SA(#200); SA(#$C8); SA(A); SA(PA); SA(Arr); WriteLn;
  Write('S20A'); S20A(S10); S20A(S5v); S20A(SS); WriteLn;
  Write('S20U'); S20U(S10); S20U(SS); WriteLn;
  Write('S5A'); S5A(S10); S5A(SS); S5A(S5v); WriteLn;
  Write('S5S'); S5S(S10); S5S(SS); S5S(S5v); WriteLn;
  Write('SW'); SW(#200); SW('abc'); WriteLn;
  Write('SAs'); SAs(#200); SAs(K200); SAs(#$C8); SAs(#65); SAs(K65); SAs(Chr(200)); SAs(WideChar(#200)); SAs(#300); WriteLn;
  Write('CA'); CA(#200); CA(K200); CA(#$C8); CA(#255); CA(#128); CA(#65); CA(#127); CA(Chr(200)); CA(WideChar(#200)); CA(#300); WriteLn;
  Write('CAS'); CAS(#200); CAS(K200); CAS(AC); CAS('A'); WriteLn;
  Write('CS'); CS(#200); CS(K200); CS('A'); WriteLn;
end.

(* Output:
AU Ansi UTF8 UTF8 UTF8 UTF8 UTF8 UTF8 UTF8 UTF8 UTF8 UTF8 UTF8 UTF8
A8 Ansi 1252 Ansi Ansi Ansi Ansi Ansi Ansi Ansi
U8 UTF8 1252 UTF8 UTF8 UTF8 UTF8
N2 1252 1251
AR Ansi Raw
SA Short Short Short Short Short Ansi Ansi Ansi
S20A S20 S20 Ansi
S20U S20 UTF8
S5A Ansi Ansi S5
S5S Short Short S5
SW string string
SAs Ansi Ansi Ansi string string string string string
CA AnsiChar AnsiChar AnsiChar AnsiChar AnsiChar Char Char Char Char Char
CAS Ansi Ansi Ansi Char
CS Char Char Char
*)
