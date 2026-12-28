program PrivateNeverUsed;

{$APPTYPE CONSOLE}

// A type's private and strict private members that nothing uses, H2219 at the unit's end in their order (after its E2065s;
// an interface's field among them), as dcc64 37.0 hints them (TO-DO-PAS "Native Pascal: W1002 for external's index and
// delayed, H2219 for Private Members, and {$WARN HIDDEN_VIRTUAL} Where dcc64 Takes It"): fields, class vars, methods (each
// overload, virtual, dynamic and abstract ones, constructors, destructors, class methods, class operators) and properties
// of classes, records, old-style object types and helpers; not constants, nested types, overrides, message methods, class
// constructors and destructors, nor methods an interface the class lists takes. A name of the unit's code (a call, a
// method pointer, an address, a with statement's, a nested routine's, a recursive call), an operator applied, a property's
// accessor (whether the property is used or not) uses a member; a default property indexed without its name does not; a
// descendant's method of the name, which hides, reintroduces or overrides it, uses an ancestor's method, but for an
// overload of other parameters, not its field; a descendant's property redeclared uses its ancestor's. A generic class's members, through its instances too. The used unit's
// at its end. dcc64's lines. Written for these checks.

uses
  PrivateNeverUsedUnit;

type
  IFoo = interface
    procedure Foo;
  end;

  IBar = interface
    X1: Integer;
  end;

  TC = class(TInterfacedObject, IFoo)
  private
    F1, F2: Integer;
    F3: Integer;
    F4: Integer;
    class var CV1: Integer;
    class var CV2: Integer;
    procedure M1;
    procedure M2;
    procedure M3; virtual;
    procedure M4(var Msg); message 5;
    function M5: Integer;
    procedure M6; overload;
    procedure M6(X: Integer); overload;
    class procedure CM1;
    constructor Create2;
    destructor Destroy2;
    procedure Foo;
    procedure Dy; dynamic;
    procedure Ab; virtual; abstract;
    procedure Ov(X: Integer); overload;
    procedure Ov(S: string); overload;
    procedure AddrM;
    procedure PtrM;
    procedure Rec;
    function GetI(I: Integer): Integer;
    procedure SetI(I: Integer; Value: Integer);
    class constructor CC;
    class destructor CD;
    property P1: Integer read F3;
    property P2: Integer read F1;
    property Items[I: Integer]: Integer read GetI write SetI; default;
    property Idx: Integer index 3 read GetI;
    const C1 = 5;
    const C2 = 6;
    type TN1 = Integer;
    type TN2 = Integer;
  strict private
    S1: Integer;
    procedure SM1;
  public
    procedure Use;
  end;

  TR = record
  private
    RF1: Integer;
    RF2: Integer;
    procedure RM1;
    procedure RM2;
    class operator Add(A, B: TR): TR;
    class operator Subtract(A, B: TR): TR;
  public
    procedure Use;
  end;

  TOb = object
  private
    OF1: Integer;
    procedure OM1;
  end;

  TH = class helper for TC
  private
    procedure HM1;
  end;

  TD = class
  private
    FD: Integer;
    procedure DM;
    property DP: Integer read FD;
    property DQ: Integer read FD;
  end;

  TD2 = class(TD)
  public
    property DP;
  end;

  TA = class
  private
    F7: Integer;
    procedure P1; virtual;
    procedure P2; virtual;
    procedure P3; virtual;
    procedure P4;
    procedure P5; virtual;
    procedure P6(X: Integer); overload; virtual;
    procedure P8; virtual;
  end;

  TB = class(TA)
  public
    F7: Integer;
    procedure P1;
    procedure P2; reintroduce;
    procedure P3; override;
    procedure P4;
    procedure P6(S: string); overload;
  end;

  TE = class(TB)
  public
    procedure P5;
  end;

  TG<T> = class
  private
    G1: T;
    G2: Integer;
    G3: Integer;
  public
    procedure Use;
  end;

procedure TC.M1; begin end;
procedure TC.M2; begin end;
procedure TC.M3; begin end;
procedure TC.M4(var Msg); begin end;
function TC.M5: Integer; begin Result := 0; end;
procedure TC.M6; begin end;
procedure TC.M6(X: Integer); begin end;
class procedure TC.CM1; begin end;
constructor TC.Create2; begin end;
destructor TC.Destroy2; begin end;
procedure TC.Foo; begin end;
procedure TC.Dy; begin end;
procedure TC.Ov(X: Integer); begin end;
procedure TC.Ov(S: string); begin end;
procedure TC.AddrM; begin end;
procedure TC.PtrM; begin end;
procedure TC.Rec; begin Rec; end;
function TC.GetI(I: Integer): Integer; begin Result := I; end;
procedure TC.SetI(I: Integer; Value: Integer); begin end;
class constructor TC.CC; begin end;
class destructor TC.CD; begin end;
procedure TC.SM1; begin end;

procedure TC.Use;
var
  T: TN1;
  P: procedure of object;
begin
  M1;
  F2 := C1;
  CV1 := P2;
  T := 0;
  WriteLn(T);
  P := PtrM;
  P;
end;

procedure TR.RM1; begin end;
procedure TR.RM2; begin end;
class operator TR.Add(A, B: TR): TR; begin Result := A; end;
class operator TR.Subtract(A, B: TR): TR; begin Result := A; end;
procedure TR.Use; begin RM1; RF1 := 1; end;
procedure TOb.OM1; begin end;
procedure TH.HM1; begin end;
procedure TD.DM; begin end;
procedure TA.P1; begin end;
procedure TA.P2; begin end;
procedure TA.P3; begin end;
procedure TA.P4; begin end;
procedure TA.P5; begin end;
procedure TA.P6(X: Integer); begin end;
procedure TA.P8; begin end;
procedure TB.P1; begin end;
procedure TB.P2; begin end;
procedure TB.P3; begin end;
procedure TB.P4; begin end;
procedure TB.P6(S: string); begin end;
procedure TE.P5; begin end;
procedure TG<T>.Use; begin G2 := 1; end;

procedure Outside(C: TC; D: TD);
var
  P: Pointer;
  R: TR;
  G: TG<Integer>;

  procedure Nested;
  begin
    C.F4 := 1;
  end;

begin
  D.FD := 1;
  with C do CV2 := 1;
  C.Ov(1);
  TC.CM1;
  P := @TC.AddrM;
  WriteLn(NativeInt(P));
  WriteLn(C[0]);
  R := R + R;
  Nested;
  G := nil;
  G.G3 := 1;
end;

begin
  Outside(nil, nil);
end.
