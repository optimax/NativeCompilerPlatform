program LengthRefusedOperands;

{ Length's call of an argument it refuses beside an operator, as an index and as a for loop's bound (TO-DO-PAS "Native
  Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64"): dcc64 37.0 reports, at the token
  after the operator's right operand, E2008 of + and the comparisons, E2010 naming a long string and 'Length' beside one,
  E2015 of the other operators, on either side; an index's and a bound's E2010 naming 'Length'; each left out within 10
  columns of the argument's own error. Written for these checks; dcc64 37.0's lines. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  S: string;
  I, J: Integer;
  B: Boolean;
  D: Double;
  A: array[0..3] of Integer;

procedure P(X: Integer);
begin
end;

procedure Q(X: Integer); overload;
begin
end;

procedure Q(X: string); overload;
begin
end;

procedure PV(var X: Integer);
begin
end;

procedure U(const X);
begin
end;

procedure UV(var X);
begin
end;

procedure PC(const X: Integer);
begin
end;

procedure PD(X: Double);
begin
end;

procedure PS(X: string);
begin
end;

function F(X: Integer): Integer;
begin
  Result := X;
end;

procedure T01;
begin
  I := Length(J) + 1          ;
end;

procedure T02;
begin
  I := Length(J)          + 1;
end;

procedure T03;
begin
  I := Length(J) + 1;
end;

procedure T04;
begin
  I := Length(J) div 2          ;
end;

procedure T05;
begin
  I := Length(J) - 1          ;
end;

procedure T06;
begin
  I := Length(J) * 2          ;
end;

procedure T07;
begin
  I := Length(J) mod 2          ;
end;

procedure T08;
begin
  B := Length(J) < 1          ;
end;

procedure T09;
begin
  B := Length(J) <> 1          ;
end;

procedure T10;
begin
  I := Length(J) and 1          ;
end;

procedure T11;
begin
  I := Length(J) shl 1          ;
end;

procedure T12;
begin
  B := Length(J) in [1]          ;
end;

procedure T13;
begin
  I := 2 div Length(J)          ;
end;

procedure T14;
begin
  I := 2 * Length(J)          ;
end;

procedure T15;
begin
  B := 2 < Length(J)          ;
end;

procedure T16;
begin
  S := S + Length(J)          ;
end;

procedure T17;
begin
  S := Length(J) + S          ;
end;

procedure T18;
begin
  B := S = Length(J)          ;
end;

procedure T19;
begin
  S := 'a' + Length(J)          ;
end;

procedure T20;
begin
  D := D / Length(J)          ;
end;

procedure T21;
begin
  B := B or Length(J)          ;
end;

procedure T22;
begin
  I := Length(J) * Length(J)          ;
end;

procedure T23;
begin
  if Length(J) = 0          then          ;
end;

procedure T24;
begin
  while Length(J) > 0          do          ;
end;

procedure T25;
begin
  A[Length(J)          ] := 1          ;
end;

procedure T26;
begin
  A[Length(J)] := 1;
end;

procedure T27;
var
  K: Integer;
begin
  for K := Length(J)          to 2 do          ;
end;

procedure T28;
var
  K: Integer;
begin
  for K := 0 to Length(J)          do          ;
end;

begin
end.
