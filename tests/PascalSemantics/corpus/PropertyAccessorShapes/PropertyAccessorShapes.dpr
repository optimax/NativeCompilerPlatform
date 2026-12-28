program PropertyAccessorShapes;

{$APPTYPE CONSOLE}

// Property accessors of the wrong shape, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2008, E2356, E2355 and
// E2467 for Property Accessors of the Wrong Shape"): a method of other parameters (their types, their count, their
// modifiers; an index's Integer after them), of another result, a procedure read or a function written, E2008; a field
// of another type E2010, an array property's field E2008; overloads none of which fits E2250; a writer's var or out value
// parameter E2282; each at the token after the accessor, two on a line within 10 columns one. A class var or a static
// class method given to an instance property E2356, an instance field or method or a class method that is not static
// given to a class property E2355, at the accessor, nothing more checked of it. A member named after a field: of a field
// that is no record or object E2467, undeclared E2003, a method E2562, at the member. A record's and an interface's
// properties alike. The accessors are kept: the uses take the property's type. dcc64's lines. Written for these checks.

type
  TInner = record
    X: Integer;
  end;
  TRec = record
    X: Integer;
    S: string;
    Inner: TInner;
    function GetX: Integer;
  end;
  TObj = object
    X: Integer;
  end;
  TB = class
    X: Integer;
  end;
  TA = class
  private
    FS: string;
    FI: Integer;
    FX: Integer;
    FN: NativeInt;
    FR: TRec;
    FO: TObj;
    FB: TB;
    class var CV: Integer;
    class var CS: string;
    function GetS: string;
    function GetI(I: Integer): Integer;
    function GetI0: Integer;
    procedure SetS(const V: string);
    procedure SetI(V: Integer);
    class function CGet: Integer; static;
    class function CGet2: Integer;
    class procedure CSet(V: Integer); static;
    class function CGetS(X: Integer): Integer; static;
    function GetItem(I: string): string;
    function GetItemC(const I: Integer): string;
    function GetItemD(I: Integer; J: Integer = 0): string;
    function GetIdx: Integer;
    function GetIdx2(Index: Integer): Integer;
    function GetIdxB(Index: Byte): Integer;
    function GetIdxC(const Index: Integer): Integer;
    procedure SetIdx(Index: Integer; V: Integer);
    procedure SetIdx1(V: Integer);
    procedure SetIt(I: Integer; const Index: Integer; V: string);
    function GetVar(var X: Integer): Integer;
    procedure SetTwo(A, B: Integer);
    function GetB: Byte;
    function GetI64: Int64;
    procedure SetB(V: Byte);
    procedure SetVarI(var V: Integer);
    procedure SetOut(out V: Integer);
    procedure SetConstI(const V: Integer);
    procedure SetDefault(V: Integer = 0);
    function GetA: TA;
    function GetObj: TObject;
    function GetOv(X: Integer): Integer; overload;
    function GetOv: string; overload;
    function GetOv2: Integer; overload;
    function GetOv2(X: string): Integer; overload;
  public
    property P1: Integer read GetS;
    property P2: Integer write SetS;
    property P3: Integer read GetI;
    property P4: Integer write GetI;
    property P5: Integer read SetI;
    property P6: Integer read FS;
    property P7: Byte read FI;
    property P8: Integer read GetVar;
    property P9: Integer write SetTwo;
    property P10: Integer read GetB;
    property P11: Integer write SetB;
    property P12: TObject read GetA;
    property P13: TObject read GetObj;
    property P14: Int64 read FN;
    property P15: NativeInt read GetI64;
    property P16: Integer write SetConstI;
    property P17: Integer write SetDefault;
    property P18: Integer read GetI0 write SetI;
    property P19: Integer write SetVarI;
    property P20: Integer write SetOut;
    property P21: Integer read GetOv;
    property P22: Integer read GetOv2;
    property P23: Integer read CV;
    property P24: Integer read CGet;
    property P25: Integer read CGet2;
    property P26: string read CS;
    property P27: Integer write CSet;
    class property C1: Integer read FI;
    class property C2: Integer read GetI0;
    class property C3: Integer read CGet2;
    class property C4: Integer read CGet write CSet;
    class property C5: Integer read CV write CV;
    class property C6: Integer read CGetS;
    class property C7: Integer read CS;
    class property C8: Integer read GetS;
    property Items[I: Integer]: string read GetItem; default;
    property A1[I: Integer]: string read GetItemC;
    property A2[I: Integer]: string read GetItemD;
    property A3[I: Integer]: Integer read FI;
    property A4[I: Integer]: string index 1 write SetIt;
    property X1: Integer index 1 read GetIdx;
    property X2: Integer index 1 read GetIdx2;
    property X3: Integer index 1 read GetIdxB;
    property X4: Integer index 1 read GetIdxC;
    property X5: Integer index 1 write SetIdx;
    property X6: Integer index 1 write SetIdx1;
    property X7: Integer index 1 read FI;
    property X8: Integer read GetS default 1;
    property F1: Integer read FX.Missing;
    property F2: Integer read FR.Missing;
    property F3: Integer read FR.X;
    property F4: Integer read FR.S;
    property F5: Integer read FR.Inner.X;
    property F6: Integer read FR.Inner.Missing;
    property F7: Integer read FR.X.Y;
    property F8: Integer read FR.GetX;
    property F9: Integer read FO.X;
    property F10: Integer read FB.X;
    property D1: Integer read GetS write SetS;
    property D2: Integer read GetS write  SetS;
    property D3: Integer read FS write FS;
    property D4: Integer read FS write    FS;
    property D5: Integer read CV write SetS;
    property D6: Integer read GetS write SetVarI;
    property D7: Integer read GetOv write SetS;
    property D8: Integer read FX.Missing write FS;
    property D9: Integer read GetS write FX.Missing;
    property D10: Integer read GetS write FX. Missing;
    property D11: Integer read GetS write      CV;
    property D12: Integer read GetS write       CV;
  end;
  TRR = record
  private
    FI: Integer;
    class var CI: Integer;
    function GetS: string;
    class function CGet: Integer; static;
  public
    property R1: Integer read GetS;
    property R2: Integer read CI;
    class property R3: Integer read FI;
    class property R4: Integer read CGet;
  end;
  II = interface
    function GetS: string;
    property I1: Integer read GetS;
  end;

