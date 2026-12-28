program ClassConstructorUses;
{ Which types' class constructors run (TO-DO-PAS "Native Pascal: Class Constructors and Class Destructors"): those the
  program uses, as dcc64's linker keeps them. A use: a global variable of the type, of a class or a record; a local variable
  or a function's result of a record type; a typed constant; an is, an as, a class as a value; a static class method's call;
  an object created, which uses its class's ancestors too, their class destructors run after its own. No use: a local
  variable of a class type, a parameter's type, a routine never called, a pointer's or an array's element's type, a
  typecast, SizeOf. }

{$APPTYPE CONSOLE}

type
  TGlobalClass = class
    class constructor Create;
  end;
  TGlobalRecord = record
    F: Integer;
    class constructor Create;
  end;
  TParameterOnly = class
    class constructor Create;
  end;
  TIsOnly = class
    class constructor Create;
  end;
  TAncestor = class
    class constructor Create;
    class destructor Destroy;
  end;
  TDescendant = class(TAncestor)
    class constructor Create;
    class destructor Destroy;
  end;
  TStaticOnly = class
    class constructor Create;
    class procedure Hello; static;
  end;
  TSizeOnly = record
    A, B: Integer;
    class constructor Create;
  end;
  TWithMethod = record
    F: Integer;
    class constructor Create;
    function Twice: Integer;
  end;
  TLocalClass = class
    class constructor Create;
  end;
  TLocalRecord = record
    F: Integer;
    class constructor Create;
  end;
  TUncalledLocal = class
    class constructor Create;
  end;
  TPointed = record
    F: Integer;
    class constructor Create;
  end;
  TElement = record
    F: Integer;
    class constructor Create;
  end;
  TCastOnly = class
    class constructor Create;
  end;
  TReferenceOnly = class
    class constructor Create;
  end;
  TConstantRecord = record
    F: Integer;
    class constructor Create;
  end;
  TResultRecord = record
    F: Integer;
    class constructor Create;
  end;
  TAsOnly = class
    class constructor Create;
  end;

class constructor TGlobalClass.Create; begin WriteLn('TGlobalClass'); end;
class constructor TGlobalRecord.Create; begin WriteLn('TGlobalRecord'); end;
class constructor TParameterOnly.Create; begin WriteLn('TParameterOnly'); end;
class constructor TIsOnly.Create; begin WriteLn('TIsOnly'); end;
class constructor TAncestor.Create; begin WriteLn('TAncestor'); end;
class destructor TAncestor.Destroy; begin WriteLn('TAncestor''s class destructor'); end;
class constructor TDescendant.Create; begin WriteLn('TDescendant'); end;
class destructor TDescendant.Destroy; begin WriteLn('TDescendant''s class destructor'); end;
class constructor TStaticOnly.Create; begin WriteLn('TStaticOnly'); end;
class procedure TStaticOnly.Hello; begin WriteLn('Hello'); end;
class constructor TSizeOnly.Create; begin WriteLn('TSizeOnly'); end;
class constructor TWithMethod.Create; begin WriteLn('TWithMethod'); end;
function TWithMethod.Twice: Integer; begin Result := F * 2; end;
class constructor TLocalClass.Create; begin WriteLn('TLocalClass'); end;
class constructor TLocalRecord.Create; begin WriteLn('TLocalRecord'); end;
class constructor TUncalledLocal.Create; begin WriteLn('TUncalledLocal'); end;
class constructor TPointed.Create; begin WriteLn('TPointed'); end;
class constructor TElement.Create; begin WriteLn('TElement'); end;
class constructor TCastOnly.Create; begin WriteLn('TCastOnly'); end;
class constructor TReferenceOnly.Create; begin WriteLn('TReferenceOnly'); end;
class constructor TConstantRecord.Create; begin WriteLn('TConstantRecord'); end;
class constructor TResultRecord.Create; begin WriteLn('TResultRecord'); end;
class constructor TAsOnly.Create; begin WriteLn('TAsOnly'); end;

procedure Take(P: TParameterOnly);
begin
  WriteLn('Take ', Assigned(P));
end;

procedure Locals;
var
  L: TLocalClass;
  R: TLocalRecord;
begin
  L := nil;
  R.F := 1;
  WriteLn('Locals ', Assigned(L), ' ', R.F);
end;

procedure Uncalled;
var
  U: TUncalledLocal;
begin
  U := nil;
  WriteLn(Assigned(U));
end;

function MakeResult: TResultRecord;
begin
  Result.F := 7;
end;

const
  Constant: TConstantRecord = (F: 5);

var
  GlobalClass: TGlobalClass;
  GlobalRecord: TGlobalRecord;
  WithMethod: TWithMethod;
  Pointed: ^TPointed;
  Elements: array[0..1] of TElement;
  O: TObject;
  Reference: TClass;
begin
  WriteLn('main');
  GlobalClass := nil;
  WriteLn(Assigned(GlobalClass));
  GlobalRecord.F := 3;
  WriteLn(GlobalRecord.F);
  Take(nil);
  O := TObject.Create;
  WriteLn(O is TIsOnly);
  O.Free;
  O := TDescendant.Create;
  O.Free;
  TStaticOnly.Hello;
  WriteLn(SizeOf(TSizeOnly));
  WithMethod.F := 4;
  WriteLn(WithMethod.Twice);
  Locals;
  Pointed := nil;
  WriteLn(Assigned(Pointed));
  Elements[0].F := 2;
  WriteLn(Elements[0].F);
  O := nil;
  WriteLn(Assigned(TCastOnly(O)));
  Reference := TReferenceOnly;
  WriteLn(Reference <> nil);
  WriteLn(Constant.F);
  WriteLn(MakeResult.F);
  WriteLn(Assigned(O as TAsOnly));
end.

(* Output:
TGlobalClass
TGlobalRecord
TIsOnly
TAncestor
TDescendant
TStaticOnly
TWithMethod
TLocalRecord
TReferenceOnly
TConstantRecord
TResultRecord
TAsOnly
main
FALSE
3
Take FALSE
FALSE
Hello
8
8
Locals FALSE 1
FALSE
2
FALSE
TRUE
5
7
FALSE
TDescendant's class destructor
TAncestor's class destructor
*)
