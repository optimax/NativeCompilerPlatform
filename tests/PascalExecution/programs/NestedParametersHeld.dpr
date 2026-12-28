program NestedParametersHeld;
{ A value parameter the routine holds (an interface, a dynamic array, an anonymous method) that a nested routine uses, as
  dcc64 37.0 releases and counts it, which npas did not until TO-DO-PAS "Native Pascal: An Interface Parameter a Nested
  Routine Uses Released in Its Place": released among the parameters the routine holds, the first first, after its locals
  and the parameters it copies, where npas released it with the frame of the variables its nested routines use, before the
  other held ones; held once, from the routine's start, where the nested routine reads it in place, uncounted. A nested
  routine two levels down, one that assigns the parameter, a function, a method, and a parameter an anonymous method
  captures too (released with its frame). Each value is made in a pool and given to its parameter or local, the pool
  cleared before the routine ends, so that only it holds it then. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TProc0 = procedure;
  TRef = reference to procedure;
  TIntfs = array of IInterface;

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

  TC = class
    procedure M(A: IInterface; B: IInterface; C: TRec);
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

procedure Middle(A: IInterface; B: IInterface; C: TRec; D: IInterface);
var
  L: IInterface;

  procedure Inner;
  begin
    if B = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C', 'D', 'L']);
  A := Pool[0]; B := Pool[1]; C.I := Pool[2]; D := Pool[3]; L := Pool[4];
  Drop;
  Inner;
end;

procedure First(A: IInterface; B: TRec; C: IInterface);

  procedure Inner;
  begin
    if A = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; B.I := Pool[1]; C := Pool[2];
  Drop;
  Inner;
end;

procedure Assigns(A: IInterface; B: IInterface; C: IInterface);

  procedure Inner;
  begin
    B := Pool[1];
  end;

begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; Inner; C := Pool[2];
  Drop;
end;

procedure TwoDeep(A: IInterface; B: IInterface; C: TRec);

  procedure Inner;

    procedure Inner2;
    begin
      if B = nil then Writeln('nil');
    end;

  begin
    Inner2;
  end;

begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; B := Pool[1]; C.I := Pool[2];
  Drop;
  Inner;
end;

procedure Arrays(A: IInterface; B: TIntfs; C: TRec; D: IInterface);

  procedure Inner;
  begin
    if B = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B0', 'C', 'D']);
  A := Pool[0]; SetLength(B, 1); B[0] := Pool[1]; C.I := Pool[2]; D := Pool[3];
  Drop;
  Inner;
end;

function Capturing(const Name: string): TRef;
var
  X: IInterface;
begin
  X := TNoisy.Create(Name);
  Result := procedure begin if X = nil then Writeln('nil'); end;
end;

procedure References(A: IInterface; B: TRef; C: TRec; D: IInterface);
var
  L: IInterface;

  procedure Inner;
  begin
    if not Assigned(B) then Writeln('nil');
  end;

begin
  Make(['A', 'L', 'C', 'D']);
  A := Pool[0]; L := Pool[1]; C.I := Pool[2]; D := Pool[3];
  B := Capturing('B');
  Drop;
  Inner;
end;

function Func(A: IInterface; B: IInterface): IInterface;

  procedure Inner;
  begin
    if B = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'R']);
  A := Pool[0]; B := Pool[1]; Result := Pool[2];
  Drop;
  Inner;
end;

procedure TC.M(A: IInterface; B: IInterface; C: TRec);

  procedure Inner;
  begin
    if B = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; B := Pool[1]; C.I := Pool[2];
  Drop;
  Inner;
end;

procedure BothUse(A: IInterface; B: IInterface; C: TRec);
var
  P: TRef;

  procedure Inner;
  begin
    if B = nil then Writeln('nil');
  end;

begin
  Make(['A', 'B', 'C']);
  A := Pool[0]; B := Pool[1]; C.I := Pool[2];
  Drop;
  Inner;
  P := procedure begin if B = nil then Writeln('nil'); end;
end;

procedure Counted(A: IInterface; B: IInterface; C: IInterface);

  procedure Inner;
  begin
    Writeln('  inner ', B <> nil);
  end;

begin
  Writeln('  body');
  Inner;
  Writeln('  end body');
end;

procedure CallMiddle; begin Middle(nil, nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallFirst; begin First(nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallAssigns; begin Assigns(nil, nil, nil); Writeln('  after'); end;
procedure CallTwoDeep; begin TwoDeep(nil, nil, Default(TRec)); Writeln('  after'); end;
procedure CallArrays; begin Arrays(nil, nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallReferences; begin References(nil, nil, Default(TRec), nil); Writeln('  after'); end;
procedure CallFunc; begin Func(nil, nil); Writeln('  after'); end;
procedure CallMethod; var C: TC; begin C := TC.Create; C.M(nil, nil, Default(TRec)); Writeln('  after'); C.Free; end;
procedure CallBothUse; begin BothUse(nil, nil, Default(TRec)); Writeln('  after'); end;

procedure CallCounted;
var
  CA, CB, CC: TCounter;
  A, B, C: IInterface;
begin
  CA := TCounter.Create('A'); CB := TCounter.Create('B'); CC := TCounter.Create('C');
  A := CA; B := CB; C := CC;
  Writeln(' call');
  Counted(A, B, C);
  Writeln(' clear');
  A := nil; B := nil; C := nil;
  CA.Free; CB.Free; CC.Free;
end;

begin
  Run('Middle', CallMiddle);
  Run('First', CallFirst);
  Run('Assigns', CallAssigns);
  Run('TwoDeep', CallTwoDeep);
  Run('Arrays', CallArrays);
  Run('References', CallReferences);
  Run('Func', CallFunc);
  Run('Method', CallMethod);
  Run('BothUse', CallBothUse);
  Run('Counted', CallCounted);
end.

(* Output:
Middle
  release L
  release C
  release A
  release B
  release D
  after
First
  release B
  release A
  release C
  after
Assigns
  release A
  release B
  release C
  after
TwoDeep
  release C
  release A
  release B
  after
Arrays
  release C
  release A
  release B0
  release D
  after
References
  release L
  release C
  release A
  release B
  release D
  after
Func
  release A
  release B
  after
  release R
Method
  release C
  release A
  release B
  after
BothUse
  release B
  release C
  release A
  after
Counted
  addref A 1
  addref B 1
  addref C 1
 call
  addref B 2
  body
  inner TRUE
  end body
  release B 1
 clear
  release A 0
  release B 0
  release C 0
*)
