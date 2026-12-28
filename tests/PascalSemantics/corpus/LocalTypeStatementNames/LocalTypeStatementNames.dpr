program LocalTypeStatementNames;

{ A routine's local type named in E2014 as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: Local Types Qualified in
  E2014"): after the routine's path, its program's or unit's name, or its method's type (a nested one after its outer
  type, no unit), then the routines it is nested in and its own name, an overloaded one's with its parameters' types in
  parentheses ('LocalTypeStatementNames.Ov(Integer)', 'TC.OM(Integer)', '()' for none); one of no name its routine
  numbers so too ('LocalTypeStatementNames.Local.:1'); an element type so; a type of the program's or another unit's,
  an alias of one, a set, a pointer or a short string of no name as before. E2010 names them without the path. A routine
  nested in a method numbers its types of no name in the method's type (':TR.:2'), and a class declared in a class or a
  record takes no number there. Written for these checks. }

{$APPTYPE CONSOLE}

uses LocalTypeStatementNamesUnit;

type
  TG = record X: Integer; end;
  TC = class
  type
    TN = class
      procedure NM;
      procedure KM(A: Integer); overload;
    end;
  var
    F: (cfa, cfb);
    procedure Meth;
    class procedure CM;
    procedure OM(A: Integer); overload;
    procedure OM(A: Double); overload;
  end;
  TR = record
  type
    TRN = class
    end;
  var
    F: (rfa, rfb);
    procedure RM;
  end;

var
  I: Integer;
  C: TC;
  R: TR;

procedure TC.TN.NM;
type
  TNL = record X: Integer; end;
var
  NL: TNL;
  NU: (nua, nub);
begin
  NL;
  NU;
end;

procedure TC.TN.KM(A: Integer);
type
  TKL = record X: Integer; end;
var
  KL: TKL;
begin
  KL;
end;

procedure TC.Meth;
type
  TML = record X: Integer; end;
  TME = (mea, meb);
var
  ML: TML;
  ME: TME;
  MU: (mua, mub);

  procedure MInner;
  type
    TMI = record X: Integer; end;
  var
    MI: TMI;
    MIU: (miua, miub);
  begin
    MI;
    MIU;
    I := MIU;
  end;

begin
  ML;
  ME;
  MU;
  I := ML;
  I := MU;
end;

class procedure TC.CM;
type
  TCL = record X: Integer; end;
var
  CL: TCL;
begin
  CL;
end;

procedure TC.OM(A: Integer);
type
  TOM1 = record X: Integer; end;
var
  OM1: TOM1;
begin
  OM1;
end;

procedure TC.OM(A: Double);
begin
end;

procedure TR.RM;

  procedure RInner;

    procedure RDeep;
    var
      DU: (dua, dub);
    begin
      I := DU;
    end;

  var
    RU: (rua, rub);
  begin
    I := RU;
  end;

var
  RU0: (r0a, r0b);
begin
  I := RU0;
end;

procedure Local;
type
  TLR = record X: Integer; end;
  TLE = (lea, leb);
  TLS = set of TLE;
  TLA = array of TLR;
  TLP = ^TLR;
  TLSR = 1..5;
  TLSA = array[0..1] of Integer;
  TLAl = TG;
  TLR2 = record F: (fa, fb); G: record H: Integer; end; end;
var
  LR: TLR;
  LE: TLE;
  LS: TLS;
  LA: TLA;
  LP: TLP;
  LSR: TLSR;
  LSA: TLSA;
  LAl: TLAl;
  LU: (lua, lub);
  LUR: record Y: Integer; end;
  LDA: array of TLR;
  LSA2: array[0..1] of TLR;
  LR2: TLR2;
  PU: ^TLR;
  SS: string[5];
  SU: set of (sua, sub);

  procedure Inner;
  type
    TIR = record X: Integer; end;
  var
    IR: TIR;
    IU: (iua, iub);
  begin
    IR;
    IU;
    LR;
  end;

begin
  LR;
  LE;
  LS;
  LA;
  LP;
  LSR;
  LSA;
  LAl;
  LU;
  LUR;
  LDA;
  LSA2;
  LR2.F;
  LR2.G;
  PU;
  SS;
  SU;
  LP^;
  LA[0];
  lea;
  TLE(1);
  I := LR;
  I := LE;
  I := LU;
  LR := I;
end;

procedure Ov(A: Integer; var B: string; const C: array of Integer; out D: TG; E: Pointer); overload;
type
  T2 = record X: Integer; end;
var
  V2: T2;
begin
  V2;
end;

procedure Ov; overload;
type
  T3 = record X: Integer; end;
var
  V3: T3;
begin
  V3;
end;

function Ov(X: TC.TN; Y: PChar; Z: NativeInt; W: array of const; S: ShortString; D: TArray<Integer>): Integer; overload;
type
  T4 = record X: Integer; end;
var
  V4: T4;
  U4: (u4a, u4b);
begin
  V4;
  U4;
  Result := 0;
end;

procedure Ov(var A; const B; out C); overload;
type
  T5 = record X: Integer; end;
var
  V5: T5;
begin
  V5;
end;

procedure Plain(A: Integer; B: string);
type
  T6 = record X: Integer; end;
var
  V6: T6;

  procedure Nest(Q: Integer); overload;
  type
    T7 = record X: Integer; end;
  var
    V7: T7;
  begin
    V7;
  end;

  procedure Nest(Q: string); overload;
  begin
  end;

begin
  V6;
end;

var
  G: TG;

begin
  G;
  UG;
  UE;
  I := C.F;
  I := R.F;
end.
