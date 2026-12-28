program InterfaceResultCounts;

{ A function's interface result, counted as dcc64 37.0 counts it (TO-DO-PAS "Native Pascal: A Function's Interface Result
  Counted Once"): by what Result is given alone (an assignment, a QueryInterface into it, Exit(V), an as cast, another
  function's result), as it returns, whatever returns it (its end, Exit, Exit in a try with a finally), a method's, a
  property's reader's, a generic function's and an anonymous method's too, taken by a local as it is or kept to the
  routine's end in an expression. A class with its own QueryInterface, _AddRef and _Release shows the calls. dcc64's
  output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
    function Foo: Integer;
  end;

  TLogged = class(TObject, IInterface, IFoo)
    Count: Integer;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function _AddRef: Integer; stdcall;
    function _Release: Integer; stdcall;
    function Foo: Integer;
    function Method: IFoo;
    function GetAsFoo: IFoo;
    property AsFoo: IFoo read GetAsFoo;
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

function TLogged.Foo: Integer;
begin
  Result := 7;
end;

function TLogged.Method: IFoo;
begin
  Result := Self;
end;

function TLogged.GetAsFoo: IFoo;
begin
  Result := Self;
end;

function Make(L: TLogged): IFoo;
begin
  Result := L;
end;

function Query(L: TLogged): IFoo;
begin
  L.QueryInterface(IFoo, Result);
end;

function Twice(L: TLogged): IFoo;
begin
  Result := L;
  Result := L;
end;

function ExitWith(L: TLogged): IFoo;
begin
  Exit(L);
end;

function InTry(L: TLogged): IFoo;
begin
  try
    Result := L;
    Exit;
  finally
    WriteLn(' finally');
  end;
end;

function Chain(L: TLogged): IFoo;
begin
  Result := Make(L);
end;

function NilResult: IFoo;
begin
end;

function AsResult(L: TLogged): IFoo;
begin
  Result := L as IFoo;
end;

class function TPass.Pass<T>(const Value: T): T;
begin
  Result := Value;
end;

procedure Run(L: TLogged);
var
  F, G: IFoo;
  Fn: TFunc<IFoo>;
begin
  WriteLn('make');
  F := Make(L);
  WriteLn('make again');
  F := Make(L);
  WriteLn('nil');
  F := nil;
  WriteLn('expression');
  WriteLn(' foo ', Make(L).Foo);
  WriteLn('query');
  F := Query(L);
  F := nil;
  WriteLn('twice');
  F := Twice(L);
  F := nil;
  WriteLn('exit');
  F := ExitWith(L);
  F := nil;
  WriteLn('try');
  F := InTry(L);
  F := nil;
  WriteLn('chain');
  F := Chain(L);
  F := nil;
  WriteLn('nil result');
  F := NilResult;
  WriteLn(' nil ', F = nil);
  WriteLn('as');
  F := AsResult(L);
  F := nil;
  WriteLn('method');
  F := L.Method;
  F := nil;
  WriteLn('property');
  F := L.AsFoo;
  F := nil;
  WriteLn('generic');
  G := L;
  F := TPass.Pass<IFoo>(G);
  F := nil;
  G := nil;
  WriteLn('anonymous');
  Fn := function: IFoo
    begin
      Result := L;
    end;
  F := Fn();
  F := nil;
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
 foo   addref 1
7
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
try
  addref 2
 finally
  release 1
chain
  addref 2
  release 1
nil result
 nil TRUE
as
  query
  addref 2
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
run end
  release 0
count 0
end
*)
