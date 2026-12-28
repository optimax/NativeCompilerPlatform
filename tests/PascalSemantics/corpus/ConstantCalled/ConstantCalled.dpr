program ConstantCalled;

{ A true or a typed constant's name followed by parentheses in a statement, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A True Constant's Name Called in a Statement, E2066 as dcc64", its probes): E2066 at the parenthesis, an
  operand after the name, its operator missing, as after a literal; the operation of the name's type, E2014 where it
  is a statement; in a routine nothing calls too. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  K = 5;
  S = 'abc';
  T: Integer = 6;

var
  Z, I: Integer;

procedure Uncalled;
begin
  I := K(Z);
end;

begin
  WriteLn(K
    (
    Z
    )
    );
  I := K
    (
    Z
    )
    ;
  K
    (
    Z
    )
    ;
  I := S(1);
  I := T(1);
  I := K(Z) + 1;
  WriteLn(K(Lost1));
  WriteLn(5
    (
    Z
    )
    );
  5
    (
    Z
    )
    ;
end.
