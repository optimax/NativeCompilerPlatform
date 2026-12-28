program CutOperatorFarAlong;

{$APPTYPE CONSOLE}

// A cut's name far along the line before an operator or a colon, as dcc64 37.0 reads it: the statement read on
// from the name (E2014 'Integer' at the closing parenthesis, "'END' expected" there for a string's sum), a colon
// or = after it "':=' expected", the statements after them skipped, after a semicolon bound.

procedure P1;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            + 1);
  J := 'a';
end;

procedure P2;
var
  X, J: Integer;
begin
  WriteLn(1, X.                  Y            :3);
  J := 'b';
end;

procedure P3;
var
  X, J: Integer;
begin
  WriteLn((X).                  Y            + 1);
  J := 'c';
end;

procedure P4;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            * 2;
  J := 'd';
end;

procedure P5;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            = 2);
  J := 'e';
end;

procedure P6;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            + 'a');
  J := 'f';
end;

procedure P7;
var
  X, J: Integer;
begin
  WriteLn(X.                  Y            : 3);
  J := 'g';
end;

var
  K: Integer;

begin
  K := 'z';
end.
