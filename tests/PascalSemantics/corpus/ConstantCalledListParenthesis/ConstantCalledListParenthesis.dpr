program ConstantCalledListParenthesis;

{ A parenthesis in the list after a constant's name or a literal, its operator missing, holds one expression, as dcc64
  37.0 reads it: "')' expected but ',' found" at a comma in it after the E2066, by its rule for errors close together,
  then the list read on to its parenthesis, a parenthesis after it E2014 for a statement, "'END' expected" for an
  assignment's value (TO-DO-PAS "Native Pascal: A try Where a Statement or an Argument Is Wanted, and Lists in a
  Constant's Call, as dcc64", its probes). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  K = 5;

var
  Z, I: Integer;

procedure P1;
begin
  K
    (
    (Z)
    ,
    (I
    ,
    Z
    )
    )
    ;
  I := 'a';
end;

procedure P2;
begin
  I := K
    (
    (Z)
    ,
    (I
    ,
    Z
    )
    )
    ;
  I := 'b';
end;

procedure P3;
begin
  5
    (
    (I
    ,
    Z
    )
    )
    ;
  I := 'c';
end;

procedure P4;
begin
  I := 5
    (
    (I
    ,
    Z
    )
    )
    ;
  I := 'd';
end;

procedure P5;
begin
  K((Z), (I, Z));
  I := 'e';
end;

procedure P6;
begin
  I := K((Z), (I, Z));
  I := 'f';
end;

procedure P7;
begin
  K((Z)          ,          (I          ,          Z)          )          ;
  I := 'g';
end;

procedure P8;
begin
  I := 'h';
end;

begin
end.
