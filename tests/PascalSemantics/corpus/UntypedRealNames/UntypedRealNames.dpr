program UntypedRealNames;

{$APPTYPE CONSOLE}

{ An untyped real constant named in E2010 as dcc64 37.0 names it (TO-DO-PAS "Native Pascal: An Untyped Real Constant
  Named Double or Comp in E2010 Outside a List", its probes), each on dcc64's line: a literal (1.5, 1.5e300, 1.5 + 1,
  3 / 2) 'Double', a constant declared 2.5 and its negation 'Comp', after an object type's virtual, a message method's
  message, a property's index, a dispid, as a property's default, a variant part's label, an enumeration's value, a
  subrange's high bound (an integer low one named 'Int64', a real one 'Integer'), and given to a type: assigned, a
  typed constant's, a parameter's default, an argument, a function's result, an index, a case label, compared with a
  string. A property's index, a dispid and a property's default refuse other types as dcc64 does: a Char, a string, a
  Boolean, an Int64 ('Int64' and 'Integer', W1012 for a default), an Integer for an enumeration's property; an
  enumeration's value is a property's index, a typed constant none (E2026). }

const
  KR = 2.5;
  KE = 1.5e300;
  KN = -1.5;
  KX = 1.5 + 1;
  KD = 3 / 2;
  KB = $100000000;
  KS = 'abc';
  KTI: Integer = 4;

type
  TE = (eA, eB);
  TObj = object
    procedure M; virtual 1.5;
    procedure N; virtual KR;
  end;
  TCls = class
    FX: Integer;
    FE: TE;
    FB: Byte;
    procedure Msg(var X); message 1.5;
    procedure Msg2(var X); message KR;
    function GetP(I: Integer): Integer;
    property P: Integer index 1.5 read GetP;
    property Q: Integer index KR read GetP;
    property P1: Integer index 'a' read GetP;
    property P2: Integer index KS read GetP;
    property P3: Integer index True read GetP;
    property P4: Integer index KB read GetP;
    property P5: Integer index eB read GetP;
    property P6: Integer index KTI read GetP;
    property P7: Integer index Int64(5) read GetP;
    property P8: Integer index 1.5 + 1 read GetP;
    property P9: Integer index -KR read GetP;
    property D0: Integer read FX default 1.5;
    property D1: Integer read FX default 'a';
    property D2: Integer read FX default True;
    property D3: TE read FE default 1;
    property D4: TE read FE default 1.5;
    property D5: Byte read FB default 300;
    property D6: Byte read FB default KR;
    property D7: Integer read FX default KB;
    property D8: TE read FE default eB;
  end;
  TRecV = record
    case Integer of
      1.5: (A: Integer);
      KR: (B: Integer);
  end;
  TRecB = record
    case B: Byte of
      1.5: (D: Integer);
  end;
  TRecE = record
    case TE of
      1.5: (E: Integer);
  end;
  TRecC = record
    case Char of
      KR: (F: Integer);
  end;
  IDisp = dispinterface
    ['{11111111-2222-3333-4444-555555555555}']
    procedure DA; dispid 1.5;
    procedure DB; dispid KR;
    procedure DC; dispid 'a';
    procedure DD; dispid KB;
    procedure DE; dispid True;
    procedure DF; dispid -KR;
    property X: Integer dispid 1.5;
  end;
  TEnum1 = (gA = 1.5, gB);
  TEnum2 = (hA = KR, hB);
  TSub1 = 1..KR;
  TSub2 = 1..1.5;
  TSub3 = 'a'..KR;
  TSub4 = KR..1.5;
  TSub5 = -1.5..KR;
  TSub6 = KR..'a';
  TSub7 = 1..1.5e300;
  TSub8 = 1..-KR;
  TSub9 = -1..KR + 1;
  TSub10 = 1..3 / 2;
  TSub11 = KR..3;
  TSet = set of 1..KR;
  TArr = array[1..1.5] of Integer;

procedure TObj.M; begin end;
procedure TObj.N; begin end;
procedure TCls.Msg(var X); begin end;
procedure TCls.Msg2(var X); begin end;
function TCls.GetP(I: Integer): Integer; begin Result := 0; end;

procedure TakeI(X: Integer); begin end;
procedure TakeS(X: string); begin end;
procedure D1(X: Integer = 1.5); begin end;
procedure D2(X: string = KR); begin end;
function F: Integer; begin Result := 1.5; end;
function G: string; begin Result := KR; end;

var
  I: Integer;
  S: string;
  B: Boolean;
  C: Char;
  A: array[0..3] of Integer;
const
  TI: Integer = 1.5;
  TS: string = KR;
begin
  I := 1.5;
  I := KR;
  I := KE;
  I := KN;
  I := KX;
  I := KD;
  S := 1.5;
  S := KR;
  B := 1.5;
  C := KR;
  TakeI(1.5);
  TakeI(KR);
  TakeS(1.5);
  I := 1.5e10;
  I := -KR;
  I := A[1.5];
  I := A[KR];
  if S = 1.5 then;
  if S = KR then;
  case I of 1.5: ; end;
  case I of KR: ; end;
  case I of 1..1.5: ; end;
  case I of KR..3: ; end;
  I := I + S * 1.5;
end.
