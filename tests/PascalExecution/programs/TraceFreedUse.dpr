program TraceFreedUse;
{ --trace's reports of a freed class object used (TO-DO-PAS "Native Pascal: PascalExecution's Traced Tests and the Manuals on
  --trace's Checks"; Documents\decisions\NC-003.1-amendment-trace.md): run with a case's name, the program reads or writes a
  field of a freed object, calls its virtual method, its destructor, a method that is not virtual reading its field, or its
  interface's method, which a build with --trace reports where it happens, before it reads the object, and ends with exit code
  223 (0xDF), the report the last line of its standard error (its (* Traced: … *) comments). A method that is not virtual is
  called as a routine, so its call is not checked, but its field read is, in the method. Run without arguments, it uses each
  object before it frees it. Output's buffer is flushed before the use, as the report ends the program at once, without the
  finalization that writes the buffer out where the standard output is no console. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  IShape = interface
    ['{6E0B1C55-2D9B-4C1F-9E61-7B3F1E0A2C44}']
    function Area: Integer;
  end;

  TNode = class(TObject, IShape)
  public
    Value: Integer;
    constructor Create(AValue: Integer);
    destructor Destroy; override;
    function Twice: Integer; virtual;
    function Plus(N: Integer): Integer;
    function Area: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
  end;

constructor TNode.Create(AValue: Integer);
begin
  inherited Create;
  Value := AValue;
end;

destructor TNode.Destroy;
begin
  WriteLn('destroy ', Value);
  inherited Destroy;
end;

function TNode.Twice: Integer;
begin
  Result := Value * 2;
end;

function TNode.Plus(N: Integer): Integer;
begin
  Result := Value + N;
end;

function TNode.Area: Integer;
begin
  Result := Value * Value;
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

procedure Release(Node: TNode);
begin
  Node.Free;
end;

procedure Freed;
begin
  WriteLn('freed');
  Flush(Output);
end;

procedure FieldRead;
var
  A, B: TNode;
begin
  A := TNode.Create(1);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.Value);
end;

procedure FieldWrite;
var
  A, B: TNode;
begin
  A := TNode.Create(2);
  B := A;
  Release(A);
  Freed;
  B.Value := 5;
end;

procedure VirtualCall;
var
  A, B: TNode;
begin
  A := TNode.Create(3);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.Twice);
end;

procedure DestroyCall;
var
  A, B: TNode;
begin
  A := TNode.Create(4);
  B := A;
  Release(A);
  Freed;
  B.Destroy;
end;

procedure MethodField;
var
  A, B: TNode;
begin
  A := TNode.Create(5);
  B := A;
  Release(A);
  Freed;
  WriteLn(B.Plus(1));
end;

procedure InterfaceCall;
var
  A: TNode;
  S: IShape;
begin
  A := TNode.Create(6);
  S := A;
  Release(A);
  Freed;
  WriteLn(S.Area);
end;

var
  Kind: string;
  N: TNode;
  S: IShape;
begin
  if ParamCount > 0 then
  begin
    Kind := ParamStr(1);
    if Kind = 'field-read' then FieldRead
    else if Kind = 'field-write' then FieldWrite
    else if Kind = 'virtual-call' then VirtualCall
    else if Kind = 'destroy' then DestroyCall
    else if Kind = 'method-field' then MethodField
    else if Kind = 'interface-call' then InterfaceCall;
    WriteLn('not reported');
    ExitCode := 1;
    Exit;
  end;
  N := TNode.Create(7);
  S := N;
  N.Value := 8;
  WriteLn(N.Value, ' ', N.Twice, ' ', N.Plus(1), ' ', S.Area);
  S := nil;
  Release(N);
  WriteLn('used, then freed');
end.

(* Traced: field-read
destroy 1
freed
Field access on an object freed already in TraceFreedUse.FieldRead
*)

(* Traced: field-write
destroy 2
freed
Field access on an object freed already in TraceFreedUse.FieldWrite
*)

(* Traced: virtual-call
destroy 3
freed
Method call on an object freed already in TraceFreedUse.VirtualCall
*)

(* Traced: destroy
destroy 4
freed
Method call on an object freed already in TraceFreedUse.DestroyCall
*)

(* Traced: method-field
destroy 5
freed
Field access on an object freed already in TraceFreedUse.TNode.Plus
*)

(* Traced: interface-call
destroy 6
freed
Interface call on an object freed already in TraceFreedUse.InterfaceCall
*)

(* Output:
8 16 9 64
destroy 8
used, then freed
*)
