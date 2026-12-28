program ObjectMethodDirectives;
{ An old-style object type's method declarations that dcc64 37.0 refuses (TO-DO-PAS "Native Pascal: Object Type
  Declarations dcc64 Refuses"), on its lines and with its codes. A directive it never takes in an object type's method
  (override, dynamic, varargs, assembler, far, near, local, external, forward) begins a field after the method in its
  reading (E2169 there), the directives before it the method's: so override declares again an ancestor's virtual method
  without virtual (E2037 before it), after virtual not. A virtual method of an ancestor declared again without virtual,
  as a static method with other parameters, with other parameters, another result, another kind (a destructor, a
  function), out for var, const for a value or another calling convention is E2037, at any depth below it; other
  parameters' names and default values, a static method made virtual and a static one with other parameters are taken.
  The index after virtual (virtual 5), which dcc64 takes, is an integer constant of 32 bits at most (E2010 naming another
  type, E2026 for no constant). A field follows each directive dcc64 reads as a field's name, which its reading takes
  for the rest of that field; where something else follows (a method, the type's end) dcc64 reports more errors of that
  reading (the type wanted at the next member or the end, a method after it taken for a procedural type), which npas
  does not. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TE = (eA, eB);

  TBase = object
    procedure V; virtual;
    procedure W; virtual;
    procedure Again; virtual;
    procedure Params(A: Integer); virtual;
    procedure Names(A: Integer); virtual;
    procedure Defaults(A: Integer = 1); virtual;
    function Res: Integer; virtual;
    procedure Kind; virtual;
    function Proc(A: Integer): Integer; virtual;
    procedure ByVar(var A: Integer); virtual;
    procedure ByValue(A: Integer); virtual;
    procedure Convention(A: Integer); virtual;
    procedure Static;
    procedure StaticParams;
    destructor Done; virtual;
  end;

  TDer = object(TBase)
    procedure V; override;
    X1: Integer;
    procedure W; virtual; override;
    X2: Integer;
  end;

  TMid = object(TBase)
  end;

  TLow = object(TMid)
    procedure Again;
    procedure Params(A, B: Integer);
    procedure Names(B: Integer); virtual;
    procedure Defaults(A: Integer = 2); virtual;
    function Res: Int64; virtual;
    destructor Kind; virtual;
    procedure Proc(A: Integer); virtual;
    procedure ByVar(out A: Integer); virtual;
    procedure ByValue(const A: Integer); virtual;
    procedure Convention(A: Integer); virtual; stdcall;
    procedure Static; virtual;
    procedure StaticParams(A: Integer);
    destructor Done;
  end;

  TDirectives = object
    procedure Dyn; dynamic;
    X1: Integer;
    procedure Args; varargs;
    X2: Integer;
    procedure AsmOne; assembler;
    X3: Integer;
    procedure FarOne; far;
    X4: Integer;
    procedure NearOne; near;
    X5: Integer;
    procedure LocalOne; local;
    X6: Integer;
    procedure Ext; external;
    X7: Integer;
    procedure Fwd; forward;
    X8: Integer;
    procedure Ovr; override;
    X9: Integer;
  end;

  TIndexes = object
    procedure I1; virtual 5;
    procedure I2; virtual -2147483648;
    procedure I3; virtual 3000000000;
    procedure I4; virtual Cardinal(5);
    procedure I5; virtual High(Integer);
    procedure I6; virtual $100000000;
    procedure I7; virtual Int64(5);
    procedure I8; virtual UInt64(5);
    procedure I9; virtual eB;
    procedure I10; virtual #5;
    procedure I11; virtual 'ab';
    procedure I12; virtual True;
    procedure I13; virtual nil;
  end;

var
  G: Integer;

type
  TNotConstant = object
    procedure N; virtual G;
  end;

procedure TBase.V; begin end;
procedure TBase.W; begin end;
procedure TBase.Again; begin end;
procedure TBase.Params(A: Integer); begin end;
procedure TBase.Names(A: Integer); begin end;
procedure TBase.Defaults(A: Integer); begin end;
function TBase.Res: Integer; begin Res := 0; end;
procedure TBase.Kind; begin end;
function TBase.Proc(A: Integer): Integer; begin Proc := A; end;
procedure TBase.ByVar(var A: Integer); begin end;
procedure TBase.ByValue(A: Integer); begin end;
procedure TBase.Convention(A: Integer); begin end;
procedure TBase.Static; begin end;
procedure TBase.StaticParams; begin end;
destructor TBase.Done; begin end;

procedure TDer.V; begin end;
procedure TDer.W; begin end;

procedure TLow.Again; begin end;
procedure TLow.Params(A, B: Integer); begin end;
procedure TLow.Names(B: Integer); begin end;
procedure TLow.Defaults(A: Integer); begin end;
function TLow.Res: Int64; begin Res := 0; end;
destructor TLow.Kind; begin end;
procedure TLow.Proc(A: Integer); begin end;
procedure TLow.ByVar(out A: Integer); begin A := 0; end;
procedure TLow.ByValue(const A: Integer); begin end;
procedure TLow.Convention(A: Integer); begin end;
procedure TLow.Static; begin end;
procedure TLow.StaticParams(A: Integer); begin end;
destructor TLow.Done; begin end;

procedure TDirectives.Dyn; begin end;
procedure TDirectives.Args; begin end;
procedure TDirectives.AsmOne; begin end;
procedure TDirectives.FarOne; begin end;
procedure TDirectives.NearOne; begin end;
procedure TDirectives.LocalOne; begin end;
procedure TDirectives.Ext; begin end;
procedure TDirectives.Fwd; begin end;
procedure TDirectives.Ovr; begin end;

procedure TIndexes.I1; begin end;
procedure TIndexes.I2; begin end;
procedure TIndexes.I3; begin end;
procedure TIndexes.I4; begin end;
procedure TIndexes.I5; begin end;
procedure TIndexes.I6; begin end;
procedure TIndexes.I7; begin end;
procedure TIndexes.I8; begin end;
procedure TIndexes.I9; begin end;
procedure TIndexes.I10; begin end;
procedure TIndexes.I11; begin end;
procedure TIndexes.I12; begin end;
procedure TIndexes.I13; begin end;

procedure TNotConstant.N; begin end;

begin
end.
