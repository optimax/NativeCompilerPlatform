program ParametersFinalized;
{ The order in which a routine's value parameters are finalized, as dcc64 37.0 finalizes them, which npas did not until
  TO-DO-PAS "Native Pascal: Value Parameters Finalized in dcc64's Order": after the locals, the parameters the routine
  copies (a record, an old-style object, a static array, a variant, a managed record, a value open array's elements)
  from the last, each record's fields from the last, a static array's and an open array's elements from the first; then
  those it holds (an interface, a dynamic array, an anonymous method) from the first. A parameter the routine never
  names is neither copied nor counted, a managed record's not initialized, assigned or finalized; a const or var one is
  the caller's. A variable an anonymous method captures goes with its frame, which the routine gives up after its
  managed records, before its other locals, so that it is released with the last delegate holding it; one a nested
  routine alone uses is released after the copied parameters, before those the routine holds. Methods, class methods,
  constructors, functions, nested routines, Exit and an exception leaving the routine too. Each value is made in a pool
  and given to its parameter or local, the pool cleared before the routine ends, so that only it holds it then. Written
  for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  TProc0 = procedure;
  TRef = reference to procedure;

  TNoisy = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TCounter = class(TObject, IInterface)
    FName: string;
    FCount: Integer;
    constructor Create(const AName: string);
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TRec = record
    I: IInterface;
  end;

  TRec2 = record
    I1, I2: IInterface;
  end;

  TPlain2 = object
    I: IInterface;
    X: Int64;
  end;

  TVirt2 = object
    I: IInterface;
    X: Int64;
    constructor Init;
    procedure V; virtual;
  end;

  TMan = record
    N: string;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

  TArr2 = array[0..1] of IInterface;
  TIntfs = array of IInterface;
  TRecs = array of TRec2;

  TC = class
    procedure M(A: IInterface; B: TRec; C: IInterface; D: TRec);
    class procedure CM(A: TRec; B: IInterface; C: TRec);
    constructor Create(A: TRec; B: TRec);
  end;

var
  Pool: array[0..7] of IInterface;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

destructor TNoisy.Destroy;
begin
  Writeln('  release ', FName);
  inherited;
end;

constructor TCounter.Create(const AName: string);
begin
  FName := AName;
end;

function TCounter.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  Result := E_NOINTERFACE;
end;

function TCounter._AddRef: Integer;
begin
  Inc(FCount);
  Writeln('  addref ', FName, ' ', FCount);
  Result := FCount;
end;

function TCounter._Release: Integer;
begin
  Dec(FCount);
  Writeln('  release ', FName, ' ', FCount);
  Result := FCount;
end;

constructor TVirt2.Init;
begin
end;

procedure TVirt2.V;
begin
end;

class operator TMan.Initialize(out R: TMan);
begin
  R.N := '';
end;

class operator TMan.Finalize(var R: TMan);
begin
  if R.N <> '' then Writeln('  finalize ', R.N);
end;

procedure Make(const Names: array of string);
var
  K: Integer;
begin
  for K := 0 to High(Names) do Pool[K] := TNoisy.Create(Names[K]);
end;

procedure Drop;
var
  K: Integer;
begin
  for K := 0 to High(Pool) do Pool[K] := nil;
end;

procedure Run(const Name: string; P: TProc0);
begin
  Writeln(Name);
  P;
end;

procedure Call(P: TRef);
begin
  P;
end;

procedure Intfs(A: IInterface; B: IInterface; C: IInterface);
begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; B := Pool[1]; C := Pool[2];
  Drop;
end;

procedure Mixed(A: IInterface; B: TRec; C: IInterface; D: TRec);
begin
  Make(['A', 'B', 'C', 'D']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2]; D.I := Pool[3];
  Drop;
end;

procedure Recs(A: TRec; B: TRec2; C: TRec);
begin
  Make(['A', 'B1', 'B2', 'C']);
  A.I := Pool[0]; B.I1 := Pool[1]; B.I2 := Pool[2]; C.I := Pool[3];
  Drop;
end;

procedure Dyns(A: TIntfs; B: TRec; C: TIntfs);
begin
  Make(['A0', 'B', 'C0']);
  SetLength(A, 1); A[0] := Pool[0]; B.I := Pool[1]; SetLength(C, 1); C[0] := Pool[2];
  Drop;
end;

procedure RecArrays(A: TRecs; B: TRec; C: TRecs);
begin
  Make(['A0', 'B', 'C0']);
  SetLength(A, 1); A[0].I1 := Pool[0]; B.I := Pool[1]; SetLength(C, 1); C[0].I1 := Pool[2];
  Drop;
end;

procedure Vars(A: IInterface; B: Variant; C: IInterface; D: Variant);
begin
  Make(['A', 'B', 'C', 'D']);
  A := Pool[0]; B := Pool[1]; C := Pool[2]; D := Pool[3];
  Drop;
end;

procedure Mans(A: TRec; B: TMan; C: TRec; D: TMan; E: TRec);
begin
  Make(['A', 'C', 'E']);
  A.I := Pool[0]; B.N := 'B'; C.I := Pool[1]; D.N := 'D'; E.I := Pool[2];
  Drop;
end;

procedure UnnamedMan(A: TRec; M: TMan; B: TRec);
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure Objects(A: TPlain2; B: TVirt2; C: TPlain2; D: TVirt2);
var
  L: TPlain2;
begin
  Make(['A', 'B', 'C', 'D', 'L']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; D.I := Pool[3]; L.I := Pool[4];
  Drop;
end;

procedure Arrays(A: IInterface; B: TArr2; C: IInterface; D: TArr2);
begin
  Make(['A', 'B0', 'B1', 'C', 'D0', 'D1']);
  A := Pool[0]; B[0] := Pool[1]; B[1] := Pool[2]; C := Pool[3]; D[0] := Pool[4]; D[1] := Pool[5];
  Drop;
end;

procedure Opens(A: TRec; B: array of IInterface; C: array of IInterface);
begin
  Make(['A', 'B0', 'B1', 'C0', 'C1']);
  A.I := Pool[0]; B[0] := Pool[1]; B[1] := Pool[2]; C[0] := Pool[3]; C[1] := Pool[4];
  Drop;
end;

procedure Strings(S: string; A: IInterface; T: string; B: TRec; U: string);
begin
  Make(['A', 'B']);
  A := Pool[0]; B.I := Pool[1]; S := 'x'; T := 'y'; U := 'z';
  Drop;
end;

procedure WithLocals(A: IInterface; B: TRec);
var
  L1: IInterface;
  L2: TRec;
  L3: TMan;
begin
  Make(['A', 'B', 'L1', 'L2']);
  A := Pool[0]; B.I := Pool[1]; L1 := Pool[2]; L2.I := Pool[3]; L3.N := 'L3';
  Drop;
end;

procedure ConstVar(const A: IInterface; var B: TRec; C: TRec; const D: TRec; E: IInterface);
begin
  Make(['C', 'E']);
  C.I := Pool[0]; E := Pool[1];
  Drop;
end;

procedure Raises(A: IInterface; B: TRec; C: IInterface);
var
  L: IInterface;
begin
  Make(['A', 'B', 'C', 'L']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2]; L := Pool[3];
  Drop;
  raise Exception.Create('raised');
end;

procedure ExitEarly(A: TRec; B: IInterface; C: TRec);
begin
  Make(['A', 'B', 'C']);
  A.I := Pool[0]; B := Pool[1]; C.I := Pool[2];
  Drop;
  if B <> nil then Exit;
  Writeln('not reached');
end;

function Func(A: IInterface; B: TRec): Integer;
begin
  Make(['A', 'B']);
  A := Pool[0]; B.I := Pool[1];
  Drop;
  Result := 1;
end;

procedure TC.M(A: IInterface; B: TRec; C: IInterface; D: TRec);
begin
  Make(['A', 'B', 'C', 'D']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2]; D.I := Pool[3];
  Drop;
end;

class procedure TC.CM(A: TRec; B: IInterface; C: TRec);
begin
  Make(['A', 'B', 'C']);
  A.I := Pool[0]; B := Pool[1]; C.I := Pool[2];
  Drop;
end;

constructor TC.Create(A: TRec; B: TRec);
begin
  Make(['A', 'B']);
  A.I := Pool[0]; B.I := Pool[1];
  Drop;
end;

procedure Outer(A: IInterface; B: IInterface);

  procedure Inner(X: IInterface; Y: TRec; Z: IInterface);
  begin
    Make(['X', 'Y', 'Z']);
    X := Pool[0]; Y.I := Pool[1]; Z := Pool[2];
    Drop;
  end;

begin
  Inner(nil, Default(TRec), nil);
  Writeln('  after Inner');
  Make(['A', 'B']);
  A := Pool[0]; B := Pool[1];
  Drop;
end;

procedure NestedLocal(A: IInterface; B: TRec; C: IInterface);
var
  L1, L2, L3: IInterface;

  procedure Inner;
  begin
    if L2 = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'L1', 'L2', 'L3']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2]; L1 := Pool[3]; L2 := Pool[4]; L3 := Pool[5];
  Drop;
  Inner;
end;

procedure NestedParam(A: TRec; B: TRec; C: TRec);

  procedure Inner;
  begin
    if B.I = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2];
  Drop;
  Inner;
