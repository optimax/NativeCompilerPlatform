program FieldInitializers;

{$APPTYPE CONSOLE}

// A field's initializer, which dcc64 37.0 refuses with "';' expected but '=' found" at its = (TO-DO-PAS "Native Pascal:
// A Helper's Field Left Undeclared and Field Initializers Refused, as dcc64", its probes): in a class, a record, its
// var section and its variant part, an old-style object type and a class var section, the initializer skipped up to the
// semicolon, the field declared; an identifier after the = the next field's name ("',' or ':' expected" at its
// semicolon); after a property ended at its accessor's dot, the name after the dot a field's, its initializer refused
// so. dcc64's lines. Written for these checks.

type
  TC = class
    X: Integer = 5;
    Y: Integer;
  end;
  TR = record
    X, W: Integer = 5;
  var
    Y: Integer =
      1 + 2;
  end;
  TV = record
    case Integer of
      0: (X: Integer = 5);
  end;
  TO1 = object
    X: Integer = 5
  end;
  TD = class
    class var X: Integer = 5;
    Y: Integer;
  end;
  TE = class
    X: Integer =
      Gone2;
    Y: Integer;
  end;
  TP = record
    A, B: Integer;
  end;
  TBase = class
  public
    class var CV: TP;
  end;
  T1 = class(TBase)
    property P: Integer read CV.A: Integer = 5;
  end;

var
  C: TC;
  R: TR;
  O: TO1;
begin
  C.X := 1;
  C.Y := 2;
  R.X := 1;
  R.Y := 2;
  O.X := 1;
  TD.X := 1;
end.
