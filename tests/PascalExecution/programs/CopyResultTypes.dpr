program CopyResultTypes;
{ Copy's result of each kind of argument, as dcc64 37.0 types it (TO-DO-PAS "Native Pascal: Copy's Result Type of Other
  Arguments", its probes), shown through overloads of each string type, a PChar and a Variant: a ShortString's a
  ShortString, a string's, an AnsiString's, a WideString's, a UTF8String's and a RawByteString's their own, a Char's, a
  PChar's, a Variant's and a literal's a string, an AnsiChar's and a PAnsiChar's an AnsiString, and through overloads of
  a ShortString and a string; and their values: a short string's copy assigned to a shorter one (a string[10]'s, of its
  type), a PAnsiChar's and an AnsiChar's to a string, a PChar's to an AnsiString, a Variant's text, in Writeln and
  Length. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TS10 = string[10];

procedure Show(const S: ShortString); overload;
begin
  Writeln('ShortString ', S);
end;

procedure Show(const S: AnsiString); overload;
begin
  Writeln('AnsiString ', S);
end;

procedure Show(const S: UnicodeString); overload;
begin
  Writeln('UnicodeString ', S);
end;

procedure Show(const S: WideString); overload;
begin
  Writeln('WideString ', S);
end;

procedure Show(const V: Variant); overload;
begin
  Writeln('Variant ', string(V));
end;

procedure Show(P: PChar); overload;
begin
  Writeln('PChar ', P);
end;

procedure Show(P: PAnsiChar); overload;
begin
  Writeln('PAnsiChar ', P);
end;

procedure Show(const S: UTF8String); overload;
begin
  Writeln('UTF8String ', S);
end;

procedure Show(const S: RawByteString); overload;
begin
  Writeln('RawByteString ', S);
end;

procedure Two(const S: ShortString); overload;
begin
  Writeln('Two ShortString ', S);
end;

procedure Two(const S: string); overload;
begin
  Writeln('Two string ', S);
end;

var
  SS: ShortString;
  S10: TS10;
  S: string;
  AS1: AnsiString;
  W: WideString;
  U8: UTF8String;
  RB: RawByteString;
  C: Char;
  AC: AnsiChar;
  PC: PChar;
  PA: PAnsiChar;
  V: Variant;

begin
  SS := 'short';
  S10 := 'ten';
  S := 'unicode';
  AS1 := 'ansi';
  W := 'wide';
  U8 := 'utf8';
  RB := 'raw';
  C := 'c';
  AC := 'a';
  PC := 'pchar';
  PA := 'pansichar';
  V := 'variant';
  Show(Copy(SS, 1, 3));
  Two(Copy(SS, 2, 2));
  Two(Copy(S, 1, 2));
  Show(Copy(S, 1, 3));
  Show(Copy(AS1, 1, 3));
  Show(Copy(W, 1, 3));
  Show(Copy(U8, 1, 3));
  Show(Copy(RB, 1, 3));
  Show(Copy(C, 1, 1));
  Show(Copy(AC, 1, 1));
  Show(Copy(PC, 1, 3));
  Show(Copy(PA, 1, 3));
  Show(Copy(V, 1, 3));
  Show(Copy('lit', 1, 2));
  Show(Copy(SS, 2));
  Show(Copy(PA, 2));
  SS := 'shortstring';
  S10 := Copy(SS, 1, 20);
  Writeln(S10, ' ', Length(S10));
  AC := 'q';
  PA := 'pansi';
  PC := 'pwide';
  V := 12345;
  S := Copy(AC, 1, 1);
  Writeln(S);
  S := Copy(PA, 2, 3);
  Writeln(S);
  AS1 := Copy(PC, 2, 3);
  Writeln(AS1);
  S := Copy(V, 2, 3);
  Writeln(S);
  SS := Copy(S10, 2, 3);
  Writeln(SS);
  Writeln(Copy(SS, 2, 1), Copy(S10, 1, 1), Copy(PA, 1, 2), Copy(AC, 1, 5), Copy(V, 1, 1));
  Writeln(Length(Copy(SS, 1, 200)), ' ', Length(Copy(PA, 0, 100)));
end.

(* Output:
ShortString sho
Two ShortString ho
Two string un
UnicodeString uni
AnsiString ans
WideString wid
UTF8String utf
RawByteString raw
UnicodeString c
AnsiString a
UnicodeString pch
AnsiString pan
UnicodeString var
UnicodeString li
ShortString hort
AnsiString ansichar
shortstrin 10
q
ans
wid
234
hor
ospaq1
3 5
*)
