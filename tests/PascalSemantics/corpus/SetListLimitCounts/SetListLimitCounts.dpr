program SetListLimitCounts;

{ Set operations and set parameters beside bracketed lists of incompatible elements, written twice, so that dcc64 37.0
  stops at its 101st error (E2226): it takes + - * of a set and such a list as the set whose element type holds more
  values, of an integer type beside a constant list, and checks it where it goes (Es := Es + [J] two errors toward the
  limit, BS := Es + [J] of a set of Byte one, Es := Es + [ea] + [J] + [eb] three), a list whose checks stopped at an
  element in error as a set of its first element's type (B := E in [J, ea] two, B := E in [ea, J] one), and counts a list
  given to a set parameter once (TakeSet([J, ea]) two), its second errors left out within 10 columns (TO-DO-PAS "Native
  Pascal: Errors Counted Toward the Limit Beside a Set's Bracketed List, as dcc64"). Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (ea, eb, ec);
  TS = set of TE;

var
  I, J: Integer;
  S: string;
  C: Char;
  B: Boolean;
  D: Double;
  E: TE;
  Es: TS;
  P: Pointer;
  PC: PChar;
  A: TArray<Integer>;
  F: file;
  T: Text;
  Buf: array[0..9] of Byte;
  V: Variant;
  SS: ShortString;
  AStr: AnsiString;
  WS: WideString;
  PA: PAnsiChar;
  AC: AnsiChar;
  BS: set of Byte;
  CS: set of AnsiChar;

procedure TakeSet(X: TS);
begin
end;

begin
  I := Foo;
  Es := Es + [Foo];
  B := E in [Foo, ea];
  TakeSet([Foo, ea]);
  Es := Es + [J];
  Es := [J] + Es;
  Es := Es - [J];
  Es := Es * [J];
  Es := Es + [ea] + [J];
  B := E in [J, ea];
  Es := [ea, eb] + [J, ea];
  Es := Es + [J..ec];
  Es := Es + [C];
  Es := Es + [1];
  Es := Es + [S];
  Es := Es + [D];
  Es := [C] + Es;
  Es := Es + [J, J];
  Es := Es + [ea] + [J] + [eb];
  Es := Es - [ea] - [J];
  TakeSet([J, ea]);
  TakeSet([J..ec]);
  TakeSet(Es + [J]);
  TakeSet([ea] + [J]);
  BS := Es + ['a'];
  CS := Es + [J];
  B := E in [ea, J];
  TakeSet([ea, J]);
  BS := Es + [J];
  Es := Es + [B];
  Es := Es + ['a'];
  CS := Es + [C];
  Es := Es + CS;
  CS := Es + CS;
  Es := Es + [C, ea];
  Es := Es + [1, ea];
  Es := Es + [Foo];
  B := E in [Foo, ea];
  TakeSet([Foo, ea]);
  Es := Es + [J];
  Es := [J] + Es;
  Es := Es - [J];
  Es := Es * [J];
  Es := Es + [ea] + [J];
  B := E in [J, ea];
  Es := [ea, eb] + [J, ea];
  Es := Es + [J..ec];
  Es := Es + [C];
  Es := Es + [1];
  Es := Es + [S];
  Es := Es + [D];
  Es := [C] + Es;
  Es := Es + [J, J];
  Es := Es + [ea] + [J] + [eb];
  Es := Es - [ea] - [J];
  TakeSet([J, ea]);
  TakeSet([J..ec]);
  TakeSet(Es + [J]);
  TakeSet([ea] + [J]);
  BS := Es + ['a'];
  CS := Es + [J];
  B := E in [ea, J];
  TakeSet([ea, J]);
  BS := Es + [J];
  Es := Es + [B];
  Es := Es + ['a'];
  CS := Es + [C];
  Es := Es + CS;
  CS := Es + CS;
  Es := Es + [C, ea];
  Es := Es + [1, ea];
end.
