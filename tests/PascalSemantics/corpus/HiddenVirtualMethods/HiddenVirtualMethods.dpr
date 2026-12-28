program HiddenVirtualMethods;

{$APPTYPE CONSOLE}

// A class's method that hides a virtual method of an ancestor, as dcc64 37.0 warns (TO-DO-PAS "Native Pascal: Hint
// Directives Read as dcc64 Reads Them: a Second deprecated, unsafe, After external, W1010"): W1010 at a method with
// neither override nor reintroduce whose nearest ancestor declaring its name, where the class sees it (a private member
// in the class's unit, no strict private one, the corpus's HiddenVirtualUnit's public one), declares it virtual, dynamic,
// abstract or an override, whatever the kinds and parameters (a class method an instance method's), of the method's
// parameters where that one is overload; named by that ancestor (TObject for Destroy). A message method, which is not
// virtual, and a method hiding a static method that hides a virtual one: none. W1010 after the heading's errors, before
// the directives'. dcc64's lines. Written for these checks.

uses
  HiddenVirtualUnit;

type
  TA = class
  private
    procedure P1; virtual;
  strict private
    procedure P2; virtual;
  protected
    procedure P3; virtual;
  public
    procedure V1; virtual;
    procedure V2; virtual;
    procedure V3; virtual;
    procedure V4; dynamic;
    procedure V5; virtual; abstract;
    procedure V6(var Msg); message 5;
    procedure V7; virtual;
    procedure V8; virtual;
    function V9: Integer; virtual;
    procedure V10; virtual;
    procedure V11; virtual;
    class procedure V12; virtual;
    procedure V13; virtual;
    procedure V14; virtual;
    procedure A(X: Integer); overload; virtual;
    procedure B(X: Integer); overload; virtual;
    procedure C(X: Integer); virtual;
    procedure D(X: Integer); overload; virtual;
    procedure D(S: string); overload; virtual;
    procedure E(X: Integer); overload; virtual;
    procedure E(S: string); overload;
    procedure G(X: Integer); overload; virtual;
    procedure W1; virtual;
    procedure W2; virtual;
    procedure W3; virtual;
    procedure W4; virtual;
    procedure Q1; virtual;
    procedure Q2; virtual;
    procedure Q3; virtual;
    procedure UseP2;
  end;

  TB = class(TA)
    procedure P1;
    procedure P2;
    procedure P3;
    procedure V1;
    procedure V2; reintroduce;
    procedure V3(X: Integer);
    procedure V4;
    procedure V5;
    procedure V6(var Msg);
    procedure V7; overload;
    procedure V8(X: Integer); overload;
    function V9: Integer;
    class procedure V10;
    class procedure V11; static;
    procedure V12;
    procedure V13; override;
    destructor Destroy;
    procedure Free;
    procedure A(X: Integer); overload;
    procedure B(D: Double);
    procedure C(D: Double); overload;
    procedure D(X: Integer); overload;
    procedure E(D: Double); overload;
    procedure G(X: Integer); reintroduce; overload;
    procedure W1; virtual;
    procedure W2; dynamic;
    procedure W3; virtual; abstract;
    procedure W4;
    procedure Q1; static;
    procedure Q2(A: Missing);
    procedure Q3; abstract;
  end;

  TC = class(TB)
    procedure V13;
    procedure V14;
    procedure W4;
  end;

  TD = class(TUA)
    procedure Hidden;
    procedure Seen;
  end;

  THelp = class helper for TA
    procedure W1;
  end;

procedure TA.P1; begin end;
procedure TA.P2; begin end;
procedure TA.P3; begin end;
procedure TA.V1; begin end;
procedure TA.V2; begin end;
procedure TA.V3; begin end;
procedure TA.V4; begin end;
procedure TA.V6(var Msg); begin end;
procedure TA.V7; begin end;
procedure TA.V8; begin end;
function TA.V9: Integer; begin Result := 0; end;
procedure TA.V10; begin end;
procedure TA.V11; begin end;
class procedure TA.V12; begin end;
procedure TA.V13; begin end;
procedure TA.V14; begin end;
procedure TA.A(X: Integer); begin end;
procedure TA.B(X: Integer); begin end;
procedure TA.C(X: Integer); begin end;
procedure TA.D(X: Integer); begin end;
procedure TA.D(S: string); begin end;
procedure TA.E(X: Integer); begin end;
procedure TA.E(S: string); begin end;
procedure TA.G(X: Integer); begin end;
procedure TA.W1; begin end;
procedure TA.W2; begin end;
procedure TA.W3; begin end;
procedure TA.W4; begin end;
procedure TA.Q1; begin end;
procedure TA.Q2; begin end;
procedure TA.Q3; begin end;
procedure TA.UseP2; begin P2; end;
procedure TB.P1; begin end;
procedure TB.P2; begin end;
procedure TB.P3; begin end;
procedure TB.V1; begin end;
procedure TB.V2; begin end;
procedure TB.V3(X: Integer); begin end;
procedure TB.V4; begin end;
procedure TB.V5; begin end;
procedure TB.V6(var Msg); begin end;
procedure TB.V7; begin end;
procedure TB.V8(X: Integer); begin end;
function TB.V9: Integer; begin Result := 0; end;
class procedure TB.V10; begin end;
class procedure TB.V11; begin end;
procedure TB.V12; begin end;
procedure TB.V13; begin end;
destructor TB.Destroy; begin end;
procedure TB.Free; begin end;
procedure TB.A(X: Integer); begin end;
procedure TB.B(D: Double); begin end;
procedure TB.C(D: Double); begin end;
procedure TB.D(X: Integer); begin end;
procedure TB.E(D: Double); begin end;
procedure TB.G(X: Integer); begin end;
procedure TB.W1; begin end;
procedure TB.W2; begin end;
procedure TB.W4; begin end;
procedure TB.Q1; begin end;
procedure TC.V13; begin end;
procedure TC.V14; begin end;
procedure TC.W4; begin end;
procedure TD.Hidden; begin end;
procedure TD.Seen; begin end;
procedure THelp.W1; begin end;

begin
end.
