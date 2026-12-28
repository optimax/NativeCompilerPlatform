program PropertyIndexStringLengthMethods;

{$APPTYPE CONSOLE}

{ The members after a property's index parameter of string[N] (TO-DO-PAS "Native Pascal: What dcc64 Reads After a Broken
  Property Index List", its probes), each on dcc64 37.0's line: the property ended at its type's name, the type's name, its
  read and its reader's name read as fields' names, a routine declared after them their procedural type, a function's name
  its result type (E2023), a procedure's an unknown directive (E2070); the routine's parameter list "';' expected" at its
  parenthesis, left out within 10 columns, its parameters the type's fields (A.S no error), its closing parenthesis "'END'
  expected", then the result's name a field's (Integer; "',' or ':' expected", a directive after it another, the next
  routine their type). }

type
  TA = class
    property P[S: string[5]]: Integer read GetP;
    function GetP(S: ShortString; N: Integer): Integer;
  end;

  TB = class
    property P[S: string[5]]: Integer read GetP;
    procedure SetPropertyValue(S: Integer);
  end;

  TC = class
    property P[S: string[5]]: Integer read GetP;
    procedure Foo(S: Integer); virtual;
    procedure Bar(T: Integer);
  end;

  TD = class
    property P[S: string[5]]: Integer read GetP;
    function GetPropertyValue(S: ShortString): Integer;
  end;

  TE = class
    property P[S: string[5]]: Integer read GetP;
    function GetP(S: ShortString) : Integer; virtual;
  end;

var
  A: TA;

begin
  A := TA.Create;
  WriteLn(A.S);
end.
