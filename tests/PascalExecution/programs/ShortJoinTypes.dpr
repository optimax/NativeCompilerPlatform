program ShortJoinTypes;

// A short join, + or Concat of short strings, AnsiChars, arrays of AnsiChar and constants within 254 characters, is a
// string[N] of no name of its own, N the characters it may hold, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: A
// Short Join Typed as an Anonymous string[N], as dcc64", its probes): its SizeOf N + 1 and its type information a short
// string's, where a generic's type parameter takes it (S5 + S5 a string[10], 11 bytes; AC + AC a string[2]; S250 + S3 a
// string[253]); a join beyond 254 characters an AnsiString; two short or AnsiChar constants an AnsiString, a short
// constant and a string constant a string. The join among overloads of a short string type, ShortString and string, as
// the short string type of its N. A type of no name of its own is printed '(no name)': its type information names it
// ':5' in dcc64, which numbers such types, 'string[10]' in npas. dcc64 37.0 prints the same, built with {$O-} and {$O+}.

{$APPTYPE CONSOLE}

uses System.TypInfo, System.SysUtils;

type
  TS5 = string[5];
  TS3 = string[3];
  TS250 = string[250];
  TAA = array[0..3] of AnsiChar;
  TT = class
    class function N<T>(const X: T): string; static;
    class function V<T>(const X: T): T; static;
  end;

class function TT.N<T>(const X: T): string;
var
  Info: PTypeInfo;
  Name: string;
begin
  Info := TypeInfo(T);
  Name := string(Info^.Name);
  if (Name <> '') and ((Name[1] = ':') or (Copy(Name, 1, 7) = 'string[')) then Name := '(no name)';
  Result := Name + ' kind=' + GetEnumName(TypeInfo(TTypeKind), Ord(Info^.Kind)) + ' size=' + IntToStr(SizeOf(T));
end;

class function TT.V<T>(const X: T): T;
begin
  Result := X;
end;

procedure P(const S: ShortString); overload; begin WriteLn('  P ShortString ', S); end;
procedure P(const S: string); overload; begin WriteLn('  P string ', S); end;
procedure Q(const S: TS5); overload; begin WriteLn('  Q TS5 ', S); end;
procedure Q(const S: string); overload; begin WriteLn('  Q string ', S); end;
procedure R(const S: TS5); overload; begin WriteLn('  R TS5 ', S); end;
procedure R(const S: ShortString); overload; begin WriteLn('  R ShortString ', S); end;
procedure O(S: OpenString); begin WriteLn('  O ', S, ' ', High(S)); end;
procedure H(const S: TS3); begin WriteLn('  H TS3 ', S, ' ', Length(S)); end;
procedure B(const S: AnsiString); overload; begin WriteLn('  B AnsiString ', S); end;
procedure B(const S: ShortString); overload; begin WriteLn('  B ShortString ', S); end;

const
  K = TS5('ab');
  KAC = AnsiChar('q');

var
  S5: TS5; S3: TS3; S250: TS250; SS: ShortString; AC: AnsiChar; AA: TAA;
  X: Variant;
  S: string;

begin
  S5 := 'abc'; S3 := 'de'; S250 := 'f'; SS := 'g'; AC := 'h'; AA := 'ij';
  WriteLn('Length(S5 + S5) ', Length(S5 + S5));
  WriteLn('S5 + S5 ', TT.N(S5 + S5));
  WriteLn('AC + AC ', TT.N(AC + AC));
  WriteLn('AA + ''x'' ', TT.N(AA + 'x'));
  WriteLn('S5 + ''xy'' ', TT.N(S5 + 'xy'));
  WriteLn('S5 + #200 ', TT.N(S5 + #200));
  WriteLn('AC + AA ', TT.N(AC + AA));
  WriteLn('S5 + S3 + S5 ', TT.N(S5 + S3 + S5));
  WriteLn('Concat(S5, S3) ', TT.N(Concat(S5, S3)));
  WriteLn('Concat(S5, AC, AA) ', TT.N(Concat(S5, AC, AA)));
  WriteLn('S250 + S3 ', TT.N(S250 + S3));
  WriteLn('S250 + S5 ', TT.N(S250 + S5));
  WriteLn('SS + ''x'' ', TT.N(SS + 'x'));
  WriteLn('S5 + K ', TT.N(S5 + K));
  WriteLn('K + K ', TT.N(K + K));
  WriteLn('K + KAC ', TT.N(K + KAC));
  WriteLn('K + ''xy'' ', TT.N(K + 'xy'));
  WriteLn('S5 ', TT.N(S5));
  WriteLn('SS ', TT.N(SS));
  WriteLn('V(S5 + S3) ', TT.N(TT.V(S5 + S3)));
  WriteLn('V: ', TT.V(S5 + S3), ' ', SizeOf(TT.V(S5 + S3)));
  P(S5 + S5);
  P(AC + AC);
  Q(S5 + S5);
  Q(S3 + 'x');
  Q(AC + AC);
  R(S5 + S5);
  O(S5 + S5);
  H(S5 + S5);
  B(S5 + S5);
  B(AC + AC);
  X := S5 + S5;
  WriteLn('Variant ', X);
  S := S5 + S3;
  WriteLn('string ', S);
  S3 := S5 + S5;
  WriteLn('S3 ', S3);
end.

(* Output:
Length(S5 + S5) 6
S5 + S5 (no name) kind=tkString size=11
AC + AC (no name) kind=tkString size=3
AA + 'x' (no name) kind=tkString size=6
S5 + 'xy' (no name) kind=tkString size=8
S5 + #200 (no name) kind=tkString size=7
AC + AA (no name) kind=tkString size=6
S5 + S3 + S5 (no name) kind=tkString size=14
Concat(S5, S3) (no name) kind=tkString size=9
Concat(S5, AC, AA) (no name) kind=tkString size=11
S250 + S3 (no name) kind=tkString size=254
S250 + S5 AnsiString kind=tkLString size=8
SS + 'x' AnsiString kind=tkLString size=8
S5 + K (no name) kind=tkString size=11
K + K AnsiString kind=tkLString size=8
K + KAC AnsiString kind=tkLString size=8
K + 'xy' string kind=tkUString size=8
S5 TS5 kind=tkString size=6
SS ShortString kind=tkString size=256
V(S5 + S3) (no name) kind=tkString size=9
V: abcde 9
  P ShortString abcabc
  P ShortString hh
  Q string abcabc
  Q TS5 dex
  Q TS5 hh
  R ShortString abcabc
  O abcabc 255
  H TS3 abc 3
  B ShortString abcabc
  B ShortString hh
Variant abcabc
string abcde
S3 abc
*)
