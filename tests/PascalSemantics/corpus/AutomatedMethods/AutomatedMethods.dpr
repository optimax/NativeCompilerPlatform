program AutomatedMethods;

{$APPTYPE CONSOLE}
{$HINTS OFF}

// A class's automated section's methods, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: An Automated Section's
// Errors, and a dispid Read as a Field's Name, as dcc64", its probes): a constructor or a destructor E2177 at the token
// after its name; E2179 for a calling convention other than register, E2178 for dynamic or message, E2180 for a dispid
// a member before it has, in that order, the first at the start of the method's name's line, the later ones where
// dcc64's reading is; the members numbered in their order, one past the highest for a member without a dispid, an
// ancestor's first, named by the ancestor, a property by its reader or its writer; E2176 for a type the section does not
// take, at the token after it. dcc64's rule for errors close together leaves out an error at most 10 columns after the
// last reported on its line. Hints off: a directive read as a field's name is dcc64's H2219, not npas's (the Language
// Reference's section 16, item 52). dcc64's lines. Written for these checks.

type
  TE = (e1, e2);
  TBase = class
  automated
    procedure X;
    procedure Y;
  end;
  T1 = class(TBase)
  automated
    procedure A; dispid 1;
    procedure B; dispid 2;
    procedure C;
    procedure D; dispid 3;
  end;
  T2 = class
  private
    function GetI: Integer;
    procedure SetI(V: Integer);
  automated
    procedure A;
    property P: Integer read GetI;
    procedure B; dispid 2;
    property Q: Integer write SetI;
    procedure C; dispid 3;
    procedure E; dispid 3;
    procedure F; dispid 0;
    procedure G; dispid -1;
  end;
  T3 = class
  automated
    procedure A;
    constructor Create; cdecl;
    procedure B; dynamic; dispid 1;
    destructor Destroy; override; dispid 1;
    procedure C; cdecl; dispid 1;
    procedure D(var Msg); message 5;
    procedure E; dynamic; cdecl;
    procedure F; stdcall;
    procedure G; register;
    procedure H; safecall;
    procedure K; pascal;
  end;
  T4 = class
  automated
    procedure
    A
    ;
    dynamic
    ;
    constructor
    Create
    ;
    procedure
    B
    ;
    cdecl
    ;
    procedure C; cdecl; dynamic;
  end;
  T5 = class
  automated
    procedure A(X: Integer; Y: Byte; Z: Int64; W: Cardinal);
    procedure B(X: Double; Y: Extended; Z: Currency; W: TDateTime);
    procedure C(X: string; Y: WideString; Z: AnsiString; W: Variant);
    procedure D(X: OleVariant; Y: IUnknown; Z: IDispatch; W: WordBool);
    procedure E(X: Boolean);
    procedure F(X: Comp);
    procedure G(X: Char);
    procedure H(X: ShortString);
    procedure K(var X: ShortString);
    procedure L(X: Pointer);
    procedure M(X: TObject);
    procedure N(X: TE);
    procedure O(var X, Y);
    function P: TClass;
    procedure Q(X: Boolean;
      Y: LongBool);
  end;

procedure TBase.X; begin end;
procedure TBase.Y; begin end;
procedure T1.A; begin end;
procedure T1.B; begin end;
procedure T1.C; begin end;
procedure T1.D; begin end;
function T2.GetI: Integer; begin Result := 0; end;
procedure T2.SetI(V: Integer); begin end;
procedure T2.A; begin end;
procedure T2.B; begin end;
procedure T2.C; begin end;
procedure T2.E; begin end;
procedure T2.F; begin end;
procedure T2.G; begin end;
procedure T3.A; begin end;
constructor T3.Create; begin end;
procedure T3.B; begin end;
destructor T3.Destroy; begin end;
procedure T3.C; begin end;
procedure T3.D(var Msg); begin end;
procedure T3.E; begin end;
procedure T3.F; begin end;
procedure T3.G; begin end;
procedure T3.H; begin end;
procedure T3.K; begin end;
procedure T4.A; begin end;
constructor T4.Create; begin end;
procedure T4.B; begin end;
procedure T4.C; begin end;
procedure T5.A(X: Integer; Y: Byte; Z: Int64; W: Cardinal); begin end;
procedure T5.B(X: Double; Y: Extended; Z: Currency; W: TDateTime); begin end;
procedure T5.C(X: string; Y: WideString; Z: AnsiString; W: Variant); begin end;
procedure T5.D(X: OleVariant; Y: IUnknown; Z: IDispatch; W: WordBool); begin end;
procedure T5.E(X: Boolean); begin end;
procedure T5.F(X: Comp); begin end;
procedure T5.G(X: Char); begin end;
procedure T5.H(X: ShortString); begin end;
procedure T5.K(var X: ShortString); begin end;
procedure T5.L(X: Pointer); begin end;
procedure T5.M(X: TObject); begin end;
procedure T5.N(X: TE); begin end;
procedure T5.O(var X, Y); begin end;
function T5.P: TClass; begin Result := nil; end;
procedure T5.Q(X: Boolean; Y: LongBool); begin end;

begin
end.
