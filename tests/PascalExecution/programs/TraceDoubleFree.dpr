program TraceDoubleFree;
{ --trace's report of a class object freed a second time (TO-DO-PAS "Native Pascal: PascalExecution's Traced Tests and the
  Manuals on --trace's Checks"; Documents\decisions\NC-003.1-amendment-trace.md): run with a case's name, the program frees an
  object again, by Free, by FreeAndNil or in a finally clause, which a build with --trace reports where TObject.Free meets the
  freed object, before Free calls its destructor through the freed object's class, and ends with exit code 223 (0xDF), the
  report the last line of its standard error (its (* Traced: … *) comments). Run without arguments, it frees each object once.
  Output's buffer is flushed before the second free, as the report ends the program at once, without the finalization that
  writes the buffer out where the standard output is no console. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

type
  TNode = class
  public
    Value: Integer;
    constructor Create(AValue: Integer);
    destructor Destroy; override;
  end;

var
  Destroyed: Integer = 0;

constructor TNode.Create(AValue: Integer);
begin
  inherited Create;
  Value := AValue;
end;

destructor TNode.Destroy;
begin
  Inc(Destroyed);
  WriteLn('destroy ', Value);
  inherited Destroy;
end;

procedure Release(Node: TNode);
begin
  Node.Free;
end;

procedure Freed;
begin
  WriteLn('freed, destroyed ', Destroyed);
  Flush(Output);
end;

procedure Twice;
var
  A, B: TNode;
begin
  A := TNode.Create(1);
  B := A;
  Release(A);
  Freed;
  Release(B);
end;

procedure AndNil;
var
  A, B: TNode;
begin
  A := TNode.Create(2);
  B := A;
  Release(A);
  Freed;
  FreeAndNil(B);
end;

procedure InFinally;
var
  A: TNode;
begin
  A := TNode.Create(3);
  try
    A.Free;
    Freed;
  finally
    A.Free;
  end;
end;

var
  Kind: string;
  N: TNode;
begin
  if ParamCount > 0 then
  begin
    Kind := ParamStr(1);
    if Kind = 'twice' then Twice
    else if Kind = 'and-nil' then AndNil
    else if Kind = 'finally' then InFinally;
    WriteLn('not reported');
    ExitCode := 1;
    Exit;
  end;
  N := TNode.Create(8);
  Release(N);
  N := TNode.Create(9);
  FreeAndNil(N);
  WriteLn('nil ', N = nil);
  N := TNode.Create(10);
  try
    WriteLn(N.Value);
  finally
    N.Free;
  end;
  WriteLn('each freed once, destroyed ', Destroyed);
end.

(* Traced: twice
destroy 1
freed, destroyed 1
Free of an object freed already in TraceDoubleFree.Release
*)

(* Traced: and-nil
destroy 2
freed, destroyed 1
Free of an object freed already in TraceDoubleFree.AndNil
*)

(* Traced: finally
destroy 3
freed, destroyed 1
Free of an object freed already in TraceDoubleFree.InFinally
*)

(* Output:
destroy 8
destroy 9
nil TRUE
10
destroy 10
each freed once, destroyed 3
*)
