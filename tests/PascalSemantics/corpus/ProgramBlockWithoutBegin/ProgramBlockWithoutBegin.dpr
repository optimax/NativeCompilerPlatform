program ProgramBlockWithoutBegin;

{$APPTYPE CONSOLE}

// A program whose block has no begin, its declarations ended at end., as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal:
// What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes): no error, a program of no
// statements; H2164 for a variable that no routine names, none for one a routine assigns; the text after end. W1011.
// dcc64's lines. Written for these checks.

var
  J: Integer;
  K: Integer;

procedure Q;
begin
  K := 1;
end;

end.
foo
