program ObjectOwnAncestor;
{ An old-style object type that names itself as its ancestor (TO-DO-PAS "Native Pascal: An Object Type Its Own
  Ancestor"), on dcc64 37.0's lines and with its codes: E2086 at the ancestor's name, on the heritage's line where it is
  split over two, in a packed and a sealed object type too (no E2353); the type is bound on, its fields and methods
  taken, as is a descendant of it (no error after these). Written for these checks. }

{$APPTYPE CONSOLE}

type
  TObj = object(TObj)
    X: Integer;
    procedure M;
  end;
  TObj2 = object(
    TObj2)
  end;
  TObj3 = packed object(TObj3) end;
  TObj4 = object sealed(TObj4) end;
  TDer = object(TObj)
    Y: Integer;
  end;

procedure TObj.M;
begin
  X := 1;
end;

var
  O: TObj;
  D: TDer;
begin
  O.X := 1;
  O.M;
  D.Y := 2;
  D.X := 3;
  D.M;
  WriteLn(SizeOf(TObj), ' ', SizeOf(TDer));
end.
