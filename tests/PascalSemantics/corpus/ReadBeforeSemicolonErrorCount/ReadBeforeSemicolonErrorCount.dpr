program ReadBeforeSemicolonErrorCount;

{ ReadLn(P; of a pointer counts two errors toward dcc64 37.0's limit of 100, its E2055 and the "',' or ')' expected" it
  leaves out (TO-DO-PAS "Native Pascal: E2055 for Read and ReadLn of a Pointer or a Record, as dcc64", its probes):
  E2226 "Compilation terminated; too many errors" in the 51st of the routines that hold one each. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; P: Pointer; B: Byte; FI: file of Integer;

procedure R1;
begin
  ReadLn(P;
  I := 1;
end;

procedure R2;
begin
  ReadLn(P;
  I := 1;
end;

procedure R3;
begin
  ReadLn(P;
  I := 1;
end;

procedure R4;
begin
  ReadLn(P;
  I := 1;
end;

procedure R5;
begin
  ReadLn(P;
  I := 1;
end;

procedure R6;
begin
  ReadLn(P;
  I := 1;
end;

procedure R7;
begin
  ReadLn(P;
  I := 1;
end;

procedure R8;
begin
  ReadLn(P;
  I := 1;
end;

procedure R9;
begin
  ReadLn(P;
  I := 1;
end;

procedure R10;
begin
  ReadLn(P;
  I := 1;
end;

procedure R11;
begin
  ReadLn(P;
  I := 1;
end;

procedure R12;
begin
  ReadLn(P;
  I := 1;
end;

procedure R13;
begin
  ReadLn(P;
  I := 1;
end;

procedure R14;
begin
  ReadLn(P;
  I := 1;
end;

procedure R15;
begin
  ReadLn(P;
  I := 1;
end;

procedure R16;
begin
  ReadLn(P;
  I := 1;
end;

procedure R17;
begin
  ReadLn(P;
  I := 1;
end;

procedure R18;
begin
  ReadLn(P;
  I := 1;
end;

procedure R19;
begin
  ReadLn(P;
  I := 1;
end;

procedure R20;
begin
  ReadLn(P;
  I := 1;
end;

procedure R21;
begin
  ReadLn(P;
  I := 1;
end;

procedure R22;
begin
  ReadLn(P;
  I := 1;
end;

procedure R23;
begin
  ReadLn(P;
  I := 1;
end;

procedure R24;
begin
  ReadLn(P;
  I := 1;
end;

procedure R25;
begin
  ReadLn(P;
  I := 1;
end;

procedure R26;
begin
  ReadLn(P;
  I := 1;
end;

procedure R27;
begin
  ReadLn(P;
  I := 1;
end;

procedure R28;
begin
  ReadLn(P;
  I := 1;
end;

procedure R29;
begin
  ReadLn(P;
  I := 1;
end;

procedure R30;
begin
  ReadLn(P;
  I := 1;
end;

procedure R31;
begin
  ReadLn(P;
  I := 1;
end;

procedure R32;
begin
  ReadLn(P;
  I := 1;
end;

procedure R33;
begin
  ReadLn(P;
  I := 1;
end;

procedure R34;
begin
  ReadLn(P;
  I := 1;
end;

procedure R35;
begin
  ReadLn(P;
  I := 1;
end;

procedure R36;
begin
  ReadLn(P;
  I := 1;
end;

procedure R37;
begin
  ReadLn(P;
  I := 1;
end;

procedure R38;
begin
  ReadLn(P;
  I := 1;
end;

procedure R39;
begin
  ReadLn(P;
  I := 1;
end;

procedure R40;
begin
  ReadLn(P;
  I := 1;
end;

procedure R41;
begin
  ReadLn(P;
  I := 1;
end;

procedure R42;
begin
  ReadLn(P;
  I := 1;
end;

procedure R43;
begin
  ReadLn(P;
  I := 1;
end;

procedure R44;
begin
  ReadLn(P;
  I := 1;
end;

procedure R45;
begin
  ReadLn(P;
  I := 1;
end;

procedure R46;
begin
  ReadLn(P;
  I := 1;
end;

procedure R47;
begin
  ReadLn(P;
  I := 1;
end;

procedure R48;
begin
  ReadLn(P;
  I := 1;
end;

procedure R49;
begin
  ReadLn(P;
  I := 1;
end;

procedure R50;
begin
  ReadLn(P;
  I := 1;
end;

procedure R51;
begin
  ReadLn(P;
  I := 1;
end;

procedure R52;
begin
  ReadLn(P;
  I := 1;
end;

procedure R53;
begin
  ReadLn(P;
  I := 1;
end;

procedure R54;
begin
  ReadLn(P;
  I := 1;
end;

procedure R55;
begin
  ReadLn(P;
  I := 1;
end;

procedure R56;
begin
  ReadLn(P;
  I := 1;
end;

procedure R57;
begin
  ReadLn(P;
  I := 1;
end;

procedure R58;
begin
  ReadLn(P;
  I := 1;
end;

procedure R59;
begin
  ReadLn(P;
  I := 1;
end;

procedure R60;
begin
  ReadLn(P;
  I := 1;
end;

procedure R61;
begin
  ReadLn(P;
  I := 1;
end;

procedure R62;
begin
  ReadLn(P;
  I := 1;
end;

procedure R63;
begin
  ReadLn(P;
  I := 1;
end;

procedure R64;
begin
  ReadLn(P;
  I := 1;
end;

procedure R65;
begin
  ReadLn(P;
  I := 1;
end;

procedure R66;
begin
  ReadLn(P;
  I := 1;
end;

procedure R67;
begin
  ReadLn(P;
  I := 1;
end;

procedure R68;
begin
  ReadLn(P;
  I := 1;
end;

procedure R69;
begin
  ReadLn(P;
  I := 1;
end;

procedure R70;
begin
  ReadLn(P;
  I := 1;
end;

procedure R71;
begin
  ReadLn(P;
  I := 1;
end;

procedure R72;
begin
  ReadLn(P;
  I := 1;
end;

procedure R73;
begin
  ReadLn(P;
  I := 1;
end;

procedure R74;
begin
  ReadLn(P;
  I := 1;
end;

procedure R75;
begin
  ReadLn(P;
  I := 1;
end;

procedure R76;
begin
  ReadLn(P;
  I := 1;
end;

procedure R77;
begin
  ReadLn(P;
  I := 1;
end;

procedure R78;
begin
  ReadLn(P;
  I := 1;
end;

procedure R79;
begin
  ReadLn(P;
  I := 1;
end;

procedure R80;
begin
  ReadLn(P;
  I := 1;
end;

procedure R81;
begin
  ReadLn(P;
  I := 1;
end;

procedure R82;
begin
  ReadLn(P;
  I := 1;
end;

procedure R83;
begin
  ReadLn(P;
  I := 1;
end;

procedure R84;
begin
  ReadLn(P;
  I := 1;
end;

procedure R85;
begin
  ReadLn(P;
  I := 1;
end;

procedure R86;
begin
  ReadLn(P;
  I := 1;
end;

procedure R87;
begin
  ReadLn(P;
  I := 1;
end;

procedure R88;
begin
  ReadLn(P;
  I := 1;
end;

procedure R89;
begin
  ReadLn(P;
  I := 1;
end;

procedure R90;
begin
  ReadLn(P;
  I := 1;
end;

procedure R91;
begin
  ReadLn(P;
  I := 1;
end;

procedure R92;
begin
  ReadLn(P;
  I := 1;
end;

procedure R93;
begin
  ReadLn(P;
  I := 1;
end;

procedure R94;
begin
  ReadLn(P;
  I := 1;
end;

procedure R95;
begin
  ReadLn(P;
  I := 1;
end;

procedure R96;
begin
  ReadLn(P;
  I := 1;
end;

procedure R97;
begin
  ReadLn(P;
  I := 1;
end;

procedure R98;
begin
  ReadLn(P;
  I := 1;
end;

procedure R99;
begin
  ReadLn(P;
  I := 1;
end;

procedure R100;
begin
  ReadLn(P;
  I := 1;
end;

procedure R101;
begin
  ReadLn(P;
  I := 1;
end;

procedure R102;
begin
  ReadLn(P;
  I := 1;
end;

procedure R103;
begin
  ReadLn(P;
  I := 1;
end;

procedure R104;
begin
  ReadLn(P;
  I := 1;
end;

procedure R105;
begin
  ReadLn(P;
  I := 1;
end;

procedure R106;
begin
  ReadLn(P;
  I := 1;
end;

procedure R107;
begin
  ReadLn(P;
  I := 1;
end;

procedure R108;
begin
  ReadLn(P;
  I := 1;
end;

procedure R109;
begin
  ReadLn(P;
  I := 1;
end;

procedure R110;
begin
  ReadLn(P;
  I := 1;
end;

begin
  I := 0;
end.
