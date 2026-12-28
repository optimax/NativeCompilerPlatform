program CallArgumentsEndedFar;

{$APPTYPE CONSOLE}

// A call whose arguments end at a token that is no comma or closing parenthesis, as dcc64 37.0 reads it: its errors at
// that token, an argument's (E2010, E2197) and the call's (E2035, E2034), leave out its "')' expected" there, the errors
// after it on the line given where they are more than 10 columns after it; at end, else or a name "')' expected".

type
  TC = class
    procedure M(A, B: Integer);
    function F(A: Integer): Integer;
  end;

procedure TC.M(A, B: Integer); begin end;
function TC.F(A: Integer): Integer; begin Result := A; end;
procedure Take1(B: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;
procedure VarP(var A: Integer); begin end;

var
  J: Integer;
  S: string;
  O: TC;

procedure Q1;
begin
  Take1(1 end;

procedure Q2;
begin
  J := Two(1 end;

procedure Q3;
begin
  if J = 0 then Take1(1 else J := 'a';
  J := 'b';
end;

procedure Q4;
begin
  J := Two(1 + 2 + 3 + 4 + 5 + 6 + 7;
  J := 'c';
  J := Two(1 + 2 + 3 + 4 + 5 + 6 + 7;      J := 'd';
  Take1(1 + 2 + 3 + 4 + 5 + 6 + 7 + 8;
  J := 'e';
  Take1(1 + 2 + 3 + 4 + 5 + 6 + 7 + 8;  J := 'f';
  Take1('x';
  J := 'g';
  Take1(1
  J := 'h';
  J := 'i';
  Two(S;
  J := 'j';
  O.M(1;
  J := 'k';
  J := O.F(1, 2;
  J := 'l';
  VarP(1;
  J := 'm';
  J := Two('a', 2;
  J := 'n';
  Take1(1 J := 'o';
  J := 'p';
end;

begin
  J := 'z';
end.
