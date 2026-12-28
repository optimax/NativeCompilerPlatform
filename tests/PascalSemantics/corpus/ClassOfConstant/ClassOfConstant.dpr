program ClassOfConstant;

{$APPTYPE CONSOLE}

{ class of as a typed constant's type is read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: class of as a Typed
  Constant's Type, ^class of, and an Anonymous Class Body to the Program's End, as dcc64", its probes), each error on
  dcc64's line: class starts a class of no name, E2058 at it, of is skipped, and the class's name is its first field's,
  its colon missing ("',' or ':' expected but '=' found"); a constant after it is a field too (its = the same error), a
  field one, up to an end, where the constant's = is missing ("'=' expected but ';' found"), so that those constants are
  undeclared after it (E2003). }

const
  CK: class of TObject = nil;
  N = 5;
  M: Integer;
  end;
  Y = 4;
  CL: class of TObject = nil; Z = 6;
  end;
  W = 7;

var
  I: Integer;

begin
  I := N;
  I := I + Y;
  I := I + M;
  I := I + Z;
  I := I + W;
  WriteLn(I);
end.
