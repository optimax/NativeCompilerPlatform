program RaiseProceduralValue;

{ raise of a function's procedural value raises its call's result, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A
  Procedure's Call in Assigned, High, with, raise, a Typecast and Exit"); of a function's name, its call's. Each call made
  once. The output at the end is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TMakeException = function: Exception;

var
  Made: Integer;

function MakeException: Exception;
begin
  Inc(Made);
  Result := Exception.CreateFmt('exception %d', [Made]);
end;

var
  Maker: TMakeException;

begin
  Maker := MakeException;
  try
    raise Maker;
  except
    on E: Exception do WriteLn('procedural value: ', E.Message);
  end;
  try
    raise MakeException;
  except
    on E: Exception do WriteLn('function: ', E.Message);
  end;
  try
    raise Maker() at nil;
  except
    on E: Exception do WriteLn('called: ', E.Message);
  end;
  WriteLn('made: ', Made);
end.

(* Output:
procedural value: exception 1
function: exception 2
called: exception 3
made: 3
*)
