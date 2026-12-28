program InlineVariablesFinalized;
{ When and in which order inline variables are finalized, as dcc64 37.0 finalizes them, which npas did not until TO-DO-PAS
  "Native Pascal: Inline Variables Finalized at Their Block's End": an inline variable whose release runs code (an
  interface, a record or an old-style object holding one, a static array, a dynamic array, a variant) is finalized when
  its block ends, each pass of a loop's, the last first, among the block's managed records and its discarded calls'
  results in the reverse of their order, an object with a table in its place, before the routine's locals; by Break and
  Continue, by an exception leaving the block (before an outer handler runs) and by Exit, before the locals; a case
  statement's else part is a block of its own; an inline variable an anonymous method captures goes with its frame. One
  declared without a value is empty where it is declared, a loop's next pass too, a string as an interface. The
  program's block and its blocks too. Each value is made in a pool and given to its variable, the pool cleared before
  the block ends, so that only the variable holds it then. Written for these checks. }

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

  TRec = record
    I: IInterface;
  end;

  TRec2 = record
    I1, I2: IInterface;
  end;

  TPlain = object
    I: IInterface;
  end;

  TVirt = object
    I: IInterface;
    constructor Init;
    procedure V; virtual;
  end;

  TMan = record
    N: string;
    class operator Initialize(out R: TMan);
    class operator Finalize(var R: TMan);
  end;

  TStrRec = record
    S: string;
    N: Integer;
  end;

  TArr2 = array[0..1] of IInterface;
  TIntfs = array of IInterface;
  TRecs = array of TRec2;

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

constructor TVirt.Init;
begin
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

procedure Block;
var
  L: IInterface;
begin
  Make(['L', 'A', 'B', 'C', 'D']);
  L := Pool[0];
  begin
    var A: TPlain;
    A.I := Pool[1];
    var B: TVirt;
    B.I := Pool[2];
    var C: TRec;
    C.I := Pool[3];
    var D: IInterface := Pool[4];
    Drop;
  end;
  Writeln('  after block');
end;

procedure WithManaged;
begin
  Make(['A', 'B', 'C']);
  begin
    var A: IInterface := Pool[0];
    var M: TMan;
    M.N := 'M';
    var B: IInterface := Pool[1];
    var N: TMan;
    N.N := 'N';
    var C: TRec;
    C.I := Pool[2];
    Drop;
  end;
  Writeln('  after block');
end;

procedure Kinds;
var
  P: TRef;
begin
  Make(['A', 'B0', 'B1', 'C', 'E', 'F', 'G', 'H']);
  begin
    var A: TIntfs;
    SetLength(A, 1); A[0] := Pool[0];
    var B: TArr2;
    B[0] := Pool[1]; B[1] := Pool[2];
    var C: Variant := Pool[3];
    var D: TRef := P;
    var E: TVirt;
    E.I := Pool[4];
    var F: TRecs;
    SetLength(F, 1); F[0].I1 := Pool[5];
    var G: TPlain;
    G.I := Pool[6];
    var H: TRec2;
    H.I1 := Pool[7];
    Drop;
  end;
  Writeln('  after block');
end;

procedure TopLevel;
var
  L1: TRec;
  L2: TVirt;
  L3: TMan;
  L4: IInterface;
begin
  Make(['L1', 'L2', 'L4', 'A', 'B', 'C', 'D']);
  L1.I := Pool[0]; L2.I := Pool[1]; L3.N := 'L3'; L4 := Pool[2];
  var A: TPlain;
  A.I := Pool[3];
  var B: TVirt;
  B.I := Pool[4];
  var M: TMan;
  M.N := 'M';
  var C: IInterface := Pool[5];
  var D: TRec;
  D.I := Pool[6];
  Drop;
end;

procedure Nested;
begin
  Make(['A', 'B', 'C', 'D']);
  begin
    var A: IInterface := Pool[0];
    begin
      var B: IInterface := Pool[1];
      begin
        var C: IInterface := Pool[2];
      end;
      Writeln('  after C');
    end;
    Writeln('  after B');
    var D: IInterface := Pool[3];
    Drop;
  end;
  Writeln('  after A');
end;

procedure Several;
begin
  Make(['A', 'B', 'C', 'D']);
  begin
    var A := Pool[0];
    var B := Pool[1];
    var C, D: IInterface;
    C := Pool[2]; D := Pool[3];
    Drop;
  end;
  Writeln('  after block');
end;

procedure ForLoop;
var
  K: Integer;