function TRec.GetX: Integer; begin Result := 0; end;
function TA.GetS: string; begin Result := ''; end;
function TA.GetI(I: Integer): Integer; begin Result := 0; end;
function TA.GetI0: Integer; begin Result := 0; end;
procedure TA.SetS(const V: string); begin end;
procedure TA.SetI(V: Integer); begin end;
class function TA.CGet: Integer; begin Result := 0; end;
class function TA.CGet2: Integer; begin Result := 0; end;
class procedure TA.CSet(V: Integer); begin end;
class function TA.CGetS(X: Integer): Integer; begin Result := 0; end;
function TA.GetItem(I: string): string; begin Result := ''; end;
function TA.GetItemC(const I: Integer): string; begin Result := ''; end;
function TA.GetItemD(I: Integer; J: Integer = 0): string; begin Result := ''; end;
function TA.GetIdx: Integer; begin Result := 0; end;
function TA.GetIdx2(Index: Integer): Integer; begin Result := 0; end;
function TA.GetIdxB(Index: Byte): Integer; begin Result := 0; end;
function TA.GetIdxC(const Index: Integer): Integer; begin Result := 0; end;
procedure TA.SetIdx(Index: Integer; V: Integer); begin end;
procedure TA.SetIdx1(V: Integer); begin end;
procedure TA.SetIt(I: Integer; const Index: Integer; V: string); begin end;
function TA.GetVar(var X: Integer): Integer; begin Result := 0; end;
procedure TA.SetTwo(A, B: Integer); begin end;
function TA.GetB: Byte; begin Result := 0; end;
function TA.GetI64: Int64; begin Result := 0; end;
procedure TA.SetB(V: Byte); begin end;
procedure TA.SetVarI(var V: Integer); begin end;
procedure TA.SetOut(out V: Integer); begin end;
procedure TA.SetConstI(const V: Integer); begin end;
procedure TA.SetDefault(V: Integer = 0); begin end;
function TA.GetA: TA; begin Result := nil; end;
function TA.GetObj: TObject; begin Result := nil; end;
function TA.GetOv(X: Integer): Integer; begin Result := 0; end;
function TA.GetOv: string; begin Result := ''; end;
function TA.GetOv2: Integer; begin Result := 0; end;
function TA.GetOv2(X: string): Integer; begin Result := 0; end;
function TRR.GetS: string; begin Result := ''; end;
class function TRR.CGet: Integer; begin Result := 0; end;

var
  A: TA;
  I: Integer;
  S: string;
begin
  I := A.P1;
  S := A.P1;
  A.P2 := 1;
  A.P2 := 'a';
  I := A.P6;
  S := A.P6;
  I := A.P23;
  A.P18 := 2;
  I := TA.C2;
  S := A[1];
  S := A['a'];
  I := A.X8;
  S := A.X8;
end.
