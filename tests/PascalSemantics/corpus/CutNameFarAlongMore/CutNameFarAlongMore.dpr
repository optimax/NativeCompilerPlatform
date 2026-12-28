program CutNameFarAlongMore;

{$APPTYPE CONSOLE}

// A cut in a call's arguments or a parenthesized expression whose name after the dot blanks put more than 10 columns
// from the error before it, as dcc64 37.0 reads it: the statement ends at that name, the call checked there (E2035);
// "'END' expected" at a closing parenthesis, a bracket or a comma after it, E2066 at a dot, the statements after them
// skipped; after a semicolon the statements bound; E2066 at a name or a word after it, the statement there read on; a :=
// after it its value bound, the assignment not checked; (TT).Y's "')' expected" at the name.

type
  TT = Integer;
  TC = class
    procedure M;
  end;

procedure Take(A, B, C: Integer); begin end;
procedure Take1(B: Integer); begin end;
function Two(A, B: Integer): Integer; begin Result := 0; end;

procedure P10;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            if X = 1 then J := 2;
  J := 'j';
end;

procedure P11;
var
  J: Integer;
begin
  Lost := 1;
  J := (Lost.                  Y            );
  J := 'k';
end;

procedure P12;
var
  J: Integer;
begin
  WriteLn((TT).                  Y;
  J := 'l';
end;

procedure P13;
var
  J: Integer;
begin
  Take(1, (TT).                  Y            , 2);
  J := 'm';
end;

procedure P14;
var
  J: Integer;
begin
  Lost := 1;
  WriteLn(Lost.                  Y            J := 1;
  J := 'n';
end;

procedure P15;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            ]);
  J := 'o';
end;

procedure P16;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            := Gone;
  J := 'p';
end;

procedure P17;
var
  X, J: Integer;
begin
  Take(1, X.                  Y            := 'q';
  J := 'r';
end;

procedure TC.M;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            );
  J := 's';
end;

var
  K, X: Integer;

begin
  WriteLn(X.                  Y            );
  K := 'y';
  K := 'z';
end.
