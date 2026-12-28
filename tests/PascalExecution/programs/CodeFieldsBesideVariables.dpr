program CodeFieldsBesideVariables;
{ A record's field of a procedural type declared stdcall, Delphi's code pointer, beside procedural variables and
  parameters, as dcc64 37.0 runs them (TO-DO-PAS "Native Pascal: Procedural Variables Beside Code Pointers"): a variable
  or a parameter stored into the field is its routine's code (@R.Hook = @Twice); the field given to a var or an out
  parameter is written as the variable the callee writes, a routine's, a method's and a unit's parameter, of a field of a
  record variable, of a pointer's record and of an object's record; after H := R.Hook, @H = @Twice; an exception that leaves
  a routine called through the field goes to the caller, from a routine, a method, a unit's routine and the main block,
  through try..finally too; a field of the type without a convention (TPlain) beside, and a field holding Windows' code
  (GetProcAddress) still calls it. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows, System.SysUtils, CodeFieldsBesideVariablesUnit;

type
  THook = function(X: Integer): Integer; stdcall;
  TPlain = function(X: Integer): Integer;
  TProcessId = function: DWORD; stdcall;
  TRec = record
    Hook: THook;
    Plain: TPlain;
    Process: TProcessId;
  end;
  PRec = ^TRec;

  THolder = class
    R: TRec;
    procedure Assign(var H: THook);
    procedure Run;
  end;

function Twice(X: Integer): Integer; stdcall;
begin
  Result := X * 2;
end;

function Thrice(X: Integer): Integer; stdcall;
begin
  Result := X * 3;
end;

function PlainTwice(X: Integer): Integer;
begin
  Result := X * 2;
end;

function Fails(X: Integer): Integer; stdcall;
begin
  raise Exception.Create('failed ' + IntToStr(X));
end;

function PlainFails(X: Integer): Integer;
begin
  raise Exception.Create('plain failed ' + IntToStr(X));
end;

procedure SetHook(var H: THook);
begin
  H := Thrice;
end;

procedure GetHook(out H: THook);
begin
  H := Twice;
end;

procedure SwapHook(var H: THook);
begin
  if @H = @Twice then
    H := Thrice
  else
    H := Twice;
end;

procedure SetPlain(var P: TPlain);
begin
  P := PlainTwice;
end;

procedure Store(var R: TRec; H: THook);
begin
  R.Hook := H;
end;

procedure THolder.Assign(var H: THook);
begin
  H := Fails;
end;

procedure THolder.Run;
begin
  Assign(R.Hook);
  try
    WriteLn('method not reached ', R.Hook(2));
  except
    on E: Exception do WriteLn('method caught ', E.Message);
  end;
end;

procedure Routines;
var
  R: TRec;
  P: PRec;
  H: THook;
begin
  H := Twice;
  R.Hook := H;
  WriteLn('stored ', R.Hook(5), ' ', @R.Hook = @Twice);
  Store(R, Thrice);
  WriteLn('parameter ', R.Hook(5), ' ', @R.Hook = @Thrice);
  SetHook(R.Hook);
  WriteLn('var ', R.Hook(5), ' ', @R.Hook = @Thrice);
  GetHook(R.Hook);
  WriteLn('out ', R.Hook(5), ' ', @R.Hook = @Twice);
  SwapHook(R.Hook);
  WriteLn('swapped ', R.Hook(5), ' ', @R.Hook = @Thrice);
  New(P);
  SetHook(P^.Hook);
  SwapHook(P^.Hook);
  WriteLn('pointer ', P^.Hook(6), ' ', @P^.Hook = @Twice);
  Dispose(P);
  SetPlain(R.Plain);
  WriteLn('plain var ', R.Plain(5));
  GetHook(R.Hook);
  H := R.Hook;
  WriteLn('read ', H(4), ' ', @H = @Twice, ' ', @H = @R.Hook);
  R.Hook := Fails;
  try
    R.Hook(7);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  R.Plain := PlainFails;
  try
    R.Plain(8);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  H := R.Hook;
  try
    H(9);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  try
    try
      R.Hook(10);
    finally
      WriteLn('finally');
    end;
  except
    on E: Exception do WriteLn('caught after finally ', E.Message);
  end;
  R.Process := GetProcAddress(GetModuleHandle('kernel32.dll'), 'GetCurrentProcessId');
  WriteLn('Windows'' code ', R.Process() = GetCurrentProcessId);
end;

var
  Holder: THolder;
  U: TUnitRec;
  G: TRec;
begin
  Routines;
  Holder := THolder.Create;
  Holder.Run;
  Holder.Free;
  UnitSet(U.Hook);
  WriteLn('unit ', UnitCall(U, 4), ', ', UnitCall(U, -1), ', ', @U.Hook = @UnitTimes);
  G.Hook := Fails;
  try
    G.Hook(11);
  except
    on E: Exception do WriteLn('main caught ', E.Message);
  end;
  SetHook(G.Hook);
  WriteLn('main ', G.Hook(7));
end.

(* Output:
stored 10 TRUE
parameter 15 TRUE
var 15 TRUE
out 10 TRUE
swapped 15 TRUE
pointer 12 TRUE
plain var 10
read 8 TRUE TRUE
caught failed 7
caught plain failed 8
caught failed 9
finally
caught after finally failed 10
Windows' code TRUE
method not reached method caught failed 2
unit 40, EArgumentException unit negative, TRUE
main caught failed 11
main 21
*)
