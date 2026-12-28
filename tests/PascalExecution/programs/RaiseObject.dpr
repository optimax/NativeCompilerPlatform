program RaiseObject;
{ Exceptions without SysUtils: any object raised and handled by its class, a handler freeing it, nested try … finally
  blocks run in order as the exception leaves them, a function's Exit through a finally, and an exception not handled,
  which ends the program with runtime error 217, after the finally blocks it leaves. }
type
  EProblem = class
  public
    Code: Integer;
    constructor Create(ACode: Integer);
    destructor Destroy; override;
  end;

constructor EProblem.Create(ACode: Integer);
begin
  Code := ACode;
end;

destructor EProblem.Destroy;
begin
  WriteLn('problem ', Code, ' freed');
  inherited;
end;

function Twice(N: Integer): Integer;
begin
  try
    if N < 0 then
      raise EProblem.Create(N);
    Result := N * 2;
  finally
    WriteLn('twice ', N);
  end;
end;

function Safe(N: Integer): Integer;
begin
  try
    Result := Twice(N);
  except
    on E: EProblem do
    begin
      WriteLn('caught ', E.Code);
      Result := 0;
    end;
  end;
end;

begin
  WriteLn(Safe(4));
  WriteLn(Safe(-3));
  try
    try
      Twice(-5);
    finally
      WriteLn('inner finally');
    end;
  finally
    WriteLn('outer finally');
  end;
  WriteLn('not reached');
end.
(* Output:
twice 4
8
twice -3
caught -3
problem -3 freed
0
twice -5
inner finally
outer finally
Runtime error 217 at 00007FF61001F8B0
*)
(* ExitCode: 217 *)
