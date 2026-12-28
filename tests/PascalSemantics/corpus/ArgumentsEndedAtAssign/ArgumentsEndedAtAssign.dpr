program ArgumentsEndedAtAssign;

{$APPTYPE CONSOLE}

// A call's arguments that end at a := after their last, their parenthesis missing, and a repeat whose until such a
// call's arguments end at, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List After
// an Error, Further, as dcc64", its probes): after WriteLn's "',' or ')' expected" at the :=, the next statement read from
// the token after it, E2066 there left out within 10 columns, an assignment there bound (WriteLn(1 := J := 'x';); after an
// ordinary routine's "')' expected" E2015 at that token, the statement read from there bound where it is an assignment
// (Take1(1 := J := 'x';); in a repeat, the statement after the until that WriteLn's arguments end at, which is skipped,
// no E2014 for the value read after it, the assignment after it bound, the repeat's until missing at its end. dcc64's
// lines. Written for these checks.

var
  J: Integer;
  B: Boolean;

procedure Take1(A: Integer); begin end;
procedure Take2(A, B: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;

procedure Q101; begin
  WriteLn(1 := J := 'x';
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  repeat WriteLn(1 until B; J := 'x';
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  WriteLn(1 :=          J := 'x';
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  Take1(1 := J := 'x';
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  Take2(1, J :=          'x';
  J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  WriteLn(1 :=          'x';
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  J := Two(1, 2 :=          'x';
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;
procedure Q801; begin
  repeat WriteLn(1 until B;          J := 'x';
  J := 'a';
end;
procedure Q802; begin
  J := 'b';
end;
procedure Q901; begin
  WriteLn(1 then           B   =   B           ;
  J := 'a';
end;
procedure Q902; begin
  J := 'b';
end;
procedure R101; begin
  repeat WriteLn(1 until B   =   B           ; J := 'x';
  J := 'a';
end;
procedure R102; begin
  J := 'b';
end;
procedure R201; begin
  repeat WriteLn(1 until B; until B; J := 'x';
  J := 'a';
end;
procedure R202; begin
  J := 'b';
end;

begin
end.
