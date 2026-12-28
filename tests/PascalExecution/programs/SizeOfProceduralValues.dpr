program SizeOfProceduralValues;
{ SizeOf of a procedural value (TO-DO-PAS "Native Pascal: SizeOf of a Procedural Variable Read as a Call, as dcc64"): dcc64
  37.0 reads the value as its call and gives the size of the call's result, 0 for a procedure's, without calling it, where
  it would call the value in an expression: a variable, a parameter, a local, a field, an element, a pointer's target, a
  property (an array property's too), a typecast and a method's result named through a value of a plain procedural type or
  of a method pointer type; a reference to a routine only where a name reads it (a variable, a parameter, a field named
  bare or through a with statement, a global named through its unit), not a field named through a value, an element, a
  pointer's target, a property or a typecast; none named through its type (a class var, a class property) nor a default
  array property's value. A routine's name is its call too. A function of default parameters only is called, there and in
  expressions and statements. The types' sizes are their own. Written for these checks; dcc64 37.0's output at -O0 and
  -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TProc0 = procedure;
  TFuncI64 = function: Int64;
  TFuncB = function: Byte;
  TFuncW = function: Word;
  TFuncS = function: string;
  TFuncSS = function: ShortString;
  TTriple = record
    A, B, C: Integer;
  end;
  TFuncR = function: TTriple;
  TFuncP = function: TProc0;
  TMeth0 = procedure of object;
  TMethW = function: Word of object;
  TMethR = function: TTriple of object;
  TRef0 = reference to procedure;
  TRefI = reference to function: Integer;
  TRefB = reference to function: Byte;
  TFuncDef = function(X: Integer = 5): Word;
  TMethDef = function(const S: string = 'ab'): Integer of object;
  TRefDef = reference to function(X: Integer = 7): Integer;
  TProcDef = procedure(X: Integer = 9);
  TBoolDef = function(X: Integer = 0): Boolean;
  TPair = array[0..2] of Word;
  TFuncPair = function: TPair;
  PFuncW = ^TFuncW;
  PRefI = ^TRefI;

  THolder = class
  private
    FFuncB: TFuncB;
    FMethW: TMethW;
    FRefI: TRefI;
    FRefB: TRefB;
    FFuncW: TFuncW;
    FProc: TProc0;
    class var FClassW: TFuncW;
    function GetFuncB: TFuncB;
    function GetRefI: TRefI;
    function GetItem(I: Integer): TFuncW;
    function GetMeth(I: Integer): TMethW;
    function GetProc(I: Integer): TProc0;
  public
    class var ClassW: TFuncW;
    class var ClassR: TRefB;
    property FuncB: TFuncB read FFuncB;
    property GetterB: TFuncB read GetFuncB;
    property RefI: TRefI read FRefI;
    property Items[I: Integer]: TFuncW read GetItem; default;
    property Meths[I: Integer]: TMethW read GetMeth;
    property Procs[I: Integer]: TProc0 read GetProc;
    class property ClassPropW: TFuncW read FClassW;
    function Two: Word;
    procedure Nothing;
    function Big: Int64;
    class function ClassB: Byte;
    class procedure ClassNothing;
    function Len(const S: string): Integer;
    procedure Show;
    class procedure ClassShow;
  end;

  THolderRec = record
    FuncW: TFuncW;
    Proc: TProc0;
    RefI: TRefI;
    RefB: TRefB;
    procedure Show;
  end;

  TCls = class of THolder;

  TGen<T> = class
    Own: TFunc<T>;
    class function Size(const G: TFunc<T>): Integer;
    function OwnSize: Integer;
  end;

var
  Log: string;

function THolder.GetFuncB: TFuncB; begin Log := Log + ' GetFuncB'; Result := FFuncB; end;
function THolder.GetRefI: TRefI; begin Log := Log + ' GetRefI'; Result := FRefI; end;
function THolder.GetItem(I: Integer): TFuncW; begin Log := Log + ' GetItem' + IntToStr(I); Result := FFuncW; end;
function THolder.GetMeth(I: Integer): TMethW; begin Log := Log + ' GetMeth' + IntToStr(I); Result := Two; end;
function THolder.GetProc(I: Integer): TProc0; begin Log := Log + ' GetProc' + IntToStr(I); Result := FProc; end;
function THolder.Two: Word; begin Log := Log + ' Two'; Result := 2; end;
procedure THolder.Nothing; begin Log := Log + ' Nothing'; end;
function THolder.Big: Int64; begin Log := Log + ' Big'; Result := 3; end;
class function THolder.ClassB: Byte; begin Log := Log + ' ClassB'; Result := 1; end;
class procedure THolder.ClassNothing; begin Log := Log + ' ClassNothing'; end;
function THolder.Len(const S: string): Integer; begin Log := Log + ' Len'; Result := Length(S); end;

procedure THolder.Show;
begin
  WriteLn('In a method: ', SizeOf(FFuncB), ' ', SizeOf(FMethW), ' ', SizeOf(FRefI), ' ', SizeOf(FRefB), ' ', SizeOf(Self.FRefI), ' ',
    SizeOf(Self.FRefB), ' ', SizeOf(GetFuncB), ' ', SizeOf(Self.GetFuncB), ' ', SizeOf(GetRefI), ' ', SizeOf(ClassW), ' ',
    SizeOf(ClassR), ' ', SizeOf(Items[0]), ' ', SizeOf(Self.Items[0]), ' ', SizeOf(Self[0]), ' ', SizeOf(Meths[0]), ' ', SizeOf(ClassPropW));
end;

class procedure THolder.ClassShow;
begin
  WriteLn('In a class method: ', SizeOf(ClassW), ' ', SizeOf(ClassR), ' ', SizeOf(Self.ClassR), ' ', SizeOf(ClassPropW));
end;

procedure THolderRec.Show;
begin
  WriteLn('In a record method: ', SizeOf(FuncW), ' ', SizeOf(Proc), ' ', SizeOf(RefI), ' ', SizeOf(RefB), ' ', SizeOf(Self.RefB), ' ', SizeOf(Self.FuncW));
end;

class function TGen<T>.Size(const G: TFunc<T>): Integer;
var
  L: TFunc<T>;
begin
  L := G;
  Result := SizeOf(G) * 100 + SizeOf(L);
end;

function TGen<T>.OwnSize: Integer;
begin
  Result := SizeOf(Own);
end;

function F64: Int64; begin Log := Log + ' F64'; Result := 1; end;
function FByte: Byte; begin Log := Log + ' FByte'; Result := 1; end;
function FWord: Word; begin Log := Log + ' FWord'; Result := 3; end;
procedure P0; begin Log := Log + ' P0'; end;
function FStr: string; begin Log := Log + ' FStr'; Result := 'x'; end;
function FShort: ShortString; begin Log := Log + ' FShort'; Result := 'x'; end;
function FTriple: TTriple; begin Log := Log + ' FTriple'; Result.A := 1; Result.B := 2; Result.C := 3; end;
function FProc: TProc0; begin Log := Log + ' FProc'; Result := P0; end;
function FDefault(X: Integer = 5): Word; begin Log := Log + ' FDefault'; Result := X; end;
function FGiven(X: Integer): Word; begin Log := Log + ' FGiven'; Result := X; end;
function BGiven(X: Integer): Boolean; begin Log := Log + ' BGiven'; Result := X = 0; end;
procedure PGiven(X: Integer); begin Log := Log + ' PGiven' + IntToStr(X); end;
function Over: Byte; overload; begin Result := 1; end;
function Over(X: Integer): Word; overload; begin Result := X; end;
function GetRef: TRefI; begin Result := nil; end;
function GetFunc: TFuncB; begin Result := nil; end;

const
  TypedW: TFuncW = FWord;

var
  ProcVar: TProc0;
  FuncI64: TFuncI64;
  FuncB: TFuncB;
  FuncW: TFuncW;
  FuncS: TFuncS;
  FuncSS: TFuncSS;
  FuncR: TFuncR;
  FuncP: TFuncP;
  Meth0: TMeth0;
  MethW: TMethW;
  MethR: TMethR;
  Ref0: TRef0;
  RefI: TRefI;
  RefB: TRefB;
  FuncDef: TFuncDef;
  MethDef: TMethDef;
  RefDef: TRefDef;
  ProcDef: TProcDef;
  BoolDef: TBoolDef;
  FuncPair: TFuncPair;
  FuncInt: TFunc<Integer>;
  ProcNone: TProc;
  Holder: THolder;
  HolderRec: THolderRec;
  Cls: TCls;
  FuncArray: array[0..1] of TFuncW;
  DynFuncs: array of TFuncB;
  Refs: array[0..1] of TRefB;
  PtrW: PFuncW;
  PtrR: PRefI;
  Holders: array[0..0] of THolder;
  Raw: Pointer;

const
  SizeOfFuncW = SizeOf(FuncW);
  SizeOfRefB = SizeOf(RefB);

procedure Params(P: TFuncW; const C: TFuncW; var V: TFuncW; R: TRefB; const CR: TRefB; var VR: TRefB; M: TMethW; out O: TRefB);
var
  L: TRefB;
  LW: TFuncW;
  procedure Inner;
  begin
    WriteLn('Outer locals: ', SizeOf(L), ' ', SizeOf(LW));
  end;
begin
  L := R;
  LW := P;
  WriteLn('Parameters: ', SizeOf(P), ' ', SizeOf(C), ' ', SizeOf(V), ' ', SizeOf(R), ' ', SizeOf(CR), ' ', SizeOf(VR), ' ', SizeOf(M), ' ', SizeOf(O));
  WriteLn('Locals: ', SizeOf(L), ' ', SizeOf(LW));
  Inner;
  O := nil;
end;

procedure Run;
var
  W: Word;
  I: Integer;
begin
  Holder := THolder.Create;
  Holder.FFuncW := FWord;
  Holder.FProc := P0;
  Holders[0] := Holder;
  Cls := THolder;
  FuncW := FWord;
  RefB := function: Byte begin Result := 4; end;
  WriteLn('Variables: ', SizeOf(ProcVar), ' ', SizeOf(FuncI64), ' ', SizeOf(FuncB), ' ', SizeOf(FuncW), ' ', SizeOf(FuncS), ' ',
    SizeOf(FuncSS), ' ', SizeOf(FuncR), ' ', SizeOf(FuncP), ' ', SizeOf(FuncPair));
  WriteLn('Method pointers: ', SizeOf(Meth0), ' ', SizeOf(MethW), ' ', SizeOf(MethR));
  WriteLn('References: ', SizeOf(Ref0), ' ', SizeOf(RefI), ' ', SizeOf(RefB), ' ', SizeOf(FuncInt), ' ', SizeOf(ProcNone));
  WriteLn('Defaults: ', SizeOf(FuncDef), ' ', SizeOf(MethDef), ' ', SizeOf(RefDef), ' ', SizeOf(ProcDef), ' ', SizeOf(BoolDef));
  WriteLn('Types: ', SizeOf(TProc0), ' ', SizeOf(TFuncB), ' ', SizeOf(TRefI), ' ', SizeOf(TRef0), ' ', SizeOf(TFunc<Integer>));
  WriteLn('Calls: ', SizeOf(FuncB()), ' ', SizeOf(FuncW()), ' ', SizeOf(FuncR()), ' ', SizeOf(MethW()), ' ', SizeOf(RefI()), ' ', SizeOf(FuncDef()));
  WriteLn('Addresses: ', SizeOf(@FuncB), ' ', SizeOf(@ProcVar), ' ', SizeOf(@MethW), ' ', SizeOf(@RefI), ' ', SizeOf(Addr(FuncB)));
  WriteLn('Parenthesized: ', SizeOf((FuncB)), ' ', SizeOf((ProcVar)), ' ', SizeOf((MethW)), ' ', SizeOf((RefI)));
  WriteLn('Constants: ', SizeOfFuncW, ' ', SizeOfRefB, ' ', SizeOf(TypedW));
  WriteLn('Class fields: ', SizeOf(Holder.FFuncB), ' ', SizeOf(Holder.FMethW), ' ', SizeOf(Holder.FRefI), ' ', SizeOf(Holder.FRefB));
  WriteLn('Record fields: ', SizeOf(HolderRec.FuncW), ' ', SizeOf(HolderRec.Proc), ' ', SizeOf(HolderRec.RefI), ' ', SizeOf(HolderRec.RefB));
  with HolderRec do WriteLn('With: ', SizeOf(FuncW), ' ', SizeOf(Proc), ' ', SizeOf(RefB));
  WriteLn('Elements: ', SizeOf(FuncArray[0]), ' ', SizeOf(DynFuncs[0]), ' ', SizeOf(Refs[0]), ' ', SizeOf(PtrW^), ' ', SizeOf(PtrR^));
  WriteLn('Properties: ', SizeOf(Holder.FuncB), ' ', SizeOf(Holder.GetterB), ' ', SizeOf(Holder.RefI), ' ', SizeOf(Holder.Items[0]), ' ',
    SizeOf(Holder.Meths[0]), ' ', SizeOf(Holder.Procs[0]), ' ', SizeOf(Holder[0]), ' ', SizeOf(Holders[0][0]));
  WriteLn('Class vars: ', SizeOf(THolder.ClassW), ' ', SizeOf(Holder.ClassW), ' ', SizeOf(Cls.ClassW), ' ', SizeOf(THolder.ClassR), ' ',
    SizeOf(Holder.ClassR), ' ', SizeOf(THolder.ClassPropW), ' ', SizeOf(Holder.ClassPropW), ' ', SizeOf(Cls.ClassPropW));
  WriteLn('Unit: ', SizeOf(SizeOfProceduralValues.RefI), ' ', SizeOf(SizeOfProceduralValues.FuncW));
  WriteLn('Casts: ', SizeOf(TFuncW(Raw)), ' ', SizeOf(TRefI(Raw)), ' ', SizeOf(TFuncB(FuncW)), ' ', SizeOf(Pointer(FuncW)));
  WriteLn('Routines: ', SizeOf(F64), ' ', SizeOf(FByte), ' ', SizeOf(FWord), ' ', SizeOf(P0), ' ', SizeOf(FStr), ' ', SizeOf(FShort), ' ',
    SizeOf(FTriple), ' ', SizeOf(FProc), ' ', SizeOf(FDefault), ' ', SizeOf(Over));
  WriteLn('Routine calls: ', SizeOf(F64()), ' ', SizeOf(FByte()), ' ', SizeOf(FTriple()), ' ', SizeOf(FDefault()));
  WriteLn('Methods: ', SizeOf(Holder.Two), ' ', SizeOf(Holder.Nothing), ' ', SizeOf(Holder.Big), ' ', SizeOf(Holder.Two()), ' ',
    SizeOf(THolder.ClassB), ' ', SizeOf(THolder.ClassNothing));
  WriteLn('Results: ', SizeOf(GetRef), ' ', SizeOf(GetFunc), ' ', SizeOf(Holder.GetFuncB), ' ', SizeOf(Holder.GetRefI), ' ',
    SizeOf(Holder.GetFuncB()), ' ', SizeOf(Holder.GetRefI()));
  WriteLn('Generic: ', TGen<Byte>.Size(nil), ' ', TGen<Int64>.Size(nil), ' ', TGen<string>.Size(nil), ' ', TGen<ShortString>.Size(nil));
  with TGen<Word>.Create do
  begin
    WriteLn('Generic field: ', OwnSize);
    Free;
  end;
  case 2 of
    SizeOf(FuncW): WriteLn('Case: Word');
  end;
  Holder.Show;
  THolder.ClassShow;
  HolderRec.Show;
  Params(FuncW, FuncW, FuncW, RefB, RefB, RefB, Holder.FMethW, RefB);
  WriteLn('Not called: [', Log, ']');
  Log := '';
  FuncDef := FGiven;
  MethDef := Holder.Len;
  RefDef := function(X: Integer): Integer begin Result := X * 2; end;
  ProcDef := PGiven;
  BoolDef := BGiven;
  W := FuncDef;
  WriteLn('Default values: ', W, ' ', FuncDef + 1, ' ', MethDef, ' ', RefDef);
  if BoolDef then WriteLn('Default condition');
  I := MethDef * 10;
  WriteLn('Default product: ', I);
  ProcDef;
  FuncDef;
  WriteLn('Default calls: [', Log, ']');
  Log := '';
  W := Holder.Items[4];
  WriteLn('Array property: ', W, ' ', Holder.Meths[5] + 1, ' ', Holder.Items[6] * 2, ' ', Holder.Items[7]());
  Holder.Procs[8];
  Holder.Items[9];
  WriteLn('Array property calls: [', Log, ']');
  Holder.Free;
end;

begin
  Run;
end.

(* Output:
Variables: 0 8 1 2 8 256 12 8 6
Method pointers: 0 2 12
References: 0 4 1 4 0
Defaults: 2 4 4 0 1
Types: 8 8 8 8 8
Calls: 1 2 12 2 4 2
Addresses: 8 8 8 8 8
Parenthesized: 1 0 2 4
Constants: 2 1 2
Class fields: 1 2 8 8
Record fields: 2 0 8 8
With: 2 0 1
Elements: 2 1 8 2 8
Properties: 1 1 8 2 2 0 8 8
Class vars: 8 2 2 8 8 8 2 2
Unit: 4 2
Casts: 2 8 1 8
Routines: 8 1 2 0 8 256 12 8 2 1
Routine calls: 8 1 12 2
Methods: 2 0 8 2 1 0
Results: 8 8 1 8 1 8
Generic: 101 808 808 25856
Generic field: 2
Case: Word
In a method: 1 2 4 1 8 8 8 1 8 2 1 2 2 8 2 2
In a class method: 2 1 8 2
In a record method: 2 0 4 1 8 2
Parameters: 2 2 2 1 1 1 2 1
Locals: 1 2
Outer locals: 1 2
Not called: []
Default values: 5 6 2 14
Default condition
Default product: 20
Default calls: [ FGiven FGiven Len BGiven Len PGiven9 FGiven]
Array property: 3 3 6 3
Array property calls: [ GetItem4 FWord GetMeth5 Two GetItem6 FWord GetItem7 FWord GetProc8 P0 GetItem9 FWord]
*)
