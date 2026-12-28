program ReadIllegalTypesMore;

{ Read and ReadLn of more kinds of variable, as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: E2055 for Read and
  ReadLn of a Pointer or a Record, as dcc64", its probes): an open array of characters taken, of integers E2055; the
  call's parenthesis missing before a semicolon, E2055 alone, the statements after it read; a function's procedural
  variable E2064; a subrange and a Comp taken; over three lines each its own; a Boolean after a text file. Written for
  these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record A: Integer; end;
  TF = function: Integer;
  TSub = 1..10;

var
  I: Integer; P: Pointer; R: TR; FV: TF; SB: TSub; CO: Comp; F: Text; B: Boolean;

procedure OA1(var A: array of Char);
begin
  ReadLn(A);
end;

procedure OA2(var A: array of Integer);
begin
  ReadLn(A);
end;

procedure S1;
begin
  ReadLn(P;
  I := 'a';
end;

procedure S2;
begin
  Read(R;
  I := 'b';
end;

procedure S3;
begin
  ReadLn(FV);
end;

procedure S4;
begin
  ReadLn(SB);
  ReadLn(CO);
end;

procedure S5;
begin
  ReadLn(F, P;
  I := 'c';
end;

procedure S6;
begin
  ReadLn(I,
    P,
    R);
end;

procedure S7;
begin
  ReadLn(P,   I;
  I := 'd';
end;

procedure S8;
begin
  ReadLn(B);
  ReadLn(F, B);
end;

begin
  I := 0;
end.