end;

procedure AnonLocal(A: TRec);
var
  L1: TRec;
  P: TRef;
  L2: IInterface;
  L3: TRec;
begin
  Make(['A', 'L1', 'L2', 'L3']);
  A.I := Pool[0]; L1.I := Pool[1]; L2 := Pool[2]; L3.I := Pool[3];
  Drop;
  P := procedure begin if L2 = nil then Writeln('nil'); end;
  P;
end;

procedure AnonTwo(A: TRec);
var
  L1: IInterface;
  P: TRef;
  L2: IInterface;
  Q: TRef;
  L3: IInterface;
begin
  Make(['A', 'L1', 'L2', 'L3']);
  A.I := Pool[0]; L1 := Pool[1]; L2 := Pool[2]; L3 := Pool[3];
  Drop;
  P := procedure begin if L2 = nil then Writeln('nil'); end;
  Q := procedure begin if L3 = nil then Writeln('nil'); end;
end;

procedure AnonUnstored(A: IInterface; B: TRec);
var
  L1: TRec;
  L2: IInterface;
  L3: TMan;
begin
  Make(['A', 'B', 'L1', 'L2']);
  A := Pool[0]; B.I := Pool[1]; L1.I := Pool[2]; L2 := Pool[3]; L3.N := 'L3';
  Drop;
  Call(procedure begin if L2 = nil then Writeln('nil'); end);
  Writeln('  called');
