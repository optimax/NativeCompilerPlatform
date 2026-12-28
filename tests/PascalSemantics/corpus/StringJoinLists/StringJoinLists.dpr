program StringJoinLists;

{$APPTYPE CONSOLE}

// A bracketed list given to an array of const or an open array of a long string type, overloads
// of the same name: dcc64 37.0's E2251 where neither is the better (TO-DO-PAS "Native Pascal:
// string.Join of a Bracketed List Ambiguous as dcc64").

uses
  System.SysUtils;

type
  TCyr = type AnsiString(1251);
  TW = type WideString;

var
  S, T: string;
  A: array of string;
  TA: TArray<string>;
  C: Char;
  AC: AnsiChar;
  SS: ShortString;
  AStr: AnsiString;
  Cy: TCyr;
  U8: UTF8String;
  RB: RawByteString;
  WS: WideString;
  P: PChar;
  I: Integer;

procedure PS(const V: array of const); overload; begin end;
procedure PS(const V: array of string); overload; begin end;
procedure PA(const V: array of const); overload; begin end;
procedure PA(const V: array of AnsiString); overload; begin end;
procedure PC(const V: array of const); overload; begin end;
procedure PC(const V: array of TCyr); overload; begin end;
procedure PU(const V: array of const); overload; begin end;
procedure PU(const V: array of UTF8String); overload; begin end;
procedure PW(const V: array of const); overload; begin end;
procedure PW(const V: array of TW); overload; begin end;

begin
  // SysUtils' string.Join of an array of const and of an array of string
  WriteLn(string.Join(',', ['a', 'b']));
  WriteLn(string.Join(',', ['a']));
  WriteLn(string.Join(',', []));
  WriteLn(string.Join(',', ['a', S]));
  WriteLn(string.Join(',', [C, C]));
  WriteLn(string.Join(',', ['abc', C]));
  WriteLn(string.Join(',', [WS]));
  WriteLn(string.Join(',', [P]));
  WriteLn(S.Join(',', ['a', 'b']));
  // Neither ambiguous: strings, a list of others, arrays, Join's other overload
  WriteLn(string.Join(',', ['ab', 'cd']));
  WriteLn(string.Join(',', [S, T]));
  WriteLn(string.Join(',', [S]));
  WriteLn(string.Join(',', [1, 2]));
  WriteLn(string.Join(',', ['a', 1]));
  WriteLn(string.Join(',', [AStr]));
  WriteLn(string.Join(',', [I, S]));
  WriteLn(string.Join(',', A));
  WriteLn(string.Join(',', TA));
  WriteLn(string.Join(',', ['a', 'b'], 0, 1));
  // A string open array of each text family
  PS(['a', 'b']);
  PS([]);
  PS([C]);
  PS([WS]);
  PS(['ab']);
  PS([RB]);
  PS([AStr, S]);
  PS([S, 'ab', WS]);
  PA([AC]);
  PA([SS]);
  PA([RB]);
  PA([Cy]);
  PA([U8]);
  PA([AStr]);
  PA([S]);
  PC([AStr]);
  PC([Cy]);
  PU(['ab']);
  PU([U8]);
  PU([AStr]);
  PW([WS]);
  PW([S]);
  PW([C]);
  PW([AStr]);
end.
