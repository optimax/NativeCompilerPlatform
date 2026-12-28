program ReferenceImplementationErrors;

{ A class that lists a reference to type implements it by a method Invoke of the reference's signature (TO-DO-PAS "Native
  Pascal: A Class Implementing a Reference-to Type Given to It"), as dcc64 37.0 checks it at the class: E2291 naming the
  type's Invoke where no method of the class or an ancestor is one (none, one of another result); a method resolution
  clause for Invoke naming a method the class does not have, E2003 for that method at the class; one naming a method of
  the type other than Invoke, E2003 for that name. An ancestor's Invoke and a clause naming a method of the signature
  implement it. }

{$APPTYPE CONSOLE}

type
  TRI = reference to function: Integer;
  TRP = reference to procedure(N: Integer);

  TMissing = class(TInterfacedObject, TRI)
  end;

  TBadClause = class(TInterfacedObject, TRI)
    function TRI.Invoke = Nope;
  end;

  TBadName = class(TInterfacedObject, TRP)
    procedure TRP.Run = Go;
    procedure Invoke(N: Integer);
    procedure Go(N: Integer);
  end;

  TWrongResult = class(TInterfacedObject, TRI)
    function Invoke: string;
  end;

  TBase = class(TInterfacedObject)
    function Invoke: Integer;
  end;

  TInherited = class(TBase, TRI)
  end;

  TClause = class(TInterfacedObject, TRP)
    procedure TRP.Invoke = Go;
    procedure Go(N: Integer);
  end;

procedure TBadName.Invoke(N: Integer);
begin
end;

procedure TBadName.Go(N: Integer);
begin
end;

function TWrongResult.Invoke: string;
begin
  Result := '';
end;

function TBase.Invoke: Integer;
begin
  Result := 1;
end;

procedure TClause.Go(N: Integer);
begin
end;

begin
end.
