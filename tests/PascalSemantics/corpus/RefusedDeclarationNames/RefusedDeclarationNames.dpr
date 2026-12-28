program RefusedDeclarationNames;

{ A type or a routine declared after its name was reported undeclared (E2004), kept as dcc64 37.0 keeps it (TO-DO-PAS
  "Native Pascal: E2065 for a Class or Routine Not Declared After E2004"): a type of no name, whose methods' E2065 name it
  by its number (':1.M'), a record's methods E2433; a routine of no name ('.5'); both numbered together with the types
  of no name of their own, a class taking two numbers, an object type two, a record, an enumeration, an interface and a
  dynamic array one, a method's implementation refused one; a generic type is no name reported undeclared. Written for
  these checks. }

const
  K1 = LostClass;

type
  LostClass = class
    procedure M;
    function F(A: Integer): string;
  end;

procedure LostClass.M;
begin
end;

function LostClass.F(A: Integer): string;
begin
end;

const
  K2 = LostFwd;

procedure LostFwd(A: Integer); forward;

procedure LostFwd(A: Integer);
begin
end;

const
  K3 = LostGen;

type
  LostGen<T> = class
    procedure G;
  end;

procedure LostGen<T>.G;
begin
end;

const
  K4 = LostRec;

type
  LostRec = record
    procedure R;
  end;

const
  K5 = LostEnum;

type
  LostEnum = (ea, eb);

const
  K6 = LostObject;

type
  LostObject = object
    procedure M;
  end;

const
  K7 = LostIntf;

type
  LostIntf = interface
    procedure M;
  end;

const
  K8 = LostArray;

type
  LostArray = array of string;

const
  K9 = LostLater;

procedure LostLater; forward;

{ In a routine: its own numbers. }
procedure Outer;
const
  K = LostLocal;
type
  LostLocal = record
    X: Integer;
  end;
const
  K2 = LostNested;
procedure LostNested; forward;
begin
end;

begin
end.
