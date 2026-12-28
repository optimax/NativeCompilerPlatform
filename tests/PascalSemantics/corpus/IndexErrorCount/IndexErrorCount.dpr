program IndexErrorCount;

{ An index's E2010 of a constant of a character, a Boolean or an enumeration type beyond the index type's bounds counts
  as two errors toward dcc64 37.0's limit of 100, a later dimension's too, one within the bounds as one (TO-DO-PAS
  "Native Pascal: Statement Words Read as Operands, a Skip Inside a repeat, and an Index's E2010 Counted Twice, as
  dcc64", its probes): twenty routines of A['x'] and twenty of M[1, 'x'] count 80, ten of A[True] 10, then J[EB] of an
  array[5..9] two each, E2226 "Compilation terminated; too many errors" in the sixth of them. Written for these checks;
  the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (EA, EB, EC);

var
  I: Integer; A: array[0..9] of Integer; M: array[0..9, 0..9] of Integer; J: array[5..9] of Integer;

procedure R1;
begin
  I := A['x'];
end;

procedure R2;
begin
  I := A['x'];
end;

procedure R3;
begin
  I := A['x'];
end;

procedure R4;
begin
  I := A['x'];
end;

procedure R5;
begin
  I := A['x'];
end;

procedure R6;
begin
  I := A['x'];
end;

procedure R7;
begin
  I := A['x'];
end;

procedure R8;
begin
  I := A['x'];
end;

procedure R9;
begin
  I := A['x'];
end;

procedure R10;
begin
  I := A['x'];
end;

procedure R11;
begin
  I := A['x'];
end;

procedure R12;
begin
  I := A['x'];
end;

procedure R13;
begin
  I := A['x'];
end;

procedure R14;
begin
  I := A['x'];
end;

procedure R15;
begin
  I := A['x'];
end;

procedure R16;
begin
  I := A['x'];
end;

procedure R17;
begin
  I := A['x'];
end;

procedure R18;
begin
  I := A['x'];
end;

procedure R19;
begin
  I := A['x'];
end;

procedure R20;
begin
  I := A['x'];
end;

procedure R21;
begin
  I := M[1, 'x'];
end;

procedure R22;
begin
  I := M[1, 'x'];
end;

procedure R23;
begin
  I := M[1, 'x'];
end;

procedure R24;
begin
  I := M[1, 'x'];
end;

procedure R25;
begin
  I := M[1, 'x'];
end;

procedure R26;
begin
  I := M[1, 'x'];
end;

procedure R27;
begin
  I := M[1, 'x'];
end;

procedure R28;
begin
  I := M[1, 'x'];
end;

procedure R29;
begin
  I := M[1, 'x'];
end;

procedure R30;
begin
  I := M[1, 'x'];
end;

procedure R31;
begin
  I := M[1, 'x'];
end;

procedure R32;
begin
  I := M[1, 'x'];
end;

procedure R33;
begin
  I := M[1, 'x'];
end;

procedure R34;
begin
  I := M[1, 'x'];
end;

procedure R35;
begin
  I := M[1, 'x'];
end;

procedure R36;
begin
  I := M[1, 'x'];
end;

procedure R37;
begin
  I := M[1, 'x'];
end;

procedure R38;
begin
  I := M[1, 'x'];
end;

procedure R39;
begin
  I := M[1, 'x'];
end;

procedure R40;
begin
  I := M[1, 'x'];
end;

procedure R41;
begin
  I := A[True];
end;

procedure R42;
begin
  I := A[True];
end;

procedure R43;
begin
  I := A[True];
end;

procedure R44;
begin
  I := A[True];
end;

procedure R45;
begin
  I := A[True];
end;

procedure R46;
begin
  I := A[True];
end;

procedure R47;
begin
  I := A[True];
end;

procedure R48;
begin
  I := A[True];
end;

procedure R49;
begin
  I := A[True];
end;

procedure R50;
begin
  I := A[True];
end;

procedure R51;
begin
  I := J[EB];
end;

procedure R52;
begin
  I := J[EB];
end;

procedure R53;
begin
  I := J[EB];
end;

procedure R54;
begin
  I := J[EB];
end;

procedure R55;
begin
  I := J[EB];
end;

procedure R56;
begin
  I := J[EB];
end;

procedure R57;
begin
  I := J[EB];
end;

procedure R58;
begin
  I := J[EB];
end;

procedure R59;
begin
  I := J[EB];
end;

procedure R60;
begin
  I := J[EB];
end;

begin
  I := 0;
end.
