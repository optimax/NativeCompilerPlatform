program RoutineValueBlocks;

{ A procedure or a function where a constant's value is wanted after its missing =, as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: An Inline Declaration Where a Constant's Value Is Wanted After Its Missing =, as dcc64", its probes):
  an anonymous method, each begin after its block E2066, a block of its own whose statements are bound; a record's,
  a file's or a variant's typed constant ended before the word, which starts a routine's declaration after the
  section, its name after a semicolon on the next line, the heading's next error reported. Written for these checks;
  the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record A: Integer; end;
  TF = file of Integer;

const
  N
  procedure;
  begin
    Lost1 := 1;
  end
  begin
    Lost2 := 1;
  end
  begin
    Lost3 := 1;
  end;
  M = Lost4;
  X1: Variant
  procedure P1
  ;
  begin
  end
  ;
  Y1 = 1;

const
  X2: OleVariant procedure P2; begin end;
  Y2 = 2;

const
  X3: TF function F3: Integer; begin Result := 3; end;
  Y3 = 3;

const
  X4: TR procedure P4; begin end;
  Y4 = 4;

const
  X5: TR var V5: Integer;
  Y5 = 5;

const
  X6: Variant const K6 = 6;
  Y6 = 6;

const
  X7: Variant
  procedure
  ;
  Y7 = 7;

begin
  Lost5 := 1;
  WriteLn(Y1, Y2, Y3, Y4, V5, K6, Y6, Y7);
  P1;
  P2;
  WriteLn(F3);
  P4;
end.
