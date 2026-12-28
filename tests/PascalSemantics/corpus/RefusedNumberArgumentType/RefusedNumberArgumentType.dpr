program RefusedNumberArgumentType;

{ Abs, Round and Trunc of a value they refuse, checked after their E2008 as dcc64 37.0 checks them (TO-DO-PAS "Native
  Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as
  dcc64", its probes): Abs's an Integer, Round's and Trunc's an Int64 all the same, so that an assignment of a Boolean
  or a Char is E2010, a condition E2012, a statement E2014 and a constant's value E2026, each more than 10 columns
  after the E2008; Sqr's in error, nothing more reported on it. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean; C: Char;

procedure AbsAssigned;
begin
  B := Abs('x')               ;
end;

procedure AbsCondition;
begin
  if Abs('x')                 then I := 1;
end;

procedure SqrAssigned;
begin
  B := Sqr('x')               ;
end;

procedure AbsStatement;
begin
  Abs('x')                    ;
end;

procedure AbsOfText;
begin
  B := Abs(S)                 ;
end;

procedure AbsOfBoolean;
begin
  C := Abs(B)                 ;
end;

procedure SqrCondition;
begin
  if Sqr('x')                 then I := 1;
end;

procedure RoundOfText;
begin
  B := Round(S)               ;
end;

procedure AbsInSum;
begin
  B := Abs('x') + 1           ;
end;

procedure TruncOfText;
begin
  B := Trunc(S)               ;
end;

procedure AbsConstant;
const
  K = Abs('a')                ;
begin
end;

procedure RoundOfChar;
begin
  C := Round('x')             ;
end;

begin
end.
