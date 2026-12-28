program TraceFreedInterface;
{ --trace's report of a freed object's own interface counting (TO-DO-PAS "Native Pascal: --trace's Reports of a Freed Object's
  Class Method and a Freed Interface's Counting"; Documents\decisions\NC-003.1-amendment-trace.md): run with a case's name, the
  program copies or clears an interface reference to a freed object whose class counts its references itself, by its own
  _AddRef and _Release: a TNode, whose _AddRef and _Release count nothing, freed by Free while an interface reference to it is
  left, copied, cleared or ended with its routine; a TInterfacedObject freed as its last interface reference is cleared, then
  its class reference, kept, converted to the interface again, or a copy of the reference made uncounted (Move) copied or
  cleared. A build with --trace reports it where it happens, before the object's _AddRef or _Release runs, the addresses of the
  call and of the platform's helper, and ends with exit code 223 (0xDF), the report the last line of its standard error (its
  (* Traced: … *) comments, each 0x… an address). Run without arguments, it uses each object before it frees it. Output's
  buffer is flushed before the case, as the report ends the program at once, without the finalization that writes the buffer
  out where the standard output is no console. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  IShape = interface
    ['{3D6A1F27-8C4B-4E09-A5D2-61F0B7C3E914}']
    function Area: Integer;
  end;

  TNode = class(TObject, IShape)
  public
    Side: Integer;
    constructor Create(ASide: Integer);
    destructor Destroy; override;
    function Area: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

  TSquare = class(TInterfacedObject, IShape)
  public
    Side: Integer;
    constructor Create(ASide: Integer);
    destructor Destroy; override;
    function Area: Integer;
  end;

constructor TNode.Create(ASide: Integer);
begin
  inherited Create;
  Side := ASide;
end;

destructor TNode.Destroy;
begin
  WriteLn('destroy node ', Side);
  inherited Destroy;
end;

function TNode.Area: Integer;
begin
  Result := Side * Side;
end;

function TNode.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TNode._AddRef: Integer;
begin
  Result := -1;
end;

function TNode._Release: Integer;
begin
  Result := -1;
end;

constructor TSquare.Create(ASide: Integer);
begin
  inherited Create;
  Side := ASide;
end;

destructor TSquare.Destroy;
begin
  WriteLn('destroy square ', Side);
  inherited Destroy;
end;

function TSquare.Area: Integer;
begin
  Result := Side * Side;
end;

procedure Freed;
begin
  WriteLn('freed');
  Flush(Output);
end;

procedure CopyAfterFree;
var
  A: TNode;
  S, T: IShape;
begin
  A := TNode.Create(1);
  S := A;
  A.Free;
  Freed;
  T := S;
end;

procedure ClearAfterFree;
var
  A: TNode;
  S: IShape;
begin
  A := TNode.Create(2);
  S := A;
  A.Free;
  Freed;
  S := nil;
end;

procedure EndAfterFree;
var
  A: TNode;
  S: IShape;
begin
  A := TNode.Create(3);
  S := A;
  A.Free;
  Freed;
end;

procedure Reconverted;
var
  O: TSquare;
  S: IShape;
begin
  O := TSquare.Create(4);
  S := O;
  S := nil;
  Freed;
  S := O;
end;

procedure CopyAfterRelease;
var
  O: TSquare;
  S, T, U: IShape;
begin
  O := TSquare.Create(5);
  S := O;
  Move(S, T, SizeOf(S));
  S := nil;
  Freed;
  U := T;
end;

procedure ClearAfterRelease;
var
  O: TSquare;
  S, T: IShape;
begin
  O := TSquare.Create(6);
  S := O;
  Move(S, T, SizeOf(S));
  S := nil;
  Freed;
  T := nil;
end;

var
  Kind: string;
  N: TNode;
  Q: TSquare;
  S, T: IShape;
begin
  if ParamCount > 0 then
  begin
    Kind := ParamStr(1);
    if Kind = 'copy-after-free' then CopyAfterFree
    else if Kind = 'clear-after-free' then ClearAfterFree
    else if Kind = 'end-after-free' then EndAfterFree
    else if Kind = 'reconverted' then Reconverted
    else if Kind = 'copy-after-release' then CopyAfterRelease
    else if Kind = 'clear-after-release' then ClearAfterRelease;
    WriteLn('not reported');
    ExitCode := 1;
    Exit;
  end;
  N := TNode.Create(7);
  S := N;
  T := S;
  WriteLn(S.Area, ' ', T.Area);
  S := nil;
  T := nil;
  N.Free;
  Q := TSquare.Create(8);
  S := Q;
  T := S;
  WriteLn(S.Area, ' ', T.Area, ' ', Q.RefCount);
  S := nil;
  WriteLn(Q.RefCount);
  T := nil;
  WriteLn('used, then freed');
end.

(* Traced: copy-after-free
destroy node 1
freed
interface retain of an object freed already, from 0x… (the helper at 0x…)
*)

(* Traced: clear-after-free
destroy node 2
freed
interface release of an object freed already, from 0x… (the helper at 0x…)
*)

(* Traced: end-after-free
destroy node 3
freed
interface release of an object freed already, from 0x… (the helper at 0x…)
*)

(* Traced: reconverted
destroy square 4
freed
interface retain of an object freed already, from 0x… (the helper at 0x…)
*)

(* Traced: copy-after-release
destroy square 5
freed
interface retain of an object freed already, from 0x… (the helper at 0x…)
*)

(* Traced: clear-after-release
destroy square 6
freed
interface release of an object freed already, from 0x… (the helper at 0x…)
*)

(* Output:
49 49
destroy node 7
64 64 2
1
destroy square 8
used, then freed
*)
