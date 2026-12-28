program KeptResultsFinalized;
{ Where a routine releases the results of the calls in its expressions that it keeps until it ends, as dcc64 37.0
  releases them, which npas did not until TO-DO-PAS "Native Pascal: Results Kept Until the Routine's End Beside Inline
  Variables and Managed Locals": after its managed records and its locals holding an old-style object with a table of
  virtual methods, before the frame its anonymous methods hold and its other locals, the last made first, where npas
  released them before its managed records; the discarded results an Exit leaves are released before the managed
  records. Beside the inline variables of the routine's block, records, plain objects, value parameters, Exit and an
  exception leaving the routine. Each value is made in a pool and given to its variable, the pool cleared before the
  routine ends, so that only it holds it then; a kept result holds what only it holds. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TProc0 = procedure;
  TRef = reference to procedure;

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

function Get(const Name: string): IInterface;
begin
  Result := TNoisy.Create(Name);
end;

procedure Call(P: TRef);
begin
  P;
end;

procedure BlockInlines;
var
  L1: TRec;
  L2: TVirt;
  L3: TMan;
begin
  L1.I := Get('L1'); L2.I := Get('L2'); L3.N := 'L3';
  var A: TPlain;
  A.I := Get('A');
  var B: TVirt;
  B.I := Get('B');
  var M: TMan;
  M.N := 'M';
  var C: IInterface := Get('C');
end;

procedure ManagedLocals;
var
  I1: IInterface;
  M: TMan;
  O: TVirt;
  I2: IInterface;
begin
  Make(['I1', 'O', 'I2']);
  I1 := Pool[0]; M.N := 'M'; O.I := Pool[1]; I2 := Pool[2];
  Drop;
  if Get('X') <> nil then Writeln('  x');
  if Get('Y') <> nil then Writeln('  y');
end;

procedure RecordLocals;
var
  R1: TRec;
  I1: IInterface;
  R2: TRec;
begin
  Make(['R1', 'I1', 'R2']);
  R1.I := Pool[0]; I1 := Pool[1]; R2.I := Pool[2];
  Drop;
  if Get('X') <> nil then Writeln('  x');
  if Get('Y') <> nil then Writeln('  y');
end;

procedure PlainObject;
var
  O: TPlain;
  M: TMan;
begin
  Make(['O']);
  O.I := Pool[0]; M.N := 'M';
  Drop;
  if Get('X') <> nil then Writeln('  x');
end;

procedure BesideFrame;
var
  L1: IInterface;
  M: TMan;
  L2: IInterface;
begin
  Make(['L1', 'L2']);
  L1 := Pool[0]; M.N := 'M'; L2 := Pool[1];
  Drop;
  if Get('X') <> nil then Writeln('  x');
  Call(procedure begin if L2 = nil then Writeln('nil'); end);
  if Get('Y') <> nil then Writeln('  y');
end;

procedure BesideHeldFrame;
var
  L1: IInterface;
  P: TRef;
  M: TMan;
  L2: IInterface;
begin
  Make(['L1', 'L2']);
  L1 := Pool[0]; M.N := 'M'; L2 := Pool[1];
  Drop;
  if Get('X') <> nil then Writeln('  x');
  P := procedure begin if L2 = nil then Writeln('nil'); end;
end;

procedure ExitEarly;
var
  I1: IInterface;
  M: TMan;
begin
  Make(['I1']);
  I1 := Pool[0]; M.N := 'M';
  Drop;
  if Get('X') <> nil then Writeln('  x');
  Get('Z');
  if I1 <> nil then Exit;
  Writeln('not reached');
end;

procedure WithParameters(A: TRec; B: IInterface);
var
  M: TMan;
  I: IInterface;
begin
  Make(['A', 'B', 'I']);
  A.I := Pool[0]; B := Pool[1]; M.N := 'M'; I := Pool[2];
  Drop;
  if Get('X') <> nil then Writeln('  x');
end;

procedure Raises;
var
  I1: IInterface;
  M: TMan;
begin
  Make(['I1']);
  I1 := Pool[0]; M.N := 'M';
  Drop;
  if Get('X') <> nil then raise Exception.Create('raised');
end;

procedure InnerBlock;
var
  M: TMan;
  I: IInterface;
begin
  Make(['I']);
  M.N := 'M'; I := Pool[0];
  Drop;
  begin
    var A: IInterface := Get('A');
    if Get('X') <> nil then Writeln('  x');
  end;
  Writeln('  after block');
end;

function Func: Integer;
var
  M: TMan;
  O: TVirt;
begin
  Make(['O']);
  M.N := 'M'; O.I := Pool[0];
  Drop;
  if Get('X') <> nil then Result := 1 else Result := 0;
end;

procedure CallExitEarly; begin ExitEarly; Writeln('  after'); end;
procedure CallWithParameters; begin WithParameters(Default(TRec), nil); Writeln('  after'); end;
procedure CallFunc; begin Func; Writeln('  after'); end;

procedure CallRaises;
begin
  try
    Raises;
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
end;

begin
  Run('BlockInlines', BlockInlines);
  Run('ManagedLocals', ManagedLocals);
  Run('RecordLocals', RecordLocals);
  Run('PlainObject', PlainObject);
  Run('BesideFrame', BesideFrame);
  Run('BesideHeldFrame', BesideHeldFrame);
  Run('ExitEarly', CallExitEarly);
  Run('WithParameters', CallWithParameters);
  Run('Raises', CallRaises);
  Run('InnerBlock', InnerBlock);
  Run('Func', CallFunc);
end.

(* Output:
BlockInlines
  release C
  finalize M
  finalize L3
  release B
  release A
  release L2
  release L1
ManagedLocals
  x
  y
  release O
  finalize M
  release Y
  release X
  release I2
  release I1
RecordLocals
  x
  y
  release Y
  release X
  release R2
  release I1
  release R1
PlainObject
  x
  finalize M
  release X
  release O
BesideFrame
  x
  y
  finalize M
  release Y
  release X
  release L2
  release L1
BesideHeldFrame
  x
  finalize M
  release X
  release L2
  release L1
ExitEarly
  x
  release Z
  finalize M
  release X
  release I1
  after
WithParameters
  x
  finalize M
  release X
  release I
  release A
  release B
  after
Raises
  finalize M
  release X
  release I1
  caught raised
InnerBlock
  x
  release A
  after block
  finalize M
  release X
  release I
Func
  release O
  finalize M
  release X
  after
*)
