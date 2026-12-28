program AssignmentTakenAsComma;

{$APPTYPE CONSOLE}

// A System routine given too few arguments, its parenthesis missing, where the statement after it is an assignment, as
// dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64",
// its probes): the semicolon taken as the comma before its next argument (E2035), the target the next argument, the
// := after it taken as a comma too while the arguments are still too few (a second E2035), the value the next one (E2008
// for a value of the wrong type), "')' expected" where they end at another token; a := inside the arguments taken as a
// comma alike (Delete(S, J := 'x', 2)); the errors of a System routine given more arguments than it takes before the
// "')' expected" at the comma before the first argument too many. dcc64's lines. Written for these checks.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;

procedure Q101; begin
  Delete(S;
  J :=              'x';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  Delete(S;
  J :=              1;
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  Delete(S,
  J :=              'x';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  Delete(S;
  J :=              1     ;
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  Delete(S;
  J :=              1           J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  Insert('a';
  S :=              'x';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  Insert('a';
  J :=              S;
end;
procedure Q702; begin
  J := 'b';
end;
procedure Q801; begin
  FillChar(B;
  J :=              'x';
end;
procedure Q802; begin
  J := 'b';
end;
procedure Q901; begin
  Delete(S;
  S :=              1;
end;
procedure Q902; begin
  J := 'b';
end;
procedure R101; begin
  Delete(S, J :=              'x', 2);
end;
procedure R102; begin
  J := 'b';
end;
procedure R201; begin
  Delete(S, J :=              1);
end;
procedure R202; begin
  J := 'b';
end;
procedure R301; begin
  Delete(S :=              'x');
end;
procedure R302; begin
  J := 'b';
end;

begin
end.
