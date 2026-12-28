program PropertyVarWriter;

{$APPTYPE CONSOLE}

// A property whose writer takes its value as a var or out parameter (E2282 at its declaration) assigned a value that
// writer cannot be given: E2036, at the token after the value, after the value's own errors (E2010, E2003, which leave it
// out) (TO-DO-PAS "Native Pascal: E2036 for a Property Whose Setter Takes a var Value"). Taken: a variable, a field, an
// element, a pointer's target, a parameter, a const one too, a typed constant, a property a field reads, a variable in
// parentheses, its typecast to a type of its size or narrower, each of the property's type, or of a class, an interface
// or a pointer where the property is one; a string constant, a character's too, given to a string, a set constant to a
// set. Not: a number's, a character's, a Boolean's, a real's or an enumeration's constant elsewhere, nil, an address, an
// operator's value, a call's result, a property a method reads, a typecast that widens, a value of another type the
// assignment converts (a Byte or a Cardinal to an Integer, a Char or a WideString to a string, an Integer to a Double or
// a Variant), nor a value of an enumeration type, its own variable too. A function's name without parentheses is E2010
// naming 'Procedure of object' for a method's, 'Procedure' for a routine's or a static class method's. In a method,
// through Self, in a with statement, an array property, a class property, a record's property alike. dcc64 37.0's lines
// (an AnsiString given to a string, dcc64's W1057 before its E2036, left out). Written for these checks.

type
  TE = (e0, e1);
  TESub = e0..e1;
  TSub = 0..10;
  TSet = set of Byte;
  TRec = record X: Integer; end;
  IFoo = interface end;
  TA = class
  private
    FI: Integer;
    FS: string;
    procedure SetVarI(var V: Integer);
    procedure SetOut(out V: Integer);
    procedure SetVarS(var V: string);
    procedure SetIdxVar(I: Integer; var V: Integer);
    class procedure CSetVar(var V: Integer); static;
    function GetI: Integer;
    class function CGet: Integer;
    class function SGet: Integer; static;
    procedure SetVarR(var V: TRec);
    procedure SetVarC(var V: Char);
    procedure SetVarD(var V: Double);
    procedure SetVarV(var V: Variant);
    procedure SetVarB(var V: Byte);
    procedure SetVarSet(var V: TSet);
    procedure SetVarP(var V: Pointer);
    procedure SetVarO(var V: TObject);
    procedure SetVarU(var V: IInterface);
    procedure SetVarE(var V: TE);
    procedure SetVarESub(var V: TESub);
    procedure SetVarSub(var V: TSub);
    procedure SetVarCard(var V: Cardinal);
    procedure SetVarW(var V: WideString);
    procedure SetVarBool(var V: Boolean);
    procedure SetVarDA(var V: TArray<Integer>);
  public
    property P1: Integer write SetVarI;
    property P2: Integer write SetOut;
    property P3: string write SetVarS;
    property P4[I: Integer]: Integer write SetIdxVar;
    property P5: Integer read GetI write SetVarI;
    class property P6: Integer write CSetVar;
    property PR: TRec write SetVarR;
    property PC: Char write SetVarC;
    property PD: Double write SetVarD;
    property PV: Variant write SetVarV;
    property PB: Byte write SetVarB;
    property PSet: TSet write SetVarSet;
    property PP: Pointer write SetVarP;
    property PO: TObject write SetVarO;
    property PU: IInterface write SetVarU;
    property PE: TE write SetVarE;
    property PESub: TESub write SetVarESub;
    property PSub: TSub write SetVarSub;
    property PCard: Cardinal write SetVarCard;
    property PW: WideString write SetVarW;
    property PBool: Boolean write SetVarBool;
    property PDA: TArray<Integer> write SetVarDA;
    property FIP: Integer read FI write FI;
    property FSP: string read FS;
    procedure M;
  end;
  TR = record
    procedure SetVarI(var V: Integer);
    property R1: Integer write SetVarI;
  end;