begin
  for K := 1 to 2 do
  begin
    var A: IInterface := Get('A' + IntToStr(K));
    var B: IInterface := Get('B' + IntToStr(K));
    Writeln('  pass ', K);
  end;
  Writeln('  after loop');
end;

procedure WhileLoop;
var
  K: Integer;
begin
  K := 0;
  while K < 2 do
  begin
    Inc(K);
    Make(['A' + IntToStr(K)]);
    var A: TRec;
    A.I := Pool[0];
    Drop;
    if K = 1 then Continue;
    Writeln('  second');
  end;
  Writeln('  after loop');
end;

procedure RepeatLoop;
var
  K: Integer;
begin
  K := 0;
  repeat
    Inc(K);
    var A: IInterface := Get('A' + IntToStr(K));
    if K = 2 then Break;
  until False;
  Writeln('  after loop');
end;

procedure ManagedInLoop;
var
  K: Integer;
begin
  Make(['A1', 'A2']);
  for K := 1 to 2 do
  begin
    var A: IInterface := Pool[K - 1];
    var M: TMan;
    M.N := 'M' + IntToStr(K);
    var B: TRec;
    if K = 2 then
    begin
      Drop;
      Break;
    end;
  end;
  Writeln('  after loop');
end;

procedure EmptyEachPass;
var
  K: Integer;
begin
  for K := 1 to 3 do
  begin
    var S: string;
    var R: TStrRec;
    var D: TArray<Integer>;
    var I: IInterface;
    var V: Variant;
    S := S + 'x';
    R.S := R.S + 'y';
    SetLength(D, Length(D) + 1);
    if I = nil then Write('  nil ') else Write('  held ');
    if VarIsEmpty(V) then Write('empty ') else Write('held ');
    Writeln(S, ' ', R.S, ' ', Length(D));
    I := Get('I' + IntToStr(K));
    V := K;
  end;
end;

procedure Raising;
var
  L: IInterface;
begin
  Make(['L', 'A', 'B', 'C']);
  L := Pool[0];
  try
    begin
      var A: IInterface := Pool[1];
      var B: TRec;
      B.I := Pool[2];
      begin
        var C: TPlain;
        C.I := Pool[3];
        Drop;
        raise Exception.Create('raised');
      end;
    end;
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
  Writeln('  after try');
end;

procedure RaisingOut;
var
  L: IInterface;
begin
  Make(['L', 'A', 'B']);
  L := Pool[0];
  begin
    var A: IInterface := Pool[1];
    var B: IInterface := Pool[2];
    Drop;
    raise Exception.Create('raised');
  end;
end;

procedure ManagedRaise;
begin
  Make(['A', 'B', 'C']);
  try
    var A: IInterface := Pool[0];
    var M: TMan;
    M.N := 'M';
    var B: IInterface := Pool[1];
    var C: TRec;
    C.I := Pool[2];
    Drop;
    raise Exception.Create('raised');
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
  Writeln('  after try');
end;

procedure ExitIn;
var
  L: IInterface;
begin
  Make(['L', 'A', 'B']);
  L := Pool[0];
  begin
    var A: IInterface := Pool[1];
    var B: IInterface := Pool[2];
    Drop;
    if A <> nil then Exit;
  end;
  Writeln('not reached');
end;

procedure Discarded;
begin
  Make(['A', 'B']);
  begin
    var A: IInterface := Pool[0];
    Get('X');
    var B: TRec;
    B.I := Pool[1];
    Get('Y');
    Drop;
  end;
  Writeln('  after block');
end;

procedure Statements(K: Integer);
begin
  Make(['A', 'B']);
  if K = 1 then
  begin
    var A: IInterface := Pool[0];
    var B: IInterface := Pool[1];
    Drop;
  end;
  Writeln('  after if');
  Make(['C', 'D']);
  case K of
    2: Writeln('  two');
  else
    var C: IInterface := Pool[0];
    Get('X');
    var D: IInterface := Pool[1];
    Drop;
    Writeln('  else');
  end;
  Writeln('  after case');
end;

procedure TryParts;
begin
  Make(['A', 'B']);
  try
    var A: IInterface := Pool[0];
    var B: IInterface := Pool[1];
    Drop;
    Writeln('  try');
  finally
    Writeln('  finally');
  end;
  try
    raise Exception.Create('raised');
  except
    Make(['C', 'D']);
    var C: IInterface := Pool[0];
    var D: IInterface := Pool[1];
    Drop;
    Writeln('  handler');
  end;
  try
    Writeln('  body');
  finally
    Make(['E', 'F']);
    var E: IInterface := Pool[0];
    var F: IInterface := Pool[1];
    Drop;
    Writeln('  finally');
  end;
  Writeln('  after try');
