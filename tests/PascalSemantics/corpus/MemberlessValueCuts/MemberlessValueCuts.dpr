program MemberlessValueCuts;

{$APPTYPE CONSOLE}

// X.Y and (X).Y of a value of a type without members (X: Integer, E2671) in a call's arguments and in a statement's
// header, and (TT).Y of a type's name in a call's arguments ("'(' expected but ')' found"), read on as dcc64 37.0 reads
// them: as after a name no scope declares there, the statements after it skipped.

type
  TT = Integer;

procedure Take(A, B, C: Integer); begin end;
procedure Take1(B: Integer); begin end;

procedure P1;
var
  X, J: Integer;
begin
  WriteLn((X).Y);
  J := 'a';
end;

procedure P2;
var
  J: Integer;
begin
  WriteLn((TT).Y);
  J := 'b';
end;

procedure P3;
var
  X, J: Integer;
begin
  Take(1, (X).Y, 2);
  J := 'c';
end;

procedure P4;
var
  J: Integer;
begin
  Take(1, (TT).Y, 2);
  J := 'd';
end;

procedure P5;
var
  X, J: Integer;
begin
  Take1(X.Y);
  J := 'e';
end;

procedure P6;
var
  X, J: Integer;
begin
  WriteLn(1, X.Y, 2);
  J := 'f';
end;

procedure P7;
var
  X, J: Integer;
begin
  if X.Y = 1 then
    J := 'g';
  J := 'h';
  if J = 0 then
    J := 'i';
  J := 'j';
end;

procedure P8;
var
  X, J: Integer;
begin
  while (X).Y = 1 do
    J := 'k';
  J := 'l';
end;

procedure P9;
var
  X, J: Integer;
begin
  case (X).Y of
    1: J := 'm';
  end;
  J := 'n';
end;

procedure P10;
var
  X, J: Integer;
begin
  for J := 1 to (X).Y do
    J := 'o';
  J := 'p';
end;

var
  K: Integer;

begin
  K := 'z';
end.
