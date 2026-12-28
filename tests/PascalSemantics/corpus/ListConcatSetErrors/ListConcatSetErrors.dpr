program ListConcatSetErrors;

{ Concat of bracketed lists alone given to other than a dynamic array, a set, as dcc64 37.0 takes it and refuses it
  (TO-DO-PAS "Native Pascal: Concat of Bracketed Lists Given to Other Than a Dynamic Array as a Set", its probes): given
  to a string, an Integer, a Variant, a Pointer and a string parameter E2010 naming 'Set', to an open array and an array
  of const E2192, to Writeln E2054, a set of AnsiChar's to a set of Byte E2010 'TByteSet' and 'Set'; one list alone and
  empty lists too; a list with a range E2008; lists of incompatible elements E2010 naming them; a join with - or * among
  them E2015; Length of such a Concat as of a set E2008, of one with a join with - E2015, an element's own error. Written
  for these checks. }

{$APPTYPE CONSOLE}

type
  TByteSet = set of Byte;

var
  S: string;
  BS: TByteSet;
  I: Integer;
  V: Variant;
  P: Pointer;

procedure TakeOpen(const X: array of Integer);
begin
end;

procedure TakeConst(const X: array of const);
begin
end;

procedure TakeStr(const X: string);
begin
end;

begin
  S := Concat([1], [2]);
  TakeOpen(Concat([1], [2]));
  I := Concat([1], [2]);
  V := Concat([1], [2]);
  TakeStr(Concat([1], [2]));
  TakeConst(Concat([1], [2]));
  Writeln(Concat([1], [2]));
  P := Concat([1], [2]);
  BS := Concat(['a'], ['b']);
  S := Concat([1]);
  S := Concat([]);
  S := Concat([], []);
  BS := Concat([1..3], [5]);
  BS := Concat(['a'], [1]);
  BS := Concat([1], ['a']);
  BS := Concat([1] - [2], [3]);
  BS := Concat([1] * [2], [3]);
  Writeln(Length(Concat([1], [2..3])));
  Writeln(Length(Concat([1] - [2], [3])));
  Writeln(Length(Concat([Missing], [3])));
end.