end;

procedure WithObject;
var
  O: TObject;
begin
  O := TObject.Create;
  Make(['A']);
  with O do
  begin
    var A: IInterface := Pool[0];
    Drop;
  end;
  Writeln('  after with');
  O.Free;
end;

procedure Captured;
begin
  Make(['A', 'B', 'C']);
  begin
    var A: IInterface := Pool[0];
    var B: IInterface := Pool[1];
    var C: IInterface := Pool[2];
    Drop;
    var P: TRef := procedure begin if B = nil then Writeln('nil'); end;
    P();
  end;
  Writeln('  after block');
end;

procedure CapturedLocal;
var
  L1: IInterface;
  L2: TMan;
  L3: IInterface;
begin
  Make(['L1', 'L3']);
  L1 := Pool[0]; L2.N := 'L2'; L3 := Pool[1];
  Drop;
  var P: TRef := procedure begin if L3 = nil then Writeln('nil'); end;
  P();
end;

procedure CallStatements; begin Statements(1); Statements(3); end;

procedure CallRaisingOut;
begin
  try
    RaisingOut;
  except
    on E: Exception do Writeln('  caught ', E.Message);
  end;
end;

procedure CallExitIn; begin ExitIn; Writeln('  after'); end;

begin
  Run('Block', Block);
  Run('WithManaged', WithManaged);
  Run('Kinds', Kinds);
  Run('TopLevel', TopLevel);
  Run('Nested', Nested);
  Run('Several', Several);
  Run('ForLoop', ForLoop);
  Run('WhileLoop', WhileLoop);
  Run('RepeatLoop', RepeatLoop);
  Run('ManagedInLoop', ManagedInLoop);
  Run('EmptyEachPass', EmptyEachPass);
  Run('Raising', Raising);
  Run('RaisingOut', CallRaisingOut);
  Run('ManagedRaise', ManagedRaise);
  Run('ExitIn', CallExitIn);
  Run('Discarded', Discarded);
  Run('Statements', CallStatements);
  Run('TryParts', TryParts);
  Run('WithObject', WithObject);
  Run('Captured', Captured);
  Run('CapturedLocal', CapturedLocal);
  Make(['G', 'H']);
  begin
    var G: IInterface := Pool[0];
    var H: TRec;
    H.I := Pool[1];
    Drop;
  end;
  Writeln('main after block');
  Make(['J', 'K']);
  var J: IInterface := Pool[0];
  var K: TRec;
  K.I := Pool[1];
  Drop;
  Writeln('main end');
end.

(* Output:
Block
  release D
  release C
  release B
  release A
  after block
  release L
WithManaged
  release C
  finalize N
  release B
  finalize M
  release A
  after block
Kinds
  release H
  release G
  release F
  release E
  release C
  release B0
  release B1
  release A
  after block
TopLevel
  release D
  release C
  finalize M
  release B
  release A
  finalize L3
  release L2
  release L4
  release L1
Nested
  after C
  after B
  release B
  release C
  release D
  release A
  after A
Several
  release D
  release C
  release B
  release A
  after block
ForLoop
  pass 1
  release B1
  release A1
  pass 2
  release B2
  release A2
  after loop
WhileLoop
  release A1
  second
  release A2
  after loop
RepeatLoop
  release A1
  release A2
  after loop
ManagedInLoop
  finalize M1
  release A1
  finalize M2
  release A2
  after loop
EmptyEachPass
  nil empty x y 1
  release I1
  nil empty x y 1
  release I2
  nil empty x y 1
  release I3
Raising
  release C
  release B
  release A
  caught raised
  after try
  release L
RaisingOut
  release B
  release A
  release L
  caught raised
ManagedRaise
  release C
  release B
  finalize M
  release A
  caught raised
  after try
ExitIn
  release B
  release A
  release L
  after
Discarded
  release Y
  release B
  release X
  release A
  after block
Statements
  release B
  release A
  after if
  else
  release D
  release X
  release C
  after case
  after if
  release A
  release B
  else
  release D
  release X
  release C
  after case
TryParts
  try
  release B
  release A
  finally
  handler
  release D
  release C
  body
  finally
  release F
  release E
  after try
WithObject
  release A
  after with
Captured
  release C
  release A
  after block
  release B
CapturedLocal
  finalize L2
  release L3
  release L1
  release H
  release G
main after block
main end
  release K
  release J
*)
