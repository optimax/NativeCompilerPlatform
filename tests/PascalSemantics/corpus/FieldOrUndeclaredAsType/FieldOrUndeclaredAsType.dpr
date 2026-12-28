program FieldOrUndeclaredAsType;

{ A name reported undeclared before, and a field's name, where a type should be, as dcc64 37.0 reports them (TO-DO-PAS
  "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124,
  as dcc64", its probes): the undeclared name E2005 in a procedural type's parameters and result and as a pointer's
  target, as in a routine's heading, E2007 elsewhere; a field of the record or the class being declared, a class var's
  too, E2003, the name then undeclared (E2007 after, E2005 in a method's implementation's heading); a field of a type
  around a record type declared in it (a field's, an array's element's, a nested type's), E2124. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TFirst = record
    F: function: Gone;
  end;
  TProcedural = record
    F: function: Gone;
    P: procedure(X: Gone);
    Q: function(X: Integer): Gone of object;
    V: Gone;
    W: array of Gone;
    R: ^Gone;
  end;
  TFunction = function: Gone;
  TProcedure = procedure(A, B: Gone; C: Integer);
  TOwn = record
    N: Integer;
    K: N;
    L: N;
  end;
  TOwnClass = class
    N1: Integer;
    K: N1;
  end;
  TOwnMethod = record
    N2: Integer;
    procedure M(X: N2);
  end;
  TOwnClassVar = class
    class var C: Integer;
    D: C;
  end;
  TOwnProperty = record
    N3: Integer;
    property P: N3 read N3;
  end;
  TNested = record
    TBar: Integer;
    TFoo: record
      V: TBar;
      W: array of TBar;
      Q: ^TBar;
      R: function: TBar;
    end;
    TBaz: record
      case TBar of
        0: (Z: Integer);
    end;
    TDeeper: record
      Inner: record
        M: TBar;
      end;
    end;
    TArr: array of record
      M: TBar;
    end;
  end;
  TNestedClass = class
    N4: Integer;
    TFoo: record
      M: N4;
    end;
  type
    TIn = record
      M: N4;
    end;
  end;

var
  I: Integer;
  V1: Gone;
  V2: function: Gone;

function X1: Gone;
begin
end;

procedure X2(A: Gone);
begin
end;

procedure TOwnMethod.M(X: N2);
begin
end;

begin
  I := 'z';
end.
