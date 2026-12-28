program ObjectTypeDeclarations;
{ Declarations of old-style object types that dcc64 37.0 refuses (TO-DO-PAS "Native Pascal: Object Type Declarations
  dcc64 Refuses"), on its lines and with its codes: object; and object(TBase); with neither members nor end, which
  declare nothing forward (E2029 at the semicolon, where it wants the end), the type complete there, so that a later
  declaration of its name is E2004; a record helper and a class helper for an object type (E2474, E2021, on the line of
  the token after the extended type); a class operator (E2123), then what follows as its reading goes on as a field's
  (TO-DO-PAS "Native Pascal: E2123 for a Class's class operator, as dcc64"): E2029 ',' or ':' expected but '(' found,
  ';' expected but ':' found and ',' or ':' expected but ';' found on its line, Type expected but 'END' found on the
  next, and E2037 Declaration of 'TOperators' differs at the operator's implementation, its Result a value of no type;
  type parameters (E2508). dcc64 also reports what follows from the type parameters, which npas does not: E2029
  Declaration expected but ';' found at the first field's semicolon and '.' expected but ';' found at the type's end,
  its reading ending the program there. A use of object(TBase); as a variable's type is E2086 in dcc64, not in npas.
  Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = object
    B: Integer;
  end;

  TForward = object;
  TForward = object
    X: Integer;
  end;

  TShort = object(TBase);

  TRecordHelper = record helper for TBase
    procedure M;
  end;

  TClassHelper = class helper for TBase
  end;

  TOperators = object
    X: Integer;
    class operator Add(A, B: TOperators): TOperators;
  end;

procedure TRecordHelper.M;
begin
end;

class operator TOperators.Add(A, B: TOperators): TOperators;
begin
  Result := A;
end;

type
  TGeneric<T> = object
    X: T;
  end;

begin
end.
