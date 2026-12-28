program ExtraArgumentCheckedAround;

{ A name after the comma before a System routine's argument beyond its last, where the call is an argument of a System
  routine or an overloaded routine whose arguments end there, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
  System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes): that routine's
  check of the arguments up to the call at the name, Pos's E2250 then its check against its first overload (shown after
  its W1058), StringOfChar's E2250, Inc's E2064, Length's E2008, before the "')' expected" there, which they leave out;
  none for Abs, Pos of three arguments and Copy of two; then the statement read from the name, E2014 at the parenthesis
  after it. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string;

procedure PosFirst;
begin
  I := Pos(Length(S
    ,
    I
    )
    ,
    S
    )
    ;
  J := 'a';
end;

procedure PosSecond;
begin
  I := Pos(S, Length(S
    ,
    I
    )
    )
    ;
  J := 'a';
end;

procedure PosThird;
begin
  I := Pos(S, S, Length(S
    ,
    I
    )
    )
    ;
  J := 'a';
end;

procedure StringOfCharFirst;
begin
  S := StringOfChar(Length(S
    ,
    I
    )
    ,
    2
    )
    ;
  J := 'a';
end;

procedure IncFirst;
begin
  Inc(Length(S
    ,
    I
    )
    )
    ;
  J := 'a';
end;

procedure LengthFirst;
begin
  I := Length(Length(S
    ,
    I
    )
    )
    ;
  J := 'a';
end;

procedure AbsFirst;
begin
  I := Abs(Length(S
    ,
    I
    )
    )
    ;
  J := 'a';
end;

procedure CopySecond;
begin
  S := Copy(S, Length(S
    ,
    I
    )
    ,
    2
    )
    ;
  J := 'a';
end;

procedure OneLine;
begin
  I := Pos(Length(S, I), S);
  J := 'a';
end;

begin
  PosFirst; PosSecond; PosThird; StringOfCharFirst; IncFirst; LengthFirst; AbsFirst; CopySecond; OneLine;
  J := 'z';
end.
