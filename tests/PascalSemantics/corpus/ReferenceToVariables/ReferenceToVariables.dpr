program ReferenceToVariables;

{ reference to read as a type only as a type's declaration, as dcc64 37.0 reads it: a field's, a variable's or an
  element's type reference to procedure is the type reference, which nothing declares (E2003, E2007 once it has been
  reported), to skipped after it, and procedure the start of a routine whose name is missing before its semicolon, which
  is no routine where no identifier follows that semicolon, the declarations after it read as those around it. A
  record's nested type and a type's declaration take it. (TO-DO-PAS "Native Pascal: A Variable of an Unnamed reference
  to Type, E2003 as dcc64", its probes.) }

{$APPTYPE CONSOLE}

type
  TR = reference to procedure;
  TRec = record
  type
    TN = reference to function: Integer;
  var
    N: TN;
    F: reference to procedure;
  end;
  TC = class
    G: reference to procedure;
  end;
  TA = array of reference to procedure;

var
  R: reference to procedure;
procedure P;
var
  L: reference to procedure;
begin
end;

procedure Q;
var
  K: reference to procedure;
  procedure Inner; begin end;
begin
  Inner;
end;

var
  Last: reference to procedure;
begin
  P;
  Q;
end.
