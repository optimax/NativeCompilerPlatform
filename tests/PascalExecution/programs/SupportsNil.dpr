program SupportsNil;

{ Supports(nil, IFoo), as dcc64 37.0 compiles it (TO-DO-PAS "Native Pascal: Supports of nil"): SysUtils' overload of a
  TObject, which returns False, of those of an IInterface, a TObject and a TClass, with the reference found and without.
  nil chooses among overloads as dcc64 ranks it: an untyped pointer first, then a typed pointer, a procedural type or a
  method pointer, a class, an interface or a reference to type, a class reference, a dynamic array; of two classes,
  interfaces or class references the one that descends from the other, a reference to type before IInterface. dcc64's
  output. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{11111111-2222-4333-8444-555555555551}']
    function Foo: Integer;
  end;

  IFooChild = interface(IFoo)
    ['{11111111-2222-4333-8444-555555555552}']
  end;

  TFoo = class
  end;

  TFooChild = class(TFoo)
  end;

  TFooClass = class of TFoo;
  TFooChildClass = class of TFooChild;
  TPlainProc = procedure;
  TMethodProc = procedure of object;
  TRefProc = reference to procedure;
  TIntArray = array of Integer;

function S(const Instance: IInterface; const IID: TGUID; out Intf): string; overload;
begin
  Result := 'IInterface out';
end;

function S(const Instance: TObject; const IID: TGUID; out Intf): string; overload;
begin
  Result := 'TObject out';
end;

function S(const Instance: IInterface; const IID: TGUID): string; overload;
begin
  Result := 'IInterface';
end;

function S(const Instance: TObject; const IID: TGUID): string; overload;
begin
  Result := 'TObject';
end;

function S(const AClass: TClass; const IID: TGUID): string; overload;
begin
  Result := 'TClass';
end;

function PointerOrPChar(P: Pointer): string; overload; begin Result := 'Pointer'; end;
function PointerOrPChar(P: PChar): string; overload; begin Result := 'PChar'; end;

function PointerOrClass(P: TClass): string; overload; begin Result := 'TClass'; end;
function PointerOrClass(P: Pointer): string; overload; begin Result := 'Pointer'; end;

function PCharOrProc(P: PChar): string; overload; begin Result := 'PChar'; end;
function PCharOrProc(P: TPlainProc): string; overload; begin Result := 'TPlainProc'; end;

function ProcOrObject(P: TPlainProc): string; overload; begin Result := 'TPlainProc'; end;
function ProcOrObject(P: TObject): string; overload; begin Result := 'TObject'; end;

function MethodOrObject(P: TObject): string; overload; begin Result := 'TObject'; end;
function MethodOrObject(P: TMethodProc): string; overload; begin Result := 'TMethodProc'; end;

function ObjectOrInterface(P: IInterface): string; overload; begin Result := 'IInterface'; end;
function ObjectOrInterface(P: TObject): string; overload; begin Result := 'TObject'; end;

function ObjectOrChild(P: TObject): string; overload; begin Result := 'TObject'; end;
function ObjectOrChild(P: TFooChild): string; overload; begin Result := 'TFooChild'; end;

function InterfaceOrChild(P: IInterface): string; overload; begin Result := 'IInterface'; end;
function InterfaceOrChild(P: IFooChild): string; overload; begin Result := 'IFooChild'; end;

function InterfaceOrReference(P: IInterface): string; overload; begin Result := 'IInterface'; end;
function InterfaceOrReference(P: TRefProc): string; overload; begin Result := 'TRefProc'; end;

function InterfaceOrClass(P: TClass): string; overload; begin Result := 'TClass'; end;
function InterfaceOrClass(P: IFoo): string; overload; begin Result := 'IFoo'; end;

function ReferenceOrClass(P: TFooClass): string; overload; begin Result := 'TFooClass'; end;
function ReferenceOrClass(P: TRefProc): string; overload; begin Result := 'TRefProc'; end;

function ClassOrChild(P: TFooClass): string; overload; begin Result := 'TFooClass'; end;
function ClassOrChild(P: TFooChildClass): string; overload; begin Result := 'TFooChildClass'; end;

function ClassOrArray(P: TIntArray): string; overload; begin Result := 'TIntArray'; end;
function ClassOrArray(P: TClass): string; overload; begin Result := 'TClass'; end;

var
  F: IFoo;
begin
  WriteLn('Supports ', Supports(nil, IFoo));
  F := nil;
  WriteLn('Supports out ', Supports(nil, IFoo, F), ' ', F = nil);
  WriteLn('S ', S(nil, IFoo));
  WriteLn('S out ', S(nil, IFoo, F));
  WriteLn('Pointer or PChar ', PointerOrPChar(nil));
  WriteLn('Pointer or class reference ', PointerOrClass(nil));
  WriteLn('PChar or procedure ', PCharOrProc(nil));
  WriteLn('procedure or object ', ProcOrObject(nil));
  WriteLn('method or object ', MethodOrObject(nil));
  WriteLn('object or interface ', ObjectOrInterface(nil));
  WriteLn('object or child ', ObjectOrChild(nil));
  WriteLn('interface or child ', InterfaceOrChild(nil));
  WriteLn('interface or reference ', InterfaceOrReference(nil));
  WriteLn('interface or class ', InterfaceOrClass(nil));
  WriteLn('reference or class ', ReferenceOrClass(nil));
  WriteLn('class or child ', ClassOrChild(nil));
  WriteLn('class or array ', ClassOrArray(nil));
end.
(* Output:
Supports FALSE
Supports out FALSE TRUE
S TObject
S out TObject out
Pointer or PChar Pointer
Pointer or class reference Pointer
PChar or procedure PChar
procedure or object TPlainProc
method or object TMethodProc
object or interface TObject
object or child TFooChild
interface or child IFooChild
interface or reference TRefProc
interface or class IFoo
reference or class TRefProc
class or child TFooChildClass
class or array TClass
*)
