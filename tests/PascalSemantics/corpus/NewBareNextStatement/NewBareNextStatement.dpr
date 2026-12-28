program NewBareNextStatement;

{ New named without its parentheses, then a statement that starts with a name or @, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: E2467 for New Followed by a Non-Pointer Value, as dcc64",
  its probes): "'(' expected" at the semicolon, then E2467 at the statement's first token, a name of a value of any
  type (a pointer's too), of no declaration or of a routine, or @; the statement then read as one, its errors after it
  reported by the rule for errors close together (an undeclared name's E2003 at E2467's place left out, an
  assignment's E2010 more than 10 columns after it given). Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record X: Integer; end;
  PR = ^TR;

var
  I: Integer; S: string; P: PInteger; Q: Pointer; R: TR; PP: PR; O: TObject;

procedure OfInteger; begin New;
  I       := 1;I:='a'; end;
procedure OfValue; begin New;
  I       ;I:='a'; end;
procedure OfPointer; begin New;
  P := nil; end;
procedure OfRecordPointer; begin New;
  PP := nil; end;
procedure OfField; begin New;
  R.X := 1; end;
procedure OfUndeclared; begin New;
  Lost       := 1;I:='a'; end;
procedure OfCall; begin New;
  WriteLn(1)       ;I:='a'; end;
procedure OfAddress; begin New;
  @I       ;I:='a'; end;
procedure OfAssignment; begin New;
  I := 'b'           ;I:='a'; end;
procedure OnLines; begin New;
  I := 1;
  I := 'a'; end;

begin
  OfInteger; OfValue; OfPointer; OfRecordPointer; OfField; OfUndeclared;
  OfCall; OfAddress; OfAssignment; OnLines;
end.
