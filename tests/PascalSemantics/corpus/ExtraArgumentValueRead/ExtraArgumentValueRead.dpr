program ExtraArgumentValueRead;

{ A System routine's argument beyond its last, after its "')' expected" at the comma before it, read on as dcc64 37.0 reads
  it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): a literal or a
  parenthesis after the comma, after its E2066, the operand after an operator missing, the value going on with its type to
  the token that ends it: an assignment's value given to its target there, E2010 where the target's type does not take it,
  else "'END' expected"; a statement's call's argument the call's last, "'END' expected" at a parenthesis or a comma after
  it. A name after the comma starts a statement (E2014, "'END' expected" after a call), in another call's arguments after
  "',' or ')' expected" in place of the E2066; an assignment there given its value (E2010, else "'END' expected"). Each
  by dcc64's rule for errors close together; the rest of the routine skipped. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;

function F: Integer; begin Result := 1; end;

procedure ValueConstant; begin I := Length(S,          1          ); I := 'a'; end;
procedure ValueNear; begin I := Length(S, 1          ); I := 'a'; end;
procedure ValueReal; begin I := Length(S,          1.5          ); I := 'a'; end;
procedure ValueText; begin I := Length(S,          'x'          ); I := 'a'; end;
procedure ValueCharacter; begin I := Length(S,          #65          ); I := 'a'; end;
procedure ValueNil; begin I := Length(S,          nil          ); I := 'a'; end;
procedure ValueParenthesized; begin I := Length(S,          (1)          ); I := 'a'; end;
procedure ValueSum; begin I := Length(S,          1 + 2          ); I := 'a'; end;
procedure ValueBeforeComma; begin I := Length(S,          1          , 2); I := 'a'; end;
procedure ValueOfCopy; begin S := Copy(S, 1, 2,          3          ); I := 'a'; end;
procedure TextOfCopy; begin S := Copy(S, 1, 2,          'x' + 'y'          ); I := 'a'; end;
procedure ValueToBoolean; begin B := Odd(I,          1          ); I := 'a'; end;
procedure ValueOfOrd; begin I := Ord('a',          1          ); I := 'a'; end;
procedure NameValue; begin I := Length(S,          I          ); I := 'a'; end;
procedure NameText; begin I := Length(S,          S          ); I := 'a'; end;
procedure NameCall; begin I := Length(S,          F          ); I := 'a'; end;
procedure Assigned2; begin I := Length(S,          I := 2          ); I := 'a'; end;
procedure AssignedText; begin I := Length(S,          I := 'x'          ); I := 'a'; end;
procedure StrAssigned; begin Str(I, S,          I := 'x'          ); I := 'a'; end;
procedure WriteConstant; begin WriteLn(Length(S,          1          )); I := 'a'; end;
procedure WriteText; begin WriteLn(Length(S,          'x'          )); I := 'a'; end;
procedure WriteBeforeComma; begin WriteLn(Length(S,          2          ), 3); I := 'a'; end;
procedure WriteSecond; begin WriteLn(1, Length(S,          2          )); I := 'a'; end;
procedure WriteName; begin WriteLn(Length(S,          I          )); I := 'a'; end;
procedure WriteNameNear; begin WriteLn(Length(S, I          )); I := 'a'; end;
procedure WriteCall; begin WriteLn(Length(S,          F          )); I := 'a'; end;

procedure ValueOnLines;
begin
  I := Length(S,
    1
    );
  I := 'a';
end;

begin
  ValueConstant; ValueNear; ValueReal; ValueText; ValueCharacter; ValueNil; ValueParenthesized; ValueSum; ValueBeforeComma;
  ValueOfCopy; TextOfCopy; ValueToBoolean; ValueOfOrd; NameValue; NameText; NameCall; Assigned2; AssignedText; StrAssigned;
  WriteConstant; WriteText; WriteBeforeComma; WriteSecond; WriteName; WriteNameNear; WriteCall; ValueOnLines;
  I := 'z';
end.
