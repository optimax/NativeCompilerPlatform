program ConstantCalledList;

{ A list of expressions in the parenthesis after a constant's name or a literal, its operator missing, as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: A True Constant's Name Called in a Statement, E2066 as dcc64", the probes of
  Winapi.Windows.ExtTextOut(DC, X, ...) where the run-time library's Winapi.Windows declares a constant of that name):
  E2066 at the parenthesis alone, each element bound (E2003, E2008 in it), the operation the first operand's, a
  constant's value the first operand's too (an array of C elements shows it). Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  K = 5;
  C = 7
    (
    1
    ,
    2
    )
    ;
  E = K
    (
    1
    )
    ;
  F = K
    (
    1
    ,
    2
    )
    ;
  T: Integer = K
    (
    1
    ,
    2
    )
    ;
  V: string = 'a'
    (
    1
    ,
    2
    )
    ;
  AC: array[1..C] of Byte = (1);
  AE: array[1..E] of Byte = (1);
  AF: array[1..F] of Byte = (1);

var
  Z, I: Integer;
  S: string;

begin
  K
    (
    Z
    ,
    I
    )
    ;
  I := K
    (
    Z
    ,
    I
    )
    ;
  if K
    (
    Z
    ,
    I
    )
    <= 0 then
    I := 1;
  K
    (
    Z
    ,
    nil
    ,
    Length(S)
    )
    ;
  5
    (
    Z
    ,
    I
    )
    ;
  WriteLn(K
    (
    Z
    ,
    I
    )
    );
  I := T
    (
    Z
    ,
    I
    )
    ;
  I := K
    (
    Z
    ,
    Lost
    )
    ;
  I := K
    (
    Z
    ,
    'a' + 1
    )
    ;
  I := K
    (
    Z
    ,
    I
    ,
    Z
    )
    + 1;
  I := 'x';
end.
