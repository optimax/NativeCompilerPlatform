program VariantOrdinalArguments;

{ A Variant given to a System routine that takes an ordinal or an integer, as dcc64 37.0 reports it (TO-DO-PAS "Native
  Pascal: E2008 for Ord of a Variant"): Ord, Succ and Pred of a Variant, an OleVariant, a type of its name, a function's
  result, a typecast and an operation's E2008, as Chr's, Odd's, Halt's, RunError's and the integer arguments' of
  SetLength, Copy, Inc, Delete and Insert; the errors after it on its line within 10 columns left out by the flood
  control, those before it and further on its line reported. }

{$APPTYPE CONSOLE}

type
  TV = Variant;
  TE = (eA, eB);

var
  V: Variant;
  OV: OleVariant;
  TT: TV;
  I: Integer;
  C: Char;
  B: Boolean;
  E: TE;
  S: string;

function F: Variant;
begin
  Result := 1;
end;

procedure Ordinals;
begin
  I := Ord(V);
  I := Ord(OV);
  I := Ord(TT);
  I := Ord(F);
  WriteLn(Ord(V));
  V := Succ(V);
  V := Pred(V);
  E := Succ(V);
  I := Ord(Succ(V));
  I := Ord(Variant(5));
  I := Ord(V + 1);
end;

procedure Integers;
begin
  C := Chr(V);
  B := Odd(V);
  Halt(V);
  RunError(V);
  SetLength(S, V);
  S := Copy(S, V, 1);
  Inc(I, V);
  Delete(S, V, 1);
  Insert('a', S, V);
end;

procedure AfterIt;
begin
  I := Ord(V) + Missing1;
  I := Missing2 + Ord(V);
  I := Ord(V) + Ord(Missing3);
  I :=
    Ord(V) +
    Missing4;
  if Ord(V) = 0 then I := Missing5;
end;

begin
end.
