program ExtraArgumentNextArgument;

{ A name after the comma before a System routine's argument beyond its last, where the call is an argument of another
  System routine that wants more arguments than those up to it, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
  System Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes): the name that
  routine's next argument, its comma missing, E2035 at it after the errors of the arguments before it there, the
  arguments read on as any are and checked as they are read, then at the token after the routine's parenthesis "'END'
  expected", or at a semicolon the statements read on; a call on one line, its errors close together. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string;

procedure CopyFirst;
begin
  S := Copy(Length(S
    ,
    I
    )
    ,
    2
    )
    ;
  J := 'a';
end;

procedure CopyAlone;
begin
  S := Copy(Length(S
    ,
    I
    )
    )
    ;
  J := 'a';
end;

procedure CopyThenPlus;
begin
  S := Copy(Length(S
    ,
    I
    )
    + S
    ;
  J := 'b';
end;

procedure InsertFirst;
begin
  Insert(Length(S
    ,
    I
    )
    ,
    S
    ,
    1
    )
    ;
  J := 'a';
end;

procedure InsertSecond;
begin
  Insert(S, Length(S
    ,
    I
    )
    ,
    1
    )
    ;
  J := 'a';
end;

procedure InsertClosed;
begin
  Insert(Length(S
    ,
    I
    )
    ;
  J := 'c';
end;

procedure DeleteFirst;
begin
  Delete(Length(S
    ,
    I
    )
    ,
    1
    ,
    2
    )
    ;
  J := 'a';
end;

procedure DeleteSecond;
begin
  Delete(S, Length(S
    ,
    I
    )
    ,
    2
    )
    ;
  J := 'a';
end;

procedure SetLengthFirst;
begin
  SetLength(Length(S
    ,
    I
    )
    ,
    2
    )
    ;
  J := 'a';
end;

procedure FillCharFirst;
begin
  FillChar(Length(S
    ,
    I
    )
    ,
    1
    ,
    0
    )
    ;
  J := 'a';
end;

procedure ValFirst;
begin
  Val(Length(S
    ,
    I
    )
    ,
    I
    ,
    J
    )
    ;
  J := 'a';
end;

procedure StrFirst;
begin
  Str(Length(S
    ,
    I
    )
    ,
    S
    )
    ;
  J := 'a';
end;

procedure OneLine;
begin
  S := Copy(Length(S, I), 2);
  J := 'a';
end;

procedure OneLineInsert;
begin
  Insert(Length(S, I), S, 1);
  J := 'a';
end;

begin
  CopyFirst; CopyAlone; CopyThenPlus; InsertFirst; InsertSecond; InsertClosed; DeleteFirst; DeleteSecond;
  SetLengthFirst; FillCharFirst; ValFirst; StrFirst; OneLine; OneLineInsert;
  J := 'z';
end.