end;

procedure AnonParams(A: IInterface; B: IInterface; C: TRec; D: TRec; E: TRec);
var
  P: TRef;
  L: IInterface;
begin
  Make(['A', 'B', 'C', 'D', 'E', 'L']);
  A := Pool[0]; B := Pool[1]; C.I := Pool[2]; D.I := Pool[3]; E.I := Pool[4]; L := Pool[5];
  Drop;
  P := procedure begin if (B = nil) or (D.I = nil) then Writeln('nil'); end;
  P;
end;

procedure AnonRaise(A: TRec; B: TRec);
var
  L: IInterface;
  P: TRef;
begin
  Make(['A', 'B', 'L']);
  A.I := Pool[0]; B.I := Pool[1]; L := Pool[2];
  Drop;
  P := procedure begin if A.I = nil then Writeln('nil'); end;
  raise Exception.Create('raised');
end;

procedure Look(const R: TRec; const R2: TRec2);
begin
  Writeln('  look');
end;

procedure Passed(A: TRec; B: IInterface; C: TRec2);
begin
  Look(A, C);
  if B = nil then Writeln('nil');
end;

procedure Cleared(A: TRec; B: IInterface; C: TRec2);
begin
  A.I := nil;
  C.I2 := nil;
  B := nil;
  Writeln('  cleared');
