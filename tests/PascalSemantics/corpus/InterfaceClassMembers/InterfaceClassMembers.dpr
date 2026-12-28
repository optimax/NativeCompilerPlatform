program InterfaceClassMembers;
{ A class member of an interface or a dispinterface (class procedure, class function, class property, class var, class
  const, class constructor, class operator), which dcc64 37.0 does not read there (TO-DO-PAS "Native Pascal: An
  Interface's Class Members Refused, as dcc64"): "'END' expected but 'CLASS' found", then class and the tokens after it
  skipped up to procedure, function or property, which read on as the interface's member; up to a semicolon, where the
  interface ends not completely defined, E2086 at that semicolon at the section's end (left out on the line of the error
  before it) and in a class's heritage, its heritage's and its members' errors before; or up to a word that starts a
  declaration section or a routine, "';' expected" there, the interface's end missing, the section the program's. After
  either end the next end is the next block's, here a routine's read after it. A constructor's heading outside a type,
  its name not qualified, E2003 at the token after the name; a type of the incomplete interface's name, E2004 at the token
  after its keyword. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TCls = class
  end;

  IProc = interface
    procedure A;
    class
    procedure
    B
    ;
    procedure C;
  end;

  TProc = class(TInterfacedObject, IProc)
    procedure A;
    procedure C;
  end;

  IFunc = interface
    function F: Integer;
    class
    function
    G
    :
    Integer
    ;
  end;

  IProp = interface
    function GetP: Integer;
    class
    property
    P
    :
    Integer
    read
    GetP
    ;
  end;

  ITwice = interface
    procedure A;
    class
    class
    procedure
    B
    ;
  end;

  IAttr = interface
    procedure A;
    class
    [Weak]
    procedure
    B
    ;
  end;

  ISkip = interface
    function GetP: Integer;
    class
    X
    property
    P
    :
    Integer
    read
    GetP
    ;
  end;

  IDisp = dispinterface
    ['{11111111-2222-3333-4444-555555555555}']
    procedure A; dispid 1;
    class
    procedure
    B
    ;
  end;

  IDispNoGuid = dispinterface
    procedure A;
    class
    procedure
    B
    ;
  end;

  IOper = interface
    procedure A;
    class
    operator
    Add
    (
    L
    ,
    R
    :
    Integer
    )
    :
    Integer
    ;
procedure C1;
  end;

type
  IOperLine = interface
    procedure A;
    class operator Add(L, R: Integer): Integer;
procedure C2;
  end;

type
  IVar = interface
    procedure A;
    class
    var
    V1
    :
    Integer
    ;
procedure C3;
  end;

type
  IConst = interface
    procedure A;
    class
    const
    K1
    =
    1
    ;
procedure C4;
  end;

type
  ICtor = interface
    procedure A;
    class
    constructor
    Create
    ;
  end;

type
  IDtor = interface
    procedure A;
    class
    destructor
    Destroy
    ;
  end;

type
  IType = interface
    procedure A;
    class
    type
    T1
    =
    Integer
    ;
procedure C5;
  end;

type
  IFwd = interface
    procedure A;
    class
    X
    ;
  TFwd = class(TInterfacedObject, IFwd)
    procedure A;
  end;
  TAfterFwd = Integer;

  IEnd = interface
    procedure A;
    class
    end
    ;
  TAfterEnd = Integer;

  IHeritage = interface(IMissing)
    procedure A(X: TMissing);
    class
    X
    ;
  TAfterHeritage = Integer;

  IDispAncestor = dispinterface(IDispatch)
    procedure A; dispid 1;
    class
    X
    ;
  TAfterDisp = Integer;

  IAgain = interface
    procedure A;
    class
    X
    ;
  IAgain = interface
    procedure Z;
  end;
  TAgain = class(TInterfacedObject, IAgain)
    procedure A;
  end;

  ILine = interface
    procedure A;
    class X; TAfterLine = Integer;

  IConstParams = interface
    procedure A;
    class
    operator
    Subtract
    (
    const
    L
    ,
    R
    :
    TCls
    )
    :
    TCls
    ;
procedure C6;
  end;

procedure TProc.A;
begin
end;

procedure TProc.C;
begin
end;

procedure TFwd.A;
begin
end;

procedure TAgain.A;
begin
end;

begin
end.
