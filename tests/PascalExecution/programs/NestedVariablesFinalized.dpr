program NestedVariablesFinalized;
{ The order in which a routine finalizes the locals and the value parameters it copies (a record, a static array, a
  variant) that only its nested routines use, as dcc64 37.0 finalizes them, which npas did not until TO-DO-PAS "Native
  Pascal: A Parameter a Nested Routine Uses Beside an Anonymous Method's Frame": after its other locals and the
  parameters it copies, before those it holds, in the reverse of the order the nested routines first name them, each
  nested routine after those nested in it, siblings in their order; a local holding an object with a table of virtual
  methods with the managed records; and where the routine's anonymous methods capture other variables, still there, not
  with the anonymous methods' frame. A routine nested in another that uses its locals, Exit, and an exception leaving the
  routine too. Each value is made in a pool and given to its parameter or local, the pool cleared before the routine
  ends, so that only it holds it then. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils, Variants;

type
  TProc0 = procedure;
  TRef = reference to procedure;
  TArr2 = array[0..1] of IInterface;

  TNoisy = class(TInterfacedObject)
    FName: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  TRec = record
    I: IInterface;
  end;

  TPlain = object
    I: IInterface;
  end;

  TVirt = object
    I: IInterface;
    procedure V; virtual;
  end;

  TMan = record
    N: string;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

var
  Pool: array[0..11] of IInterface;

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

procedure TVirt.V;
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

procedure BesideAnonymous(A: TRec; B: TRec; C: TRec; D: TRec);
var
  P: TRef;

  procedure Inner;
  begin
    if B.I = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'D']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; D.I := Pool[3];
  Drop;
  Inner;
  P := procedure begin if C.I = nil then Writeln('nil'); end;
end;

procedure LocalsBesideAnonymous(A: TRec; B: TRec);
var
  L1, L2, L3: IInterface;
  P: TRef;

  procedure Inner;
  begin
    if (L2 = nil) or (A.I = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'L1', 'L2', 'L3']);
  A.I := Pool[0]; B.I := Pool[1]; L1 := Pool[2]; L2 := Pool[3]; L3 := Pool[4];
  Drop;
  Inner;
  P := procedure begin if L3 = nil then Writeln('nil'); end;
end;

procedure InterfacesBesideAnonymous(A: IInterface; B: IInterface; C: IInterface; D: TRec; E: IInterface);
var
  P: TRef;
  L: IInterface;

  procedure Inner;
  begin
    if B = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'D', 'E', 'L']);
  A := Pool[0]; B := Pool[1]; C := Pool[2]; D.I := Pool[3]; E := Pool[4]; L := Pool[5];
  Drop;
  Inner;
  P := procedure begin if C = nil then Writeln('nil'); end;
end;

procedure Interleaved(A: IInterface; B: TRec; C: IInterface; D: TRec; E: IInterface; F: TRec);
var
  L1, L2, L3, L4: IInterface;

  procedure Inner;
  begin
    if (D.I = nil) or (L3 = nil) or (C = nil) or (L1 = nil) or (B.I = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'D', 'E', 'F', 'L1', 'L2', 'L3', 'L4']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2]; D.I := Pool[3]; E := Pool[4]; F.I := Pool[5];
  L1 := Pool[6]; L2 := Pool[7]; L3 := Pool[8]; L4 := Pool[9];
  Drop;
  Inner;
end;

procedure Siblings(A: TRec; B: TRec; C: TRec);
var
  L1, L2: IInterface;

  procedure First;
  begin
    if (C.I = nil) or (L1 = nil) then Writeln('nil');
  end;

  procedure Second;
  begin
    if (A.I = nil) or (L2 = nil) or (C.I = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'L1', 'L2']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; L1 := Pool[3]; L2 := Pool[4];
  Drop;
  First; Second;
end;

procedure Deeper(A: TRec; B: TRec; C: TRec);
var
  L1, L2: IInterface;

  procedure Outer1;

    procedure Inner1;
    begin
      if (A.I = nil) or (L2 = nil) then Writeln('nil');
    end;

  begin
    if (C.I = nil) or (L1 = nil) then Writeln('nil');
    Inner1;
  end;

begin
  Make(['A', 'B', 'C', 'L1', 'L2']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; L1 := Pool[3]; L2 := Pool[4];
  Drop;
  Outer1;
end;

procedure NestedOwnLocals(A: TRec);

  procedure Middle(X: TRec; Y: IInterface; Z: TRec);
  var
    M1, M2, M3: IInterface;

    procedure Inner;
    begin
      if (M2 = nil) or (X.I = nil) or (Y = nil) or (A.I = nil) then Writeln('nil');
    end;

  begin
    Make(['X', 'Y', 'Z', 'M1', 'M2', 'M3']);
    X.I := Pool[0]; Y := Pool[1]; Z.I := Pool[2]; M1 := Pool[3]; M2 := Pool[4]; M3 := Pool[5];
    Drop;
    Inner;
  end;

begin
  Make(['A']);
  A.I := Pool[0];
  Drop;
  Middle(Default(TRec), nil, Default(TRec));
  Writeln('  after Middle');
end;

procedure ObjectLocals(A: TRec);
var
  L1: TRec;
  L2: TVirt;
  L3: TMan;
  L4: TPlain;
  L5: IInterface;

  procedure Inner;
  begin
    if (L2.I = nil) or (L4.I = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'L1', 'L2', 'L4', 'L5']);
  A.I := Pool[0]; L1.I := Pool[1]; L2.I := Pool[2]; L3.N := 'L3'; L4.I := Pool[3]; L5 := Pool[4];
  Drop;
  Inner;
