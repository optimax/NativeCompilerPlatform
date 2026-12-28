program ObjectSealedErrors;
{ What dcc64 37.0 refuses of object abstract and object sealed (TO-DO-PAS "Native Pascal: object abstract and object
  sealed"), on its lines and with its codes: a descendant of a sealed object type is E2353 at the token after its
  heritage, on the next line where that is, and a descendant of it E2353 too, naming its own ancestor; abstract; and
  sealed(TBase); without members and end E2029, as object; is. The descendants are bound with their ancestors' fields
  all the same. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBase = object
    B: Integer;
  end;

  TSealed = object sealed
    X: Integer;
  end;

  TDer = object(TSealed)
    Y: Integer;
  end;

  TDerDer = object(TDer) Z: Integer; end;

  TLine = object(
    TSealed)
    W: Integer;
  end;

  TShortAbstract = object abstract;
  TShortSealed = object sealed(TBase);

var
  D: TDerDer;
begin
  D.X := 1;
  D.Y := 2;
  D.Z := 3;
end.
