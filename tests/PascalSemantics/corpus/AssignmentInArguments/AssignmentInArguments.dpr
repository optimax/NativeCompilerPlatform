program AssignmentInArguments;

{$APPTYPE CONSOLE}

// A call whose arguments end at an assignment's :=, its parenthesis missing, as dcc64 37.0 reads it (TO-DO-PAS "Native
// Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes): the call checked there
// (E2035 where its arguments are too few, an argument's E2010), else "')' expected"; after an ordinary routine's call,
// the statement's or an assignment's value's, E2015 at the token after the :=, the statement read from there bound only
// where it is an assignment; after a System routine's (Delete, SetLength, Insert, Abs) E2066 there; each left out within
// 10 columns of the error at the :=, the routine's statements after a ) skipped. A System routine given too few arguments
// takes the := as a comma (AssignmentTakenAsComma). dcc64's lines. Written for these checks.

var
  J: Integer;
  S: string;

procedure Take1(A: Integer); begin end;
procedure Take2(A, B: Integer); begin end;
procedure Take3(A, B, C: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;

procedure Q101; begin
  Take3(1, J := 'x', 2);
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  Take2(1, J := 'x');
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  Take3(1,
    J := 'x', 2);
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  Delete(S, 1, J := 1);
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  SetLength(S, J := 'x');
  J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  Take1(J :=          'x');
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  Delete(S, 1, J :=          1);
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;
procedure Q801; begin
  Take3(1, J :=           'x', 2);
  J := 'a';
end;
procedure Q802; begin
  J := 'b';
end;
procedure Q901; begin
  J := Abs(J :=          'x');
  J := 'a';
end;
procedure Q902; begin
  J := 'b';
end;
procedure R101; begin
  J := Two(1, J :=          'x');
  J := 'a';
end;
procedure R102; begin
  J := 'b';
end;

begin
end.
