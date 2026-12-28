program StrExtraArgumentStatements;
{ A System routine's argument beyond its last (Str(I, S, S), Length(S, 'abc')), which dcc64 37.0 reads as a statement
  after its "')' expected" at the comma before it and its E2066 at the argument (TO-DO-PAS "Native Pascal: W1057 and
  E2014 for a Three-Argument Str Over Lines, as dcc64"): Str's W1057 for its string variable on the argument's line;
  E2014 naming the argument's type at the token after it, a closing parenthesis or a comma, where it is a value, a
  string, a short string, a join, a string constant; "'END' expected" there after a function's call; each by dcc64's
  rule for errors close together, from the E2066 (1 then its parenthesis on one line, E2014 left out; a long name on the
  call's line, E2014 reported); nothing more read in the routine. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

function Half: Double;
begin
  Result := 0.5;
end;

procedure IntoString;
var
  I: Integer;
  S: string;
begin
  I := 1;
  Str(
    I
    ,
    S
    ,
    S
    )
    ;
  I := 'a';
end;

procedure IntoShortString;
var
  I: Integer;
  S: ShortString;
begin
  I := 1;
  Str(
    I
    ,
    S
    ,
    S
    )
    ;
end;

procedure OfConstant;
var
  I: Integer;
  S: string;
begin
  I := 1;
  Str(I,
    S,
    1);
end;

procedure OfJoin;
var
  I: Integer;
  S: string;
begin
  I := 1;
  Str(I,
    S,
    S + S
    );
end;

procedure OfCall;
var
  I: Integer;
  S: string;
begin
  I := 1;
  Str(I,
    S,
    Half
    );
end;

procedure OfFour;
var
  I: Integer;
  S: string;
begin
  I := 1;
  Str(I,
    S,
    S
    ,
    S);
end;

procedure OfLength;
var
  S: string;
begin
  S := 'a';
  Length(
    S
    ,
    'abc'
    )
    ;
end;

procedure OnOneLine;
var
  I: Integer;
  S: string;
  LongEnoughName: string;
begin
  I := 1;
  Str(I, S, LongEnoughName);
end;

var
  J: Integer;
begin
  J := 'a';
end.
