program DeclaredAfterUndeclared;
{ A name declared after it was reported undeclared, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: E2004 for a Name
  Declared After It Was Reported Undeclared"): E2004 at the declaration, where the name was reported in the same routine's
  or unit's scope (a variable, a constant, a typed constant, a type, a class, a record, an alias, an enumeration's member,
  a routine; an inline variable and a for loop's variable after a use in their routine; a method's class); none where
  it was reported in another (a routine's body before a variable of the program, a routine's heading
  before its local, a nested routine before its enclosing routine's local, a record's field). A variable, a constant and
  an enumeration's member are declared all the same, their uses after checked as theirs; a type and a routine are not, a
  type's uses after E2007, a routine's calls silent, its body checked. Written for these checks. }

{$APPTYPE CONSOLE}

const
  K1 = LostVar;
var
  LostVar: Integer;

const
  K2 = LostAlias;
type
  LostAlias = Integer;

const
  K3 = LostClass;
type
  LostClass = class
  end;

const
  K4 = LostProc;
procedure LostProc(A: Integer);
begin
  A := 'abc';
end;

const
  K5 = LostConst;
const
  LostConst = 5;

const
  K6 = LostRec;
type
  LostRec = record
    F: Integer;
  end;

const
  K7 = LostEnum;
type
  TEn = (LostEnum, eB);

const
  K8 = LostTyped;
const
  LostTyped: Integer = 5;

const
  K9 = LostOwner;

procedure LostOwner.M;
begin
end;

var
  V2: LostAlias;
  V3: LostClass;
  V6: LostRec;
  S: string;

procedure UsedBefore;
var
  L: Integer;
begin
  L := LaterGlobal;
end;

var
  LaterGlobal: Integer;

procedure Outer;
const
  C = LostLocal;
var
  LostLocal: Integer;
begin
end;

procedure Heading(A: TLostHeading);
var
  TLostHeading: Integer;
begin
end;

procedure Enclosing;
var
  L: Integer;
  procedure Inner;
  begin
    L := LostInner;
  end;
var
  LostInner: Integer;
begin
end;

type
  TFields = record
    F: TLostField;
    TLostField: Integer;
  end;

procedure InlineNames;
var
  L: Integer;
begin
  L := LostX;
  var LostX: Integer := 1;
  L := LostX + 'abc';
  L := LostY;
  for var LostY := 1 to 2 do ;
end;

type
  KindAttribute = class(TCustomAttribute)
    constructor Create(A: TClass);
  end;
  [Kind(TSelf)]
  TSelf = class
  end;

constructor KindAttribute.Create(A: TClass); begin end;

begin
  LostVar := 'abc';
  LostProc('abc');
  S := LostConst;
  S := LostEnum;
  S := LostTyped;
  V3 := nil;
end.
