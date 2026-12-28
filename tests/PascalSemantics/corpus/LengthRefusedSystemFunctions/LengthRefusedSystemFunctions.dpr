program LengthRefusedSystemFunctions;

{ Length's call of an argument it refuses given to a System function of an ordinal or a number (TO-DO-PAS "Native
  Pascal: Length of an Argument in Error and Its Refused Call Elsewhere, as dcc64"): dcc64 37.0 reports E2008 at the token
  after it, of the real functions and UpCase E2250, then types the call as it types it of a name reported undeclared, so
  that assigned to a Boolean it is E2010 naming that type; Low's, High's, Swap's and Sqr's call is in error. Written for
  these checks; dcc64 37.0's lines. }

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
  B := Ord(Length(J)          );
end;

procedure T02;
begin
  B := Succ(Length(J)          );
end;

procedure T03;
begin
  B := Pred(Length(J)          );
end;

procedure T04;
begin
  B := Swap(Length(J)          );
end;

procedure T05;
begin
  B := Sqr(Length(J)          );
end;

procedure T06;
begin
  B := Abs(Length(J)          );
end;

procedure T07;
begin
  B := Round(Length(J)          );
end;

procedure T08;
begin
  B := Trunc(Length(J)          );
end;

procedure T09;
begin
  B := Sqrt(Length(J)          );
end;

procedure T10;
begin
  B := UpCase(Length(J)          );
end;

procedure T11;
begin
  B := Chr(Length(J)          );
end;

procedure T12;
begin
  I := Odd(Length(J)          );
end;

procedure T13;
begin
  B := Int(Length(J)          );
end;

procedure T14;
begin
  B := Hi(Length(J)          );
end;

procedure T15;
begin
  B := Lo(Length(J)          );
end;

procedure T16;
begin
  B := SizeOf(Length(J)          );
end;

procedure T17;
begin
  B := Ptr(Length(J)          );
end;

procedure T18;
begin
  B := Low(Length(J)          );
end;

procedure T19;
begin
  B := High(Length(J)          );
end;

procedure T20;
begin
  B := Sin(Length(J)          );
end;

begin
end.
