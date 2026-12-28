program InsertDeleteRefusedType;

{ Insert's Dest and Delete's string of a type they do not take, a value that is no variable among them, read as dcc64
  37.0 reads them (TO-DO-PAS "Native Pascal: A System Routine's Extra Argument Inside Another's and a Call Ended at a
  Bracket, as dcc64", its probes): their E2008 alone, no E2197 after the call. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  K = 5;

var
  I, J: Integer; S: string; D: Double;

procedure DestNumber;
begin
  Insert(S
    ,
    5
    ,
    1
    )
    ;
  J := 'a';
end;

procedure DestCall;
begin
  Insert(S
    ,
    Length(S)
    ,
    1
    )
    ;
  J := 'a';
end;

procedure DestConstant;
begin
  Insert(S
    ,
    K
    ,
    1
    )
    ;
  J := 'a';
end;

procedure DestDouble;
begin
  Insert(S
    ,
    D
    ,
    1
    )
    ;
  J := 'a';
end;

procedure DeleteNumber;
begin
  Delete(5
    ,
    1
    ,
    1
    )
    ;
  J := 'a';
end;

procedure DeleteCall;
begin
  Delete(Length(S)
    ,
    1
    ,
    1
    )
    ;
  J := 'a';
end;

begin
  DestNumber; DestCall; DestConstant; DestDouble; DeleteNumber; DeleteCall;
  J := 'z';
end.
