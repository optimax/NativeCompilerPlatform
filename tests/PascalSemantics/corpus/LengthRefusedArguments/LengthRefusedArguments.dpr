program LengthRefusedArguments;

{ Length's call of an argument it refuses given to a routine's parameter and to Pos (TO-DO-PAS "Native Pascal: Length of
  an Argument in Error and Its Refused Call Elsewhere, as dcc64"): dcc64 37.0 types the call 'Length', which no parameter
  takes: E2010 naming the parameter's type and 'Length', E2197 to a var parameter, E2036 to an untyped const one, E2250
  among overloads, Pos's E2250 then its check against its first overload, W1058 and E2035 for the argument; each at the
  token after the argument, so that within 10 columns of the argument's own error it is left out. Written for these
  checks; dcc64 37.0's lines. }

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
  P(Length(J)          );
end;

procedure T02;
begin
  P(Length(J));
end;

procedure T03;
begin
  Q(Length(J)          );
end;

procedure T04;
begin
  PV(Length(J)          );
end;

procedure T05;
begin
  U(Length(J)          );
end;

procedure T06;
begin
  UV(Length(J)          );
end;

procedure T07;
begin
  PC(Length(J)          );
end;

procedure T08;
begin
  PD(Length(J)          );
end;

procedure T09;
begin
  PS(Length(J)          );
end;

procedure T10;
begin
  I := F(Length(J)          );
end;

procedure T11;
begin
  S := IntToStr(Length(J)          );
end;

procedure T12;
begin
  S := IntToStr(Length(J));
end;

procedure T13;
begin
  I := Pos(S, S, Length(J)          );
end;

procedure T14;
begin
  I := Pos(S, S, Length(Foo));
end;

procedure T15;
begin
  I := Pos(Length(J), S          );
end;

procedure T16;
begin
  I := Pos(S, Length(J)          );
end;

begin
end.
