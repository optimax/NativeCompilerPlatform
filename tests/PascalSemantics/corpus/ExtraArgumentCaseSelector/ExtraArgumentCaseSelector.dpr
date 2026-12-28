program ExtraArgumentCaseSelector;

{ A System routine's argument beyond its last in a case's selector, read on as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: A System Routine's Extra Argument in an Expression, a for Bound or a case Selector, as dcc64", its probes):
  after the "')' expected" at the comma, an operand's E2066, the operand in the call's place, the selector, its labels
  checked against it (E2010 'Char' and 'Integer'), "'OF' expected" at the token after it, the case read on from its of;
  - after the comma the call's value going on; a name after the comma "'OF' expected" at it, then read as the first
  label: E2026 at the token after a variable, "',' or ':' expected" after a constant. Each by dcc64's rule for errors
  close together. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

const
  K = 1;

var
  I: Integer; S: string;

procedure CaseSelector;
begin
  case Length(S,
    1
    )
    of
    1: I := 'a';
  end;
  I := 'a';
end;

procedure CaseName;
begin
  case Length(S,
    I
    )
    of
    1: I := 'a';
  end;
  I := 'b';
end;

procedure CaseConstant;
begin
  case Length(S,
    K
    )
    of
    1: I := 'a';
  end;
  I := 'b';
end;

procedure CaseText;
begin
  case Length(S,
    'x'
    )
    of
    1: I := 'a';
  end;
  I := 'b';
end;

procedure CaseMinus;
begin
  case Length(S,
    -1
    )
    of
    1: I := 'a';
  end;
  I := 'b';
end;

procedure CaseOneLine; begin case Length(S,          1          ) of 1: I := 'a'; end; I := 'b'; end;
procedure CaseNear; begin case Length(S, 1) of 1: I := 'a'; end; I := 'b'; end;
procedure CaseConstantOneLine; begin case Length(S,          K          ) of 1: I := 'a'; end; I := 'b'; end;
procedure CaseNameOneLine; begin case Length(S,          I          ) of 1: I := 'a'; end; I := 'b'; end;

begin
  CaseSelector; CaseName; CaseConstant; CaseText; CaseMinus; CaseOneLine; CaseNear; CaseConstantOneLine; CaseNameOneLine;
  I := 'z';
end.
