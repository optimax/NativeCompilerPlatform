program ComInterfaceResultCounts;

{ A function's COM interface result, counted as dcc64 37.0 counts it (TO-DO-PAS "Native Pascal: A Function's COM
  Interface Result Counted Once"): by what Result is given alone (an assignment, a QueryInterface into it, Exit(V), an
  as cast, another function's result, a descendant's), as it returns, whatever returns it (its end, Exit in a loop, in
  an if, in a try with a finally), a method's, a property's reader's, a generic function's and an anonymous method's
  too, taken by a local as it is or kept to the routine's end in an expression. A class with its own QueryInterface,
  _AddRef and _Release shows the calls. Written for these checks; dcc64's output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  ICom = interface(IUnknown)
    ['{44444444-2222-4333-8444-555555555571}']
    function Com: Integer; stdcall;
  end;

  ICom2 = interface(ICom)
    ['{44444444-2222-4333-8444-555555555572}']
    function Com2: Integer; stdcall;
  end;

  TLogged = class(TObject, IInterface, ICom, ICom2)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Com: Integer; stdcall;
    function Com2: Integer; stdcall;
    function Method: ICom;
    function GetAsCom: ICom;
    property AsCom: ICom read GetAsCom;
  end;

  TPass = class
    class function Pass<T>(const Value: T): T;
  end;

function TLogged.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  WriteLn('  query');
  if GetInterface(IID, Obj) then
    Result := 0
  else
    Result := E_NOINTERFACE;
end;

function TLogged._AddRef: Integer;
begin
  Inc(Count);
  WriteLn('  addref ', Count);
  Result := Count;
end;

function TLogged._Release: Integer;
begin
  Dec(Count);
  WriteLn('  release ', Count);
  Result := Count;
end;

function TLogged.Com: Integer;
begin
  Result := 7;
end;

function TLogged.Com2: Integer;
begin
  Result := 8;
end;

function TLogged.Method: ICom;
begin
  Result := Self;
end;

function TLogged.GetAsCom: ICom;
begin
  Result := Self;
end;

function Make(L: TLogged): ICom;
begin
  Result := L;
end;

function Make2(L: TLogged): ICom2;
begin
  Result := L;
end;

function Query(L: TLogged): ICom;
begin
  L.QueryInterface(ICom, Result);
end;

function Twice(L: TLogged): ICom;
begin
  Result := L;
  Result := L;
end;

function ExitWith(L: TLogged): ICom;
begin
  Exit(L);
end;

function ExitInLoop(L: TLogged; N: Integer): ICom;
var
  I: Integer;
begin
  for I := 1 to N do
    if I = 2 then
    begin
      Result := L;
      Exit;
    end;
  WriteLn(' after loop');
end;

function ExitInIf(L: TLogged; Early: Boolean): ICom;
begin
  if Early then Exit(L);
  Result := Make(L);
end;

function InTry(L: TLogged): ICom;
begin
  try
    Result := L;
    Exit;
  finally
    WriteLn(' finally');
  end;
end;

function Chain(L: TLogged): ICom;
begin
  Result := Make(L);
end;

function ChainBase(L: TLogged): ICom;
begin
  Result := Make2(L);
end;

function NilResult: ICom;
begin
end;

function AsResult(L: TLogged): ICom;
begin
  Result := L as ICom;
end;

function FromBase(L: TLogged): ICom;
var
  C2: ICom2;
begin
  C2 := L;
  Result := C2;
end;

class function TPass.Pass<T>(const Value: T): T;
begin
  Result := Value;
end;

procedure Run(L: TLogged);
var
  F, G: ICom;
  F2: ICom2;
  Fn: TFunc<ICom>;
begin
  WriteLn('make');
  F := Make(L);
  WriteLn('make again');
  F := Make(L);
  WriteLn('nil');
  F := nil;
  WriteLn('expression');
  WriteLn(' com ', Make(L).Com);
  WriteLn('descendant');
  F2 := Make2(L);
  F2 := nil;
  WriteLn('query');
  F := Query(L);
  F := nil;
  WriteLn('twice');
  F := Twice(L);
  F := nil;
  WriteLn('exit');
  F := ExitWith(L);
  F := nil;
  WriteLn('exit in loop');
  F := ExitInLoop(L, 3);
  F := nil;
  F := ExitInLoop(L, 1);
  WriteLn(' nil ', F = nil);
  WriteLn('exit in if');
  F := ExitInIf(L, True);
  F := nil;
  F := ExitInIf(L, False);
  F := nil;
  WriteLn('try');
  F := InTry(L);
  F := nil;
  WriteLn('chain');
  F := Chain(L);
  F := nil;
  WriteLn('chain base');
  F := ChainBase(L);
  F := nil;
  WriteLn('nil result');
  F := NilResult;
  WriteLn(' nil ', F = nil);
  WriteLn('as');
  F := AsResult(L);
  F := nil;
  WriteLn('from base');
  F := FromBase(L);
  F := nil;
  WriteLn('method');
  F := L.Method;
  F := nil;
  WriteLn('property');
  F := L.AsCom;
  F := nil;
  WriteLn('generic');
  G := L;
  F := TPass.Pass<ICom>(G);
  F := nil;
  G := nil;
  WriteLn('anonymous');
  Fn := function: ICom
    begin
      Result := L;
    end;
  F := Fn();
  F := nil;
  WriteLn('anonymous exit');
  Fn := function: ICom
    begin
      if L <> nil then Exit(L);
      Result := nil;
    end;
  F := Fn();
  F := nil;
  Fn := nil;
  WriteLn('run end');
end;

var
  L: TLogged;
begin
  L := TLogged.Create;
  Run(L);
  WriteLn('count ', L.Count);
  L.Free;
  WriteLn('end');
end.

(* Output:
make
  addref 1
make again
  addref 2
  release 1
nil
  release 0
expression
 com   addref 1
7
descendant
  addref 2
  release 1
query
  query
  addref 2
  release 1
twice
  addref 2
  addref 3
  release 2
  release 1
exit
  addref 2
  release 1
exit in loop
  addref 2
  release 1
 after loop
 nil TRUE
exit in if
  addref 2
  release 1
  addref 2
  release 1
try
  addref 2
 finally
  release 1
chain
  addref 2
  release 1
chain base
  addref 2
  release 1
nil result
 nil TRUE
as
  query
  addref 2
  release 1
from base
  addref 2
  addref 3
  release 2
  release 1
method
  addref 2
  release 1
property
  addref 2
  release 1
generic
  addref 2
  addref 3
  release 2
  release 1
anonymous
  addref 2
  release 1
anonymous exit
  addref 2
  release 1
run end
  release 0
count 0
end
*)
