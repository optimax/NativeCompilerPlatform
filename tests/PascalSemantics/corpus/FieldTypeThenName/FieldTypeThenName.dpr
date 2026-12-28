program FieldTypeThenName;

{$APPTYPE CONSOLE}

// A name after a field's or a variable's type, its semicolon missing, as dcc64 37.0 reports it (TO-DO-PAS "Native
// Pascal: What Section 16, Items 38 and 50 Still List After an Error, as dcc64", its probes): E1030 "Invalid compiler
// directive" at the name, after a hint directive too, the next name or the next field's name (a line without its
// semicolon) alike; before a directive or a colon the declaration read on; before a semicolon nothing more. dcc64's
// lines. Written for these checks.

type
  TR = record
    X: Integer Foo;
    Y: Integer;
  end;
  TS = record
    X: Integer Foo Bar;
    Y: Integer;
  end;
  TT = record
    X: Integer
    Y: Integer;
  end;
  TU = record
    X: Integer platform Foo;
    Y: Integer;
  end;
  TV = record
    X: Integer Foo deprecated;
    Y: Integer;
  end;
  TW = record
    X: Integer Foo: Byte;
    Y: Integer;
  end;

var
  A: Integer Foo;
  B: Integer
  C: Integer;
  D: Integer Foo Bar;
  K: Integer;

begin
  K := 'a';
end.
