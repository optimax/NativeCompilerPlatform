program StrTextRefusedTwice;

{ Str's string variable of a type it does not take, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A System
  Routine's Extra Argument Inside Another's and a Call Ended at a Bracket, as dcc64", its probes): E2008 at the token
  after it, and again at the token after the call, where dcc64 checks it once it has read the call, which its rule for
  errors close together leaves out on the line of the first. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record X: Integer; end;

var
  I, J: Integer; D: Double; B: Boolean; R: TR; P: Pointer;

procedure StrInteger;
begin
  Str(1
    ,
    I
    )
    ;
  J := 'a';
end;

procedure StrDouble;
begin
  Str(1
    ,
    D
    )
    ;
  J := 'a';
end;

procedure StrBoolean;
begin
  Str(1
    ,
    B
    )
    ;
  J := 'a';
end;

procedure StrRecord;
begin
  Str(1
    ,
    R
    )
    ;
  J := 'a';
end;

procedure StrNumber;
begin
  Str(1
    ,
    5
    )
    ;
  J := 'a';
end;

procedure StrPointer;
begin
  Str(1
    ,
    P
    )
    ;
  J := 'a';
end;

procedure StrOneLine;
begin
  Str(1, I);
  J := 'a';
end;

begin
  StrInteger; StrDouble; StrBoolean; StrRecord; StrNumber; StrPointer; StrOneLine;
  J := 'z';
end.
