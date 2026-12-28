program AbstractSealed;
{ abstract and sealed both after class or object (TO-DO-PAS "Native Pascal: abstract sealed After class and object"), on
  dcc64 37.0's lines and with its codes: E2383 at the first modifier of the other word than the first's, in either
  order, before a heritage, in a packed class, with a word written again (once), and E2540 naming the type at the token
  after its end, or after its heritage in a short declaration, which dcc64's rule for errors close together leaves out
  10 columns after the E2383 on its line (TOneLine). The type is sealed, so that a descendant is E2353, and is used as
  any other: a variable of it, its constructor and fields. A word written twice (abstract abstract, sealed sealed) is
  taken. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TClass = class
    abstract
    sealed
    (TObject)
    X: Integer;
  end
  ;
  TShort = class abstract sealed(TObject);
  TThree = class abstract sealed abstract
  end;
  TReverse = class sealed abstract sealed
  end;
  TOneLine = class abstract sealed end;
  TPacked = packed class abstract sealed
  end;
  TTwice = class abstract abstract
  end;
  TSealedTwice = class sealed sealed
  end;

  TBase = object
    B: Integer;
  end;
  TObj = object
  abstract
  sealed
    Y: Integer;
  end
  ;
  TObjDer = object sealed abstract(TBase)
  end;

  TDerived = class(TClass)
  end;
  TObjDerived = object(TObj)
  end;

var
  C: TClass;
  O: TObj;
begin
  C := TClass.Create;
  C.X := 1;
  O.Y := 2;
  WriteLn(C.X, O.Y, SizeOf(TObjDer));
  C.Free;
end.
