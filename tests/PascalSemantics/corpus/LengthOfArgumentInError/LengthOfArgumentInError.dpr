program LengthOfArgumentInError;

{ Length's call of an argument in error (TO-DO-PAS "Native Pascal: Length of an Argument in Error and Its Refused Call
  Elsewhere, as dcc64"): dcc64 37.0 types it 'Length' after the argument's own error, as its call of an argument it
  refuses: J[1] of an Integer after its E2016, I + 'a' after its E2008, Slice(A, 2) after its E2193, which dcc64 reports
  where it has read the token after Slice's name, so that an E2010 within 10 columns of that is left out; then E2010 naming
  it where assigned, E2014 as a statement, E2054 written, E2008 of Abs, Ord and +, E2250 of IntToStr and Pos; in
  parentheses as a statement, and Low's and High's of it, as dcc64 reports them. Written for these checks; dcc64 37.0's
  lines. }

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
  I := Length(J[1]          )          ;
end;

procedure T02;
begin
  I := Length(I + 'a'          )          ;
end;

procedure T03;
begin
  I := Length(Slice(A, 2)          )          ;
end;

procedure T04;
begin
  S := Length(J[1]          )          ;
end;

procedure T05;
begin
  (Length(Foo)          )          ;
end;

procedure T06;
begin
  I := Low(Length(Foo)          )          ;
end;

procedure T07;
begin
  I := High(Length(Foo)          )          ;
end;

procedure T08;
begin
  S := IntToStr(Length(Length(S))          )          ;
end;

procedure T09;
begin
  I := Abs(Length(J[1])          )          ;
end;

procedure T10;
begin
  I := Ord(Length(I + 'a')          )          ;
end;

procedure T11;
begin
  WriteLn(Length(J[1])          )          ;
end;

procedure T12;
begin
  I := Length(J[1]) + 1          ;
end;

procedure T13;
begin
  Length(J[1]          )          ;
end;

procedure T14;
begin
  S := IntToStr(Length(J[1])          )          ;
end;

procedure T15;
begin
  I := Pos(S, S, Length(J[1])          )          ;
end;

procedure T16;
begin
  I := Length(Slice(          A, 2));
end;

procedure T17;
begin
  I := Length(          Slice(A, 2));
end;

procedure T18;
begin
  I := Length(Slice(A, 2));
end;

begin
end.
