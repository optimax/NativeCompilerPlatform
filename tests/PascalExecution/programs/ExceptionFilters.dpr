program ExceptionFilters;
{ Exception filters, the dialect's extension (TO-DO-PAS "Native Pascal: Exception Filters"): on E: T when Condition do,
  where a handler whose filter is false passes the exception on to the next handler, to else, or out of the try; filters
  that read the exception's fields and the routine's locals and call functions; a filter that raises, taken as false, as
  C#'s is; a filter in try ... except ... finally; and a filter run before the finally blocks inside its try, as C#'s
  first pass runs it. }
uses
  SysUtils;

type
  ECoded = class(Exception)
  public
    Code: Integer;
    constructor Create(ACode: Integer);
  end;

constructor ECoded.Create(ACode: Integer);
begin
  inherited CreateFmt('code %d', [ACode]);
  Code := ACode;
end;

var
  Checked: Integer;

function Logged(Value: Boolean; const What: string): Boolean;
begin
  Inc(Checked);
  WriteLn('  filter ', What, ' ', Value);
  Result := Value;
end;

function Raising(E: ECoded): Boolean;
begin
  raise Exception.Create('in a filter');
end;

procedure Attempt(Code: Integer);
var
  Limit: Integer;
begin
  Limit := 400;
  try
    raise ECoded.Create(Code);
  except
    on E: ECoded when Logged(E.Code = 404, 'not found') do
      WriteLn('not found');
    on E: ECoded when (E.Code >= Limit) and (E.Code < 500) do
      WriteLn('client error ', E.Code);
    on E: ECoded when E.Code >= 500 do
      WriteLn('server error ', E.Message);
  else
    WriteLn('other');
  end;
end;

procedure Outer(Code: Integer);
begin
  try
    try
      raise ECoded.Create(Code);
    except
      on E: ECoded when E.Code = 1 do
        WriteLn('inner took ', E.Code);
    end;
  except
    on E: ECoded do
      WriteLn('outer took ', E.Code);
  end;
end;

procedure WithFinally;
begin
  try
    raise ECoded.Create(7);
  except
    on E: ECoded when E.Code = 7 do
      WriteLn('seven');
  finally
    WriteLn('finally');
  end;
end;

procedure FilterRaises;
begin
  try
    raise ECoded.Create(3);
  except
    on E: ECoded when Raising(E) do
      WriteLn('never');
    on E: ECoded do
      WriteLn('the filter that raised was false: ', E.Code);
  end;
end;

procedure FinallyAfterFilter;
begin
  try
    try
      raise ECoded.Create(9);
    finally
      WriteLn('inner finally');
    end;
  except
    on E: ECoded when Logged(E.Code = 9, 'nine') do
      WriteLn('nine taken');
  end;
end;

begin
  Attempt(404);
  Attempt(403);
  Attempt(503);
  Attempt(100);
  Outer(1);
  Outer(2);
  WithFinally;
  FilterRaises;
  FinallyAfterFilter;
  WriteLn('filters logged: ', Checked);
end.

(* Output:
  filter not found TRUE
not found
  filter not found FALSE
client error 403
  filter not found FALSE
server error code 503
  filter not found FALSE
other
inner took 1
outer took 2
seven
finally
the filter that raised was false: 3
  filter nine TRUE
inner finally
nine taken
filters logged: 5
*)