end;

procedure Kinds(A: IInterface; B: Variant; C: TArr2; D: TRec; E: IInterface);
var
  L: Variant;

  procedure Inner;
  begin
    if VarIsEmpty(B) or (C[0] = nil) or VarIsEmpty(L) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C0', 'C1', 'D', 'E', 'L']);
  A := Pool[0]; B := Pool[1]; C[0] := Pool[2]; C[1] := Pool[3]; D.I := Pool[4]; E := Pool[5]; L := Pool[6];
  Drop;
  Inner;
end;

procedure Assigned(A: TRec; B: TRec; C: TRec);
var
  L: IInterface;

  procedure Inner;
  begin
    B.I := Pool[1];
    L := Pool[3];
  end;

begin
  Make(['A', 'B', 'C', 'L']);
  A.I := Pool[0]; C.I := Pool[2];
  Inner;
  Drop;
end;

procedure ExitEarly(A: TRec; B: TRec; C: TRec);
var
  L: IInterface;

  procedure Inner;
  begin
    if (L = nil) or (A.I = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'L']);
  A.I := Pool[0]; B.I := Pool[1]; C.I := Pool[2]; L := Pool[3];
  Drop;
  Inner;
  if B.I <> nil then Exit;
  Writeln('not reached');
end;

procedure Raises(A: TRec; B: TRec; C: IInterface);
var
  L1, L2: IInterface;
  P: TRef;

  procedure Inner;
  begin
    if (L1 = nil) or (A.I = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'L1', 'L2']);
  A.I := Pool[0]; B.I := Pool[1]; C := Pool[2]; L1 := Pool[3]; L2 := Pool[4];
  Drop;
  Inner;
  P := procedure begin if L2 = nil then Writeln('nil'); end;
  raise Exception.Create('raised');
end;

function Func(A: TRec; B: TRec): Integer;
var
  L: IInterface;

  procedure Inner;
  begin
    if (A.I = nil) or (L = nil) then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'L']);
  A.I := Pool[0]; B.I := Pool[1]; L := Pool[2];
  Drop;
  Inner;
  Result := 1;
end;

procedure CallBesideAnonymous; begin BesideAnonymous(Default(TRec), Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallLocalsBesideAnonymous; begin LocalsBesideAnonymous(Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallInterfacesBesideAnonymous; begin InterfacesBesideAnonymous(nil, nil, nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallInterleaved; begin Interleaved(nil, Default(TRec), nil, Default(TRec), nil, Default(TRec)); Writeln('  after'); end;
procedure CallSiblings; begin Siblings(Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallDeeper; begin Deeper(Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallNestedOwnLocals; begin NestedOwnLocals(Default(TRec)); Writeln('  after'); end;
procedure CallObjectLocals; begin ObjectLocals(Default(TRec)); Writeln('  after'); end;
procedure CallKinds; var C: TArr2; begin Kinds(nil, Unassigned, C, Default(TRec), nil); Writeln('  after'); end;
procedure CallAssigned; begin Assigned(Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallExitEarly; begin ExitEarly(Default(TRec), Default(TRec), Default(TRec)); Writeln('  after'); end;
procedure CallFunc; begin Func(Default(TRec), Default(TRec)); Writeln('  after'); end;

procedure CallRaises;
begin
  try
    Raises(Default(TRec), Default(TRec), nil);
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
end;

begin
  Run('BesideAnonymous', CallBesideAnonymous);
  Run('LocalsBesideAnonymous', CallLocalsBesideAnonymous);
  Run('InterfacesBesideAnonymous', CallInterfacesBesideAnonymous);
  Run('Interleaved', CallInterleaved);
  Run('Siblings', CallSiblings);
  Run('Deeper', CallDeeper);
  Run('NestedOwnLocals', CallNestedOwnLocals);
  Run('ObjectLocals', CallObjectLocals);
  Run('Kinds', CallKinds);
  Run('Assigned', CallAssigned);
  Run('ExitEarly', CallExitEarly);
  Run('Raises', CallRaises);
  Run('Func', CallFunc);
end.

(* Output:
BesideAnonymous
  release C
  release D
  release A
  release B
  after
LocalsBesideAnonymous
  release L3
  release L1
  release B
  release A
  release L2
  after
InterfacesBesideAnonymous
  release L
  release C
  release D
  release A
  release B
  release E
  after
Interleaved
  release L4
  release L2
  release F
  release B
  release L1
  release L3
  release D
  release A
  release C
  release E
  after
Siblings
  release B
  release L2
  release A
  release L1
  release C
  after
Deeper
  release B
  release L1
  release C
  release L2
  release A
  after
NestedOwnLocals
  release M3
  release M1
  release Z
  release X
  release M2
  release Y
  after Middle
  release A
  after
ObjectLocals
  finalize L3
  release L2
  release L5
  release L1
  release A
  release L4
  after
Kinds
  release D
  release L
  release C0
  release C1
  release B
  release A
  release E
  after
Assigned
  release C
  release A
  release L
  release B
  after
ExitEarly
  release C
  release B
  release A
  release L
  after
Raises
  release L2
  release B
  release A
  release L1
  release C
  caught raised
Func
  release B
  release L
  release A
  after
*)
