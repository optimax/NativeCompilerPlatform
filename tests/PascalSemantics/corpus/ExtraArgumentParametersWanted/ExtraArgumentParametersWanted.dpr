program ExtraArgumentParametersWanted;

{ A name after the comma before a System routine's argument beyond its last, where the call is an argument of a routine
  that takes more parameters than those up to it, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Is Left of
  an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes): E2035 at the name in place of the
  "')' expected" there, a parameter's default counted all the same, in an assignment's value, a statement's call and
  brackets; then the statement read from the name, its E2014 at the parenthesis after it. A routine given as many
  arguments up to the call as it takes, one overloaded with a routine of so many, one of one parameter, and Write, what
  their arguments want there. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; A: array[0..9] of Integer;

function G(X, Y: Integer): Integer;
begin
  Result := X + Y;
end;

function G2(X: Integer; Y: Integer = 0): Integer;
begin
  Result := X + Y;
end;

function K3(X, Y, Z: Integer): Integer;
begin
  Result := X + Y + Z;
end;

function H(X: Integer): Integer; overload;
begin
  Result := X;
end;

function H(X, Y: Integer): Integer; overload;
begin
  Result := X + Y;
end;

procedure P(X, Y: Integer);
begin
end;

procedure Q(X: Integer);
begin
end;

procedure TwoFirst;
begin
  I := G(Length(S,
    I
    )
    ,
    2
    )
    ;
  I := 'a';
end;

procedure DefaultSecond;
begin
  I := G2(Length(S,
    I
    )
    ,
    2
    )
    ;
  I := 'a';
end;

procedure StatementTwo;
begin
  P(Length(S,
    I
    )
    ,
    2
    )
    ;
  I := 'a';
end;

procedure ThreeSecond;
begin
  I := K3(1, Length(S,
    I
    )
    ,
    2
    )
    ;
  I := 'a';
end;

procedure TwoInIndex;
begin
  I := A[G(Length(S,
    I
    )
    ,
    2
    )
    ]
    ;
  I := 'a';
end;

procedure TwoSecond;
begin
  I := G(1, Length(S,
    I
    )
    )
    ;
  I := 'a';
end;

procedure Overloaded;
begin
  I := H(Length(S,
    I
    )
    ,
    2
    )
    ;
  I := 'a';
end;

procedure StatementOne;
begin
  Q(Length(S,
    I
    )
    )
    ;
  I := 'a';
end;

procedure WriteTwo;
begin
  WriteLn(Length(S,
    I
    )
    ,
    2
    )
    ;
  I := 'a';
end;

procedure OneLine;
begin
  I := G(Length(S, I), 2);
  I := 'a';
end;

begin
  TwoFirst; DefaultSecond; StatementTwo; ThreeSecond; TwoInIndex; TwoSecond; Overloaded; StatementOne; WriteTwo; OneLine;
  I := 'z';
end.