end;

procedure Copied(A: TRec; B: IInterface; C: TRec2);
var
  L: TRec;
begin
  L := A;
  Writeln('  copied');
end;

procedure Unnamed(A: TRec; B: IInterface; C: TRec2);
begin
  Writeln('  unnamed');
end;

procedure CallIntfs; begin Intfs(nil, nil, nil); Writeln('  after'); end;
procedure CallMixed; begin Mixed(nil, Default(TRec), nil, Default(TRec)); Writeln('  after'); end;
procedure CallRecs; begin Recs(Default(TRec), Default(TRec2), Default(TRec)); Writeln('  after'); end;
procedure CallDyns; begin Dyns(nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallRecArrays; begin RecArrays(nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallVars; begin Vars(nil, Unassigned, nil, Unassigned); Writeln('  after'); end;
procedure CallMans; var M: TMan; begin Mans(Default(TRec), M, Default(TRec), M, Default(TRec)); Writeln('  after'); end;
procedure CallUnnamedMan; var M: TMan; begin M.N := 'M'; UnnamedMan(Default(TRec), M, Default(TRec)); Writeln('  after'); M.N := ''; end;
procedure CallObjects; var A, C: TPlain2; B, D: TVirt2; begin B.Init; D.Init; Objects(A, B, C, D); Writeln('  after'); end;
procedure CallArrays; var A: TArr2; begin Arrays(nil, A, nil, A); Writeln('  after'); end;
procedure CallOpens; var A: TArr2; begin Opens(Default(TRec), A, A); Writeln('  after'); end;
procedure CallStrings; begin Strings('a', nil, 'b', Default(TRec), 'c'); Writeln('  after'); end;
procedure CallWithLocals; begin WithLocals(nil, Default(TRec)); Writeln('  after'); end;
procedure CallConstVar; var R: TRec; begin ConstVar(nil, R, R, R, nil); Writeln('  after'); end;
procedure CallExitEarly; begin ExitEarly(Default(TRec), nil, Default(TRec)); Writeln('  after'); end;
procedure CallFunc; begin Func(nil, Default(TRec)); Writeln('  after'); end;
procedure CallOuter; begin Outer(nil, nil); Writeln('  after'); end;
procedure CallNestedLocal; begin NestedLocal(nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallNestedParam; begin NestedParam(Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallAnonLocal; begin AnonLocal(Default(TRec)); Writeln('  after'); end;
procedure CallAnonTwo; begin AnonTwo(Default(TRec)); Writeln('  after'); end;
procedure CallAnonUnstored; begin AnonUnstored(nil, Default(TRec)); Writeln('  after'); end;
procedure CallAnonParams; begin AnonParams(nil, nil, Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;

procedure CallRaises;
begin
  try
    Raises(nil, Default(TRec), nil);
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
end;

procedure CallAnonRaise;
begin
  try
    AnonRaise(Default(TRec), Default(TRec));
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
end;

procedure CallMethods;
var
  C: TC;
begin
  C := TC.Create(Default(TRec), Default(TRec));
  Writeln('  made');
  C.M(nil, Default(TRec), nil, Default(TRec));
  Writeln('  after M');
  TC.CM(Default(TRec), nil, Default(TRec));
  Writeln('  after CM');
  C.Free;
end;

procedure CallCounted;
var
  CA, CB, CC: TCounter;
  R: TRec;
  R2: TRec2;
  I: IInterface;
begin
  CA := TCounter.Create('A'); CB := TCounter.Create('B'); CC := TCounter.Create('C');
  R.I := CA; I := CB; R2.I1 := CC;
  Writeln(' Passed');
  Passed(R, I, R2);
  Writeln(' Cleared');
  Cleared(R, I, R2);
  Writeln(' Copied');
  Copied(R, I, R2);
  Writeln(' Unnamed');
  Unnamed(R, I, R2);
  Writeln(' clear');
  R.I := nil; I := nil; R2.I1 := nil;
  CA.Free; CB.Free; CC.Free;
end;

begin
  Run('Intfs', CallIntfs);
  Run('Mixed', CallMixed);
  Run('Recs', CallRecs);
  Run('Dyns', CallDyns);
  Run('RecArrays', CallRecArrays);
  Run('Vars', CallVars);
  Run('Mans', CallMans);
  Run('UnnamedMan', CallUnnamedMan);
  Run('Objects', CallObjects);
  Run('Arrays', CallArrays);
  Run('Opens', CallOpens);
  Run('Strings', CallStrings);
  Run('WithLocals', CallWithLocals);
  Run('ConstVar', CallConstVar);
  Run('Raises', CallRaises);
  Run('ExitEarly', CallExitEarly);
  Run('Func', CallFunc);
  Run('Methods', CallMethods);
  Run('Outer', CallOuter);
  Run('NestedLocal', CallNestedLocal);
  Run('NestedParam', CallNestedParam);
  Run('AnonLocal', CallAnonLocal);
  Run('AnonTwo', CallAnonTwo);
  Run('AnonUnstored', CallAnonUnstored);
  Run('AnonParams', CallAnonParams);
  Run('AnonRaise', CallAnonRaise);
  Run('Counted', CallCounted);
end.

(* Output:
Intfs
  release A
  release B
  release C
  after
Mixed
  release D
  release B
  release A
  release C
  after
Recs
  release C
  release B2
  release B1
  release A
  after
Dyns
  release B
  release A0
  release C0
  after
RecArrays
  release B
  release A0
  release C0
  after
Vars
  release D
  release B
  release A
  release C
  after
Mans
  release E
  finalize D
  release C
  finalize B
  release A
  after
UnnamedMan
  release B
  release A
  after
Objects
  release L
  release D
  release C
  release B
  release A
  after
Arrays
  release D0
  release D1
  release B0
  release B1
  release A
  release C
  after
Opens
  release C0
  release C1
  release B0
  release B1
  release A
  after
Strings
  release B
  release A
  after
WithLocals
  finalize L3
  release L2
  release L1
  release B
  release A
  after
ConstVar
  release C
  release E
  after
Raises
  release L
  release B
  release A
  release C
  caught raised
ExitEarly
  release C
  release A
  release B
  after
Func
  release B
  release A
  after
Methods
  release B
  release A
  made
  release D
  release B
  release A
  release C
  after M
  release C
  release A
  release B
  after CM
Outer
  release Y
  release X
  release Z
  after Inner
  release A
  release B
  after
NestedLocal
  release L3
  release L1
  release B
  release L2
  release A
  release C
  after
NestedParam
  release C
  release A
  release B
  after
AnonLocal
  release L3
  release L2
  release L1
  release A
  after
AnonTwo
  release L2
  release L3
  release L1
  release A
  after
AnonUnstored
  called
  finalize L3
  release L2
  release L1
  release B
  release A
  after
AnonParams
  release L
  release B
  release D
  release E
  release C
  release A
  after
AnonRaise
  release A
  release L
  release B
  caught raised
Counted
  addref A 1
  addref B 1
  addref C 1
 Passed
  addref A 2
  addref B 2
  addref C 2
  look
  release C 1
  release A 1
  release B 1
 Cleared
  addref A 2
  addref B 2
  addref C 2
  release A 1
  release B 1
  cleared
  release C 1
 Copied
  addref A 2
  addref A 3
  copied
  release A 2
  release A 1
 Unnamed
  unnamed
 clear
  release A 0
  release B 0
  release C 0
*)