procedure TA.SetVarI(var V: Integer); begin end;
procedure TA.SetOut(out V: Integer); begin end;
procedure TA.SetVarS(var V: string); begin end;
procedure TA.SetIdxVar(I: Integer; var V: Integer); begin end;
class procedure TA.CSetVar(var V: Integer); begin end;
function TA.GetI: Integer; begin Result := 0; end;
class function TA.CGet: Integer; begin Result := 0; end;
class function TA.SGet: Integer; begin Result := 0; end;
function FuncI: Integer; begin Result := 0; end;
procedure TA.SetVarR(var V: TRec); begin end;
procedure TA.SetVarC(var V: Char); begin end;
procedure TA.SetVarD(var V: Double); begin end;
procedure TA.SetVarV(var V: Variant); begin end;
procedure TA.SetVarB(var V: Byte); begin end;
procedure TA.SetVarSet(var V: TSet); begin end;
procedure TA.SetVarP(var V: Pointer); begin end;
procedure TA.SetVarO(var V: TObject); begin end;
procedure TA.SetVarU(var V: IInterface); begin end;
procedure TA.SetVarE(var V: TE); begin end;
procedure TA.SetVarESub(var V: TESub); begin end;
procedure TA.SetVarSub(var V: TSub); begin end;
procedure TA.SetVarCard(var V: Cardinal); begin end;
procedure TA.SetVarW(var V: WideString); begin end;
procedure TA.SetVarBool(var V: Boolean); begin end;
procedure TA.SetVarDA(var V: TArray<Integer>); begin end;

procedure TA.M;
var I: Integer;
begin
  P1 := 1;
  P1 := I;
  Self.P1 := 2;
end;

procedure TR.SetVarI(var V: Integer); begin end;

const
  CI = 5;
  CS = 'abc';
  CC = 'x';
  CSet = [1, 2];
  TCI: Integer = 7;

procedure Params(const CI: Integer; const CS: string; X: Integer; var VI: Integer; out OI: Integer);
var A: TA;
begin
  A.P1 := CI;
  A.P3 := CS;
  A.P1 := X;
  A.P1 := VI;
  A.P1 := OI;
end;

var
  A: TA;
  I: Integer;
  S: string;
  R: TR;
  Rec: TRec;
  C: Char;
  D: Double;
  B: Byte;
  P: ^Integer;
  Ptr: Pointer;
  Arr: array[0..1] of Integer;
  W: Word;
  Card: Cardinal;
  I64: Int64;
  O: TObject;
  F: IFoo;
  E: TE;
  ES: TESub;
  Sub: TSub;
  WS: WideString;
  Bo: Boolean;
  DA: TArray<Integer>;
begin
  A.P1 := 1;
  A.P1 := I;
  A.P1 := I + 1;
  A.P2 := 1;
  A.P2 := I;
  A.P3 := 'a';
  A.P3 := S;
  A.P4[0] := 1;
  A.P4[0] := I;
  A.P5 := 1;
  A.P5 := A.P5;
  TA.P6 := 1;
  TA.P6 := I;
  R.R1 := 1;
  R.R1 := I;
  with A do P1 := 3;
  A.P1 := 'a';
  A.P1 := Missing;
  A.P1   :=    1;
  A.P1 := CI;
  A.P1 := TCI;
  A.P1 := A.FIP;
  A.P1 := A.GetI;
  A.P1 := A.GetI();
  A.P1 := FuncI;
  A.P1 := FuncI();
  A.P1 := TA.CGet;
  A.P1 := TA.SGet;
  A.P1 := Arr[0];
  A.P1 := P^;
  A.P1 := Integer(W);
  A.P1 := Integer(Card);
  A.P1 := B;
  A.P1 := Card;
  A.P1 := (I);
  A.P1 := -I;
  A.P3 := CS;
  A.P3 := S + S;
  A.P3 := 'a' + 'b';
  A.P3 := '';
  A.P3 := #65;
  A.P3 := CC;
  A.P3 := C;
  A.P3 := A.FSP;
  A.P3 := WS;
  A.PC := 'x';
  A.PC := #65;
  A.PC := C;
  A.PD := 1.5;
  A.PD := I;
  A.PD := D;
  A.PD := I64;
  A.PV := 1;
  A.PV := 'a';
  A.PV := I;
  A.PR := Default(TRec);
  A.PR := Rec;
  A.PB := Byte(I);
  A.PSet := [1, 2];
  A.PSet := CSet;
  A.PSet := [];
  A.PSet := [I];
  A.PP := nil;
  A.PP := @I;
  A.PP := O;
  A.PP := Ptr;
  A.PO := nil;
  A.PO := O;
  A.PO := A;
  A.PO := Ptr;
  A.PU := F;
  A.PE := E;
  A.PE := e0;
  A.PESub := ES;
  A.PSub := B;
  A.PSub := Sub;
  A.P1 := Sub;
  A.PCard := I;
  A.PW := S;
  A.PW := WS;
  A.PBool := Bo;
  A.PBool := True;
  A.PDA := DA;
  A.P1 := 1;  A.P1 := 2;
  A.P1 := 1; I := Missing1;
  A.P1 := 1;     I := Missing2;
end.
