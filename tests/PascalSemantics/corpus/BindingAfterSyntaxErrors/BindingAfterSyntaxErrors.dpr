program BindingAfterSyntaxErrors;

{ The binding's errors after a syntax error in the same routine or block, as dcc64 37.0 reports them, binding as it
  parses (TO-DO-PAS "Native Pascal: Binding Errors After a Syntax Error in the Same Routine"): those of the statements
  the parser reads on to, in a nested block, a case's branch and a try's statements, of a nested routine's after its
  error and of the routine around it, of the routine's statements after an error among its local declarations (J of no
  type taking any value), warnings too, all in their order among the syntax errors; an anonymous method whose parameters
  have a syntax error is in error, no E2010 where it is given, its block bound; E2065 at the end, after all the others.
  }

{$APPTYPE CONSOLE}

type
  TRef = reference to procedure(S: Integer);

var
  I: Integer;
  B: Boolean;

procedure Fwd; forward;

procedure Statements;
begin
  I := (1 + ;
  I := Missing1;
  I := 'a';
  I := 1 2;
  I := Missing2;
  begin
    I := (1 + ;
    I := Missing3;
  end;
  case I of
    1: I := (1 + ;
    2: I := Missing4;
  end;
  try
    I := (1 + ;
    I := Missing5;
  except
    I := Missing6;
  end;
  if I = 1 then I := ;
  B := 1;
end;

procedure Outer;

  procedure Nested;
  begin
    I := (1 + ;
    I := Missing7;
  end;

begin
  I := Missing8;
end;

procedure Locals;
var
  J: ;
  K: TMissing9;
begin
  J := 1;
  I := Missing10;
  I := (1 + ;
  for I := 1 to 2 do ;
  I := 300000000000;
end;

procedure Anonymous;
var
  R: TRef;
begin
  R := procedure(S: string[5])
    begin
      I := Missing11;
    end;
  I := Missing12;
end;

begin
  I := (1 + ;
  I := Missing13;
end.
