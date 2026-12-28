program CutNameFarAlong;

{$APPTYPE CONSOLE}

// A cut in a call's arguments or a parenthesized expression whose name after the dot blanks put more than 10 columns
// from the error before it, as dcc64 37.0 reads it: the statement ends at that name, the call checked there (E2035);
// "'END' expected" at a closing parenthesis, a bracket or a comma after it, E2066 at a dot, the statements after them
// skipped; after a semicolon the statements bound; E2066 at a name or a word after it, the statement there read on; a :=
// after it its value bound, the assignment not checked; (TT).Y's "')' expected" at the name.

type
  TT = Integer;

procedure Take(A, B, C: Integer); begin end;
procedure Take1(B: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;

procedure P1;
var
  X, J: Integer;
begin
  WriteLn((X).                  Y              );
  J := 'a';
end;

procedure P2;
var
  J: Integer;
begin
  WriteLn((TT).                  Y              );
  J := 'b';
end;

procedure P3;
var
  X, J: Integer;
begin
  Take(1, (X).                  Y             , 2);
  J := 'c';
end;

procedure P4;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            ;
  J := 'd';
end;

procedure P5;
var
  X, J: Integer;
begin
  Take1(X.                  Y            );
  J := 'e';
end;

procedure P6;
var
  J: Integer;
begin
  Take(1, Lost.                  Y           , 2);
  J := 'f';
end;

procedure P7;
var
  X, J: Integer;
begin
  J := Two(1, (X).                  Y          );
  J := 'g';
end;

procedure P8;
var
  X, J: Integer;
begin
  J := Two(1, (X).                  Y;
  J := 'h';
end;

procedure P9;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            .Z);
  J := 'i';
end;

var
  K: Integer;

begin
  K := 'z';
end.
