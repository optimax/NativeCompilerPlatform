program ClassOfAsClass;

{$APPTYPE CONSOLE}

{ class of outside a type declaration's own type, as a variable's, a field's (a record's, a class's), a routine's
  variable's, an inline variable's or an array's element's type, a type declaration's array too, is read as dcc64 37.0
  reads it (TO-DO-PAS "Native Pascal: E2058 for a Class Reference as a Variable's Type", its probes), each error on
  dcc64's line: class starts a class of no name, E2058 at it, of is skipped, and the class's name is its first field's,
  its colon missing ("',' or ':' expected but ';' found"); the declarations after it are the class's members up to an end,
  so that a variable declared there is a field, undeclared after it (E2003). }

type
  TR = record
    CK: class of TObject;
    I: Integer;
  end;
    J: Integer;
  end;
  TArr = array of class of TObject;
    F: Integer;
  end;
  TC = class
    CK: class of TObject;
  end;
  end;

var
  CK: class of TObject;
  I: Integer;
  end;
  K: Integer;

procedure P;
var
  CK: class of TObject;
  L: Integer;
  end;
  M: Integer;
begin
  L := 1;
  M := 'a';
end;

procedure Q;
begin
  var CK: class of TObject;
  end;
end;

begin
  I := 1;
  K := 'a';
end.
