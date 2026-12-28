program DelegatedImplementations;

{ An interface delegated to a property of a class type, as dcc64 37.0 implements it (TO-DO-PAS "Native Pascal: Interfaces
  Delegated to a Property Compared for the Refusal of Methods Resolved Apart"): each of its methods is the class's own
  where it has one (its resolution clause for the interface, or the method of the name from the class up, an ancestor's
  too), else the delegate's; a method the class's other interfaces share is the same routine for each. Where they take
  different routines, each interface takes its own (ResolutionClausesApart). }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IBase = interface
    ['{7C1D7E30-1111-4222-8333-944455556661}']
    procedure Run;
  end;

  IA = interface(IBase)
    ['{7C1D7E30-1111-4222-8333-944455556662}']
    procedure A;
  end;

  IB = interface(IBase)
    ['{7C1D7E30-1111-4222-8333-944455556663}']
    procedure B;
  end;

  TBImpl = class(TAggregatedObject, IB)
    procedure Run;
    procedure B;
  end;

  { IA implemented by the class itself by name; IB delegated, its Run the class's. }
  TByName = class(TInterfacedObject, IA, IB)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    procedure Run;
    procedure A;
    property BImpl: TBImpl read FB implements IB;
  end;

  { The same, IB listed first. }
  TDelegatedFirst = class(TInterfacedObject, IB, IA)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    procedure Run;
    procedure A;
    property BImpl: TBImpl read FB implements IB;
  end;

  { Only IB, delegated, the class having a Run of its own. }
  TOnly = class(TInterfacedObject, IB)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    procedure Run;
    property BImpl: TBImpl read FB implements IB;
  end;

  { Only IB, delegated, the class resolving IB.Run to a method of its own. }
  TClause = class(TInterfacedObject, IB)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    procedure IB.Run = MyRun;
    procedure MyRun;
    property BImpl: TBImpl read FB implements IB;
  end;

  { Only IB, delegated, an ancestor having a Run. }
  TRunner = class(TInterfacedObject)
    procedure Run;
  end;

  TInherits = class(TRunner, IB)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    property BImpl: TBImpl read FB implements IB;
  end;

  { Only IB, delegated, the class without a Run: the delegate's. }
  TDelegateOnly = class(TInterfacedObject, IB)
  private
    FB: TBImpl;
  public
    constructor Create;
    destructor Destroy; override;
    property BImpl: TBImpl read FB implements IB;
  end;

procedure TBImpl.Run; begin WriteLn('TBImpl.Run'); end;
procedure TBImpl.B; begin WriteLn('TBImpl.B'); end;

constructor TByName.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TByName.Destroy; begin FB.Free; inherited; end;
procedure TByName.Run; begin WriteLn('TByName.Run'); end;
procedure TByName.A; begin WriteLn('TByName.A'); end;

constructor TDelegatedFirst.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TDelegatedFirst.Destroy; begin FB.Free; inherited; end;
procedure TDelegatedFirst.Run; begin WriteLn('TDelegatedFirst.Run'); end;
procedure TDelegatedFirst.A; begin WriteLn('TDelegatedFirst.A'); end;

constructor TOnly.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TOnly.Destroy; begin FB.Free; inherited; end;
procedure TOnly.Run; begin WriteLn('TOnly.Run'); end;

constructor TClause.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TClause.Destroy; begin FB.Free; inherited; end;
procedure TClause.MyRun; begin WriteLn('TClause.MyRun'); end;

procedure TRunner.Run; begin WriteLn('TRunner.Run'); end;

constructor TInherits.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TInherits.Destroy; begin FB.Free; inherited; end;

constructor TDelegateOnly.Create; begin inherited Create; FB := TBImpl.Create(Self); end;
destructor TDelegateOnly.Destroy; begin FB.Free; inherited; end;

procedure Both(const Name: string; const Obj: IInterface);
var
  A: IA;
  B: IB;
  Base: IBase;
begin
  WriteLn('-- ', Name);
  A := Obj as IA;
  A.Run;
  A.A;
  B := Obj as IB;
  B.Run;
  B.B;
  Base := A;
  Base.Run;
  Base := B;
  Base.Run;
end;

procedure Delegated(const Name: string; const B: IB);
var
  Base: IBase;
begin
  WriteLn('-- ', Name);
  B.Run;
  B.B;
  Base := B;
  Base.Run;
end;

begin
  Both('by name', TByName.Create);
  Both('delegated first', TDelegatedFirst.Create);
  Delegated('only', TOnly.Create);
  Delegated('clause', TClause.Create);
  Delegated('inherits', TInherits.Create);
  Delegated('delegate only', TDelegateOnly.Create);
end.

(* Output:
-- by name
TByName.Run
TByName.A
TByName.Run
TBImpl.B
TByName.Run
TByName.Run
-- delegated first
TDelegatedFirst.Run
TDelegatedFirst.A
TDelegatedFirst.Run
TBImpl.B
TDelegatedFirst.Run
TDelegatedFirst.Run
-- only
TOnly.Run
TBImpl.B
TOnly.Run
-- clause
TClause.MyRun
TBImpl.B
TClause.MyRun
-- inherits
TRunner.Run
TBImpl.B
TRunner.Run
-- delegate only
TBImpl.Run
TBImpl.B
TBImpl.Run
*)
