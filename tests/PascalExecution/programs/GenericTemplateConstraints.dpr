program GenericTemplateConstraints;
{ Comparisons, is, as and calls through a class or an interface constraint in generic routines lowered once as templates
  (TO-DO-PAS "Native Pascal: Comparisons, is, as and Constrained Calls in Generic Routines as Templates";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2): values of a type parameter of the class constraint
  compared with nil, with Default(T) and with each other, given to Assigned, tested and cast with is and as of a class, an
  object tested and cast with is, is not and as of the type parameter (a failed cast an EInvalidCast, a class constructor run
  by the class's use, through a template that calls another too), fields, properties read and written, methods, virtual
  methods and class methods reached on them as the constraint's (TBase's even at TDerived, TObject's ClassName and
  InheritsFrom); an interface constraint's methods called on a value of the type parameter at a class, which counts no
  reference, and its value compared with nil and given to Assigned; a comparison of an unconstrained type parameter's values,
  which the frontend still specializes. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{6F1A5A4E-1D53-4D59-9D63-2C1B6C6C7A10}']
    function Name: string;
    procedure Rename(const S: string);
  end;
  TBase = class
    Tag: Integer;
    function Who: string;
    function Kind: string; virtual;
    class function Made: string;
    function GetTagged: Integer;
    procedure SetTagged(Value: Integer);
    property Tagged: Integer read GetTagged write SetTagged;
  end;
  TDerived = class(TBase)
    function Who: string;
    function Kind: string; override;
  end;
  TLate = class(TBase)
    class constructor Create;
  end;
  TLater = class(TBase)
    class constructor Create;
  end;
  TFoo = class(TInterfacedObject, IFoo)
    FName: string;
    destructor Destroy; override;
    function Name: string;
    procedure Rename(const S: string);
  end;

  TU = class
    class function Same<T: class>(const A, B: T): Boolean; static;
    class function Differ<T: class>(A, B: T): Boolean; static;
    class function IsNil<T: class>(A: T): string; static;
    class function IsDefault<T: class>(const A: T): Boolean; static;
    class function IsDerived<T: TBase>(A: T): Boolean; static;
    class function AsBase<T: class>(A: T): string; static;
    class function AsT<T: class>(O: TObject): T; static;
    class function AsVia<T: class>(O: TObject): T; static;
    class function IsT<T: TBase>(O: TObject): Boolean; static;
    class function IsNotT<T: TBase>(O: TObject): Boolean; static;
    class function Pick<T: TBase>(O: TObject; const Fallback: T): T; static;
    class function Call<T: TBase>(A: T): string; static;
    class function Again<T: TBase>(A: T): string; static;
    class procedure SetTag<T: TBase>(A: T; Value: Integer); static;
    class function Names<T: class>(A: T): string; static;
    class function NamesVia<T: class>(A: T): string; static;
    class function Freed<T: class>(var A: T): Boolean; static;
    class function ViaFoo<T: IFoo>(A: T): string; static;
    class function FooNil<T: IFoo>(const A: T): string; static;
    class function Eq<T>(const A, B: T): Boolean; static;
  end;

var
  FreedCount: Integer;

function TBase.Who: string; begin Result := 'base who'; end;
function TBase.Kind: string; begin Result := 'base kind'; end;
class function TBase.Made: string; begin Result := 'made ' + ClassName; end;
function TBase.GetTagged: Integer; begin Result := Tag * 10; end;
procedure TBase.SetTagged(Value: Integer); begin Tag := Value div 10; end;
function TDerived.Who: string; begin Result := 'derived who'; end;
function TDerived.Kind: string; begin Result := 'derived kind'; end;
class constructor TLate.Create; begin WriteLn('late class constructor'); end;
class constructor TLater.Create; begin WriteLn('later class constructor'); end;
destructor TFoo.Destroy; begin Inc(FreedCount); inherited; end;
function TFoo.Name: string; begin Result := 'foo ' + FName + ' ' + IntToStr(RefCount); end;
procedure TFoo.Rename(const S: string); begin FName := S; end;

class function TU.Same<T>(const A, B: T): Boolean; begin Result := A = B; end;
class function TU.Differ<T>(A, B: T): Boolean; begin Result := (A <> B) and (nil <> A); end;
class function TU.IsNil<T>(A: T): string;
begin
  Result := BoolToStr(A = nil, True) + ' ' + BoolToStr(Assigned(A), True) + ' ' + BoolToStr(A <> nil, True);
end;
class function TU.IsDefault<T>(const A: T): Boolean; begin Result := A = Default(T); end;
class function TU.IsDerived<T>(A: T): Boolean; begin Result := A is TDerived; end;
class function TU.AsBase<T>(A: T): string; begin Result := (A as TBase).Who; end;
class function TU.AsT<T>(O: TObject): T; begin Result := O as T; end;
class function TU.AsVia<T>(O: TObject): T; begin Result := AsT<T>(O); end;
class function TU.IsT<T>(O: TObject): Boolean; begin Result := O is T; end;
class function TU.IsNotT<T>(O: TObject): Boolean; begin Result := O is not T; end;
class function TU.Pick<T>(O: TObject; const Fallback: T): T;
begin
  if O is T then Result := T(O) else Result := Fallback;
end;
class function TU.Call<T>(A: T): string;
begin
  A.Tag := A.Tag + 1;
  Result := A.Who + ', ' + A.Kind + ', ' + A.Made + ', ' + IntToStr(A.Tag) + ', ' + IntToStr(A.Tagged);
end;
class function TU.Again<T>(A: T): string; begin Result := Call<T>(A) + ' again'; end;
class procedure TU.SetTag<T>(A: T; Value: Integer); begin A.Tagged := Value; end;
class function TU.Names<T>(A: T): string; begin Result := A.ClassName + ' ' + BoolToStr(A.InheritsFrom(TBase), True); end;
class function TU.NamesVia<T>(A: T): string; begin Result := Names<T>(A) + ' via'; end;
class function TU.Freed<T>(var A: T): Boolean;
begin
  Result := A <> nil;
  A.Free;
  A := nil;
end;
class function TU.ViaFoo<T>(A: T): string; begin A.Rename('x'); Result := A.Name + ' ' + A.Name; end;
class function TU.FooNil<T>(const A: T): string;
begin
  Result := BoolToStr(A = nil, True) + ' ' + BoolToStr(A <> nil, True) + ' ' + BoolToStr(Assigned(A), True);
end;
class function TU.Eq<T>(const A, B: T): Boolean; begin Result := A = B; end;

var
  B, B2: TBase;
  D: TDerived;
  F: TFoo;
  O: TObject;
begin
  B := TBase.Create;
  D := TDerived.Create;
  O := D;
  WriteLn('same: ', TU.Same<TBase>(B, B), ' ', TU.Same<TBase>(B, D), ' ', TU.Same<TObject>(O, D));
  WriteLn('differ: ', TU.Differ<TBase>(B, D), ' ', TU.Differ<TBase>(B, B), ' ', TU.Differ<TBase>(nil, B));
  WriteLn('nil: ', TU.IsNil<TBase>(nil), ' / ', TU.IsNil<TDerived>(D));
  WriteLn('default: ', TU.IsDefault<TBase>(nil), ' ', TU.IsDefault<TObject>(O));
  WriteLn('is: ', TU.IsDerived<TBase>(B), ' ', TU.IsDerived<TBase>(D), ' ', TU.IsDerived<TBase>(nil));
  WriteLn('as: ', TU.AsBase<TObject>(O), ' ', TU.AsBase<TDerived>(D));
  WriteLn('as T: ', TU.AsT<TBase>(D).Who, ' ', TU.AsT<TDerived>(O).Who, ' ', TU.AsT<TBase>(nil) = nil);
  try
    TU.AsT<TDerived>(B);
  except
    on E: Exception do WriteLn('as T failed: ', E.ClassName);
  end;
  WriteLn('as via: ', TU.AsVia<TBase>(D).Who, ' ', TU.AsVia<TDerived>(nil) = nil, ' ', TU.AsVia<TLater>(nil) = nil);
  WriteLn('is T: ', TU.IsT<TBase>(D), ' ', TU.IsT<TDerived>(B), ' ', TU.IsT<TDerived>(O), ' ', TU.IsT<TBase>(nil), ' ', TU.IsT<TLate>(B));
  WriteLn('is not T: ', TU.IsNotT<TBase>(D), ' ', TU.IsNotT<TDerived>(B), ' ', TU.IsNotT<TBase>(nil));
  WriteLn('pick: ', TU.Pick<TDerived>(B, D).Who, ' ', TU.Pick<TDerived>(O, nil).Who);
  WriteLn('call: ', TU.Call<TBase>(B), ' | ', TU.Call<TDerived>(D), ' | ', TU.Call<TBase>(D));
  WriteLn('again: ', TU.Again<TDerived>(D));
  TU.SetTag<TDerived>(D, 70);
  TU.SetTag<TBase>(B, 40);
  WriteLn('set tag: ', D.Tag, ' ', B.Tag);
  WriteLn('names: ', TU.Names<TBase>(D), ' ', TU.Names<TObject>(B), ' ', TU.NamesVia<TObject>(O));
  F := TFoo.Create;
  WriteLn('via foo: ', TU.ViaFoo<TFoo>(F), ' freed ', FreedCount);
  WriteLn('foo nil: ', TU.FooNil<TFoo>(F), ' / ', TU.FooNil<TFoo>(nil), ' freed ', FreedCount);
  F.Free;
  WriteLn('freed foo: ', FreedCount);
  B2 := TBase.Create;
  WriteLn('freed: ', TU.Freed<TBase>(B2), ' ', B2 = nil, ' ', TU.Freed<TBase>(B2));
  WriteLn('eq: ', TU.Eq<Integer>(3, 3), ' ', TU.Eq<Char>('a', 'b'), ' ', TU.Eq<TObject>(O, D), ' ', TU.Eq<string>('x', 'x'));
  D.Free;
  B.Free;
end.

(* Output:
late class constructor
later class constructor
same: TRUE FALSE TRUE
differ: TRUE FALSE FALSE
nil: True False False / False True True
default: TRUE FALSE
is: FALSE TRUE FALSE
as: base who base who
as T: base who derived who TRUE
as T failed: EInvalidCast
as via: base who TRUE TRUE
is T: TRUE FALSE TRUE FALSE FALSE
is not T: FALSE TRUE TRUE
pick: derived who derived who
call: base who, base kind, made TBase, 1, 10 | base who, derived kind, made TDerived, 1, 10 | base who, derived kind, made TDerived, 2, 20
again: base who, derived kind, made TDerived, 3, 30 again
set tag: 7 4
names: TDerived True TBase True TDerived True via
via foo: foo x 0 foo x 0 freed 0
foo nil: False True True / True False False freed 0
freed foo: 1
freed: TRUE TRUE FALSE
eq: TRUE FALSE TRUE TRUE
*)
