program UndeclaredNameCuts;
{ A statement after a name no scope declares, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: E2066, E2017 and E2014
  After a Name Reported Undeclared"). Its E2003 is reported once; then the name, its call, its index or it in parentheses
  is a value dcc64 cannot read a member of: a dot after it ends the statement, E2066 at the name after the dot, and a
  statement is read from that name on (Missing.Y := 1 is Missing, then Y := 1; L := Lost.Y + 1 is L := Lost, then Y + 1,
  E2014), its first name one no scope declares too, whose E2003 is left out; ^ after it is E2017. In an assignment, an
  expression statement and repeat's until condition; @Missing.Y is a Pointer. On the first use the flood control leaves
  E2066, E2017 and E2014 out where they are at most 10 columns after the E2003. Written for these checks. }

{$APPTYPE CONSOLE}

var
  B: Boolean;
  L: Integer;
  S: string;
  O: TObject;

procedure Pair(A, Z: Integer); begin end;

procedure Members;
begin
  L := Missing.Y;
  L := Missing.Y;
  Missing.Y := 1;
  Missing.Y;
  Missing.Y(1);
  L := Missing(1).Y;
  L := Missing[1].Y;
  L := (Missing).Y;
  L := Missing.Y.Z;
  L := Missing.Create;
  Missing := Missing.Y;
  L := Missing.Y;L := 'a';
  L := Missing.Y;L := 'ab';
  L := Missing[1];
  L := Missing(1);
  Missing;
  L := @Missing.Y;
end;

procedure Dereferences;
begin
  L := Gone^;
  L := Gone^;
  L := Gone[1]^;
  L := Gone(1)^;
  L := (Gone)^;
  Gone^ := 1;
  L := Gone^.F;
  L := Gone^ + 'abc';
  L := Gone^;L := 'ab';
end;

procedure FirstUses;
begin
  L := Away                .Y;
  L := Never                ^;
  Lost.F              + 1;
  L := Lost.F;
end;

procedure Statements;
begin
  S := Lost.Y + 1;
  S := 1 + Lost.Y;
  S := 1 + Lost.Y          + 2;
  L := Lost.Y and         True;
  L := Lost.Y = 1;
  L := -Lost.Y;
  L := Lost.Y           ^;
  L := Lost.Y[1] + 1;
  L := Lost.Y(1) + 1;
  L := Lost.Pair           ;
  L := (Lost).Y + 1;
  L := Lost
    .Y
    + 1
    ;
  L := 2 * Lost.Y * 3 + 4;
  L := Lost.Y              + 'abc'               + 1;
  L := Lost  .  Y;L := 'a';
  L := Lost.Y; L := 'abc';
end;

procedure Known;
begin
  Lost;
  Lost.Y.Z := 1;
  L := Y;
  L := Z;
  L := Q;
  O := TUnknownClassName.Create;
  O := TUnknownClassName.Create;
end;

procedure Untils;
begin
  Lost;
  repeat until Lost.Y;
  L := 'abc';
end;

begin
end.
