program MethodParametersAsDeclarations;
{ A method's implementation whose name its type does not declare, with parameters (TO-DO-PAS "Native Pascal: A class
  operator's const Read as a const Section, as dcc64"; what is left the Language Reference's section 16, item 283):
  E2003 for the name (an operator's at the token after it), "';' expected" at the parenthesis, as dcc64 37.0 reads it,
  the heading ending there, without parameters or result type, the tokens from it skipped up to its semicolon, or to a
  const or var among the parameters, which begins the routine's local declarations, the parameters then read as
  constants or variables (the corpus's ClassOperatorConstSection): after an untyped constant's missing = its semicolon
  skipped, begin "Expression expected"; after a typed one's, its semicolon "Expression expected". The body is bound as
  a procedure's of no parameters, without Result (E2003). Each by dcc64's rule for errors close together (the one-line
  heading's "';' expected" left out after E2003, and the value's E2003 after "'=' expected"). Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TBase = class
    V: Integer;
  end;

class operator TBase.Divide
  (
  const
  L8
  ,
  R8
  :
  TBase
  )
  :
  TBase
  ;
begin
  Result := L8;
end;

procedure TBase.Show
  (
  const
  L9
  :
  Integer
  ;
  const
  R9
  :
  Integer
  )
  ;
begin
end;

function TBase.Twice
  (
  const
  Value10
  :
  Integer
  =
  5
  )
  :
  Integer
  ;
begin
  Result := Value10;
end;

procedure TBase.Plain
  (
  A11
  ,
  B11
  :
  Integer
  )
  ;
begin
  A11 := 1;
end;

procedure TBase.Change
  (
  var
  X12
  :
  Integer
  )
  ;
begin
end;

procedure TBase.Line(const L13, R13: TBase);
begin
end;

class operator TBase.Negative(const Value14: Integer): TBase;
begin
end;

var
  J: Integer;
begin
  J := 'a';
end.
