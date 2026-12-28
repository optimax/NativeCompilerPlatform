program SystemProcedureValuesWithoutParentheses;

{ System procedures that need arguments named without parentheses before an end without a semicolon, as values
  and before another statement (TO-DO-PAS "Native Pascal: System Procedures Named Without Their Parentheses"): dcc64 37.0's E2029 "'(' expected but 'END' found" alone (H2243
  after Initialize); as a value E2029 at the semicolon, a second at the end as for a statement, Initialize's and
  Finalize's value E2010 naming a procedure's, UniqueString E2250, Move E2010 naming it; Inc named alone before
  another statement E2029 alone. }

{$APPTYPE CONSOLE}

type
  TRec = record
    A: Integer;
  end;

var
  R: TRec;
  I: Integer;

procedure BareSetLength;
begin
  SetLength
end;

procedure BareNew;
begin
  New
end;

procedure BareInc;
begin
  Inc
end;

procedure BareInitialize;
begin
  Initialize
end;

procedure BareUniqueString;
begin
  UniqueString
end;

procedure ValueSetLength;
begin
  R := SetLength;
end;

procedure ValueInsert;
begin
  R := Insert;
end;

procedure ValueNew;
begin
  R := New;
end;

procedure ValueInc;
begin
  R := Inc;
end;

procedure ValueClose;
begin
  R := Close;
end;

procedure ValueInitialize;
begin
  R := Initialize;
end;

procedure ValueFinalize;
begin
  R := Finalize;
end;

procedure ValueUniqueString;
begin
  R := UniqueString;
end;

procedure ValueMove;
begin
  R := Move;
end;

procedure Followed;
begin
  Inc;
  I := 2;
  Writeln(I);
end;

begin
  I := 1;
  Writeln(I, R.A);
end.
