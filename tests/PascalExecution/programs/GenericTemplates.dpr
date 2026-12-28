program GenericTemplates;
{ Generic routines lowered once, as HNIR templates (TO-DO-PAS "Native Pascal: Generic Definitions Lowered Once as
  Templates"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 1 and item 8): class, static and
  instance generic methods of a class and of a record that ask SizeOf, GetTypeKind, IsManagedType and HasWeakRef of their
  type parameter, call one another (recursion, two that call each other), and hold, pass, swap and cast values of a type
  parameter constrained to classes; a template's instance as a plain procedural value, a method pointer and an address
  (its thunk the instance's own), compared. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo;

type
  TNotify = procedure(Sender: TObject) of object;
  TPlain = procedure(X: Integer);
  TColor = (Red, Green, Blue);
  TColors = set of TColor;
  TPoint = record X, Y: Integer; end;
  TNamed = record Name: string; N: Integer; end;
  TTriple = array[0..2] of Word;

  TAnimal = class
    Legs: Integer;
  end;
  TDog = class(TAnimal);

  TSizer = function: Integer;
  TDepth = function(N: Integer): Integer;
  TDescriber = function: string of object;

  TG = class
    class function Size<T>: Integer; static;
    class function Kind<T>: string; static;
    class function Twice<T>: Integer; static;
    class function Depth<T>(N: Integer): Integer; static;
    class function Ping<T>(N: Integer): Integer; static;
    class function Pong<T>(N: Integer): Integer; static;
    class function Managed<T>: Boolean; static;
    class function Weak<T: class>: Boolean; static;
    class function Pick<T: class>(A, B: T; First: Boolean): T; static;
    class function Swap<T: class>(var A, B: T): Integer; static;
    class function AsObject<T: class>(A: T): TObject; static;
    class function FromObject<T: class>(O: TObject): T; static;
    class function Nothing<T: class>: T; static;
    class function Keep<T: TAnimal>(const A: T): T; static;
    class function Exchanged<T: class>(var Target: T; Value: T): T; static;
  end;

  TUtil = class
    Name: string;
    class function Named<T>: string;
    function Describe<T>: string;
  end;

  TRec = record
    Factor: Integer;
    class function Size<T>: Integer; static;
    function Scaled<T>: Integer;
  end;

class function TG.Size<T>: Integer;
begin
  Result := SizeOf(T);
end;

class function TG.Kind<T>: string;
begin
  Result := GetEnumName(TypeInfo(TTypeKind), Ord(GetTypeKind(T)));
end;

class function TG.Twice<T>: Integer;
begin
  Result := TG.Size<T> * 2;
end;

class function TG.Depth<T>(N: Integer): Integer;
begin
  if N = 0 then Result := SizeOf(T) else Result := Depth<T>(N - 1) + 1;
end;

class function TG.Ping<T>(N: Integer): Integer;
begin
  Result := Pong<T>(N) + 1;
end;

class function TG.Pong<T>(N: Integer): Integer;
begin
  if N <= 0 then Result := SizeOf(T) else Result := Ping<T>(N - 1) + 100;
end;

class function TG.Managed<T>: Boolean;
begin
  Result := IsManagedType(T);
end;

class function TG.Weak<T>: Boolean;
begin
  Result := System.HasWeakRef(T);
end;

class function TG.Pick<T>(A, B: T; First: Boolean): T;
begin
  if First then Result := A else Result := B;
end;

class function TG.Swap<T>(var A, B: T): Integer;
var
  Temp: T;
begin
  Temp := A;
  A := B;
  B := Temp;
  Result := SizeOf(T);
end;

class function TG.AsObject<T>(A: T): TObject;
begin
  Result := TObject(A);
end;

class function TG.FromObject<T>(O: TObject): T;
begin
  Result := T(O);
end;

class function TG.Nothing<T>: T;
begin
  Result := nil;
end;

class function TG.Keep<T>(const A: T): T;
var
  Kept: T;
begin
  Kept := A;
  Result := Kept;
end;

class function TG.Exchanged<T>(var Target: T; Value: T): T;
begin
  Result := Target;
  Target := Value;
end;

class function TUtil.Named<T>: string;
begin
  Result := ClassName + '.' + IntToStr(SizeOf(T));
end;

function TUtil.Describe<T>: string;
begin
  Result := Name + ':' + IntToStr(SizeOf(T));
end;

class function TRec.Size<T>: Integer;
begin
  Result := SizeOf(T) * 10;
end;

function TRec.Scaled<T>: Integer;
begin
  Result := Factor * SizeOf(T);
end;

function ObjectName(O: TObject): string;
begin
  if O = nil then Result := 'nil' else Result := O.ClassName;
end;

var
  A, D, X, Y: TAnimal;
  U: TUtil;
  R: TRec;
  S: TSizer;
  N: TDepth;
  M: TDescriber;
  P: Pointer;
begin
  Writeln(TG.Size<Byte>, ' ', TG.Size<Word>, ' ', TG.Size<Integer>, ' ', TG.Size<Int64>, ' ', TG.Size<Double>, ' ',
    TG.Size<string>, ' ', TG.Size<TPoint>, ' ', TG.Size<TNamed>, ' ', TG.Size<TTriple>, ' ', TG.Size<TColor>, ' ',
    TG.Size<TColors>, ' ', TG.Size<ShortString>, ' ', TG.Size<TAnimal>, ' ', TG.Size<Extended>, ' ', TG.Size<Char>);
  Writeln(TG.Kind<Integer>, ' ', TG.Kind<string>, ' ', TG.Kind<TColor>, ' ', TG.Kind<TPoint>, ' ', TG.Kind<TAnimal>, ' ',
    TG.Kind<Double>, ' ', TG.Kind<TArray<Integer>>, ' ', TG.Kind<Pointer>, ' ', TG.Kind<Char>, ' ', TG.Kind<Int64>);
  Writeln(TG.Kind<TColors>, ' ', TG.Kind<TNotify>, ' ', TG.Kind<TPlain>, ' ', TG.Kind<IInterface>, ' ', TG.Kind<TProc>, ' ',
    TG.Kind<Variant>, ' ', TG.Kind<TClass>, ' ', TG.Kind<ShortString>, ' ', TG.Kind<TNamed>);
  Writeln(TG.Managed<Integer>, ' ', TG.Managed<string>, ' ', TG.Managed<TNamed>, ' ', TG.Managed<TPoint>, ' ',
    TG.Managed<IInterface>, ' ', TG.Managed<TProc>, ' ', TG.Managed<TNotify>, ' ', TG.Managed<TPlain>, ' ',
    TG.Managed<Variant>, ' ', TG.Managed<TArray<Integer>>, ' ', TG.Managed<TAnimal>);
  Writeln(TG.Weak<TAnimal>, ' ', TG.Weak<TDog>);
  Writeln(TG.Twice<Word>, ' ', TG.Twice<Double>, ' ', TG.Twice<TPoint>);
  Writeln(TG.Depth<Byte>(3), ' ', TG.Depth<Int64>(5), ' ', TG.Ping<Word>(2), ' ', TG.Pong<Integer>(3));
  Writeln(TUtil.Named<Integer>, ' ', TUtil.Named<TNamed>);
  U := TUtil.Create;
  U.Name := 'util';
  Writeln(U.Describe<Byte>, ' ', U.Describe<Int64>, ' ', U.Named<Word>);
  R.Factor := 3;
  Writeln(TRec.Size<Integer>, ' ', R.Scaled<Word>, ' ', R.Scaled<TPoint>);
  A := TAnimal.Create;
  D := TDog.Create;
  Writeln(TG.Pick<TAnimal>(A, D, True).ClassName, ' ', TG.Pick<TAnimal>(A, D, False).ClassName);
  X := A;
  Y := D;
  Writeln(TG.Swap<TAnimal>(X, Y), ' ', X.ClassName, ' ', Y.ClassName);
  Writeln(ObjectName(TG.AsObject<TAnimal>(D)), ' ', ObjectName(TG.FromObject<TAnimal>(D)), ' ',
    ObjectName(TG.FromObject<TDog>(D)), ' ', ObjectName(TG.Nothing<TAnimal>), ' ', ObjectName(TG.Nothing<TDog>));
  Writeln(ObjectName(TG.Keep<TAnimal>(A)), ' ', ObjectName(TG.Keep<TDog>(TDog(D))));
  X := A;
  Writeln(ObjectName(TG.Exchanged<TAnimal>(X, D)), ' ', ObjectName(X));
  S := TG.Twice<Integer>;
  Write(S, ' ');
  S := TG.Size<Int64>;
  Write(S, ' ');
  S := TRec.Size<Byte>;
  Write(S, ' ');
  N := TG.Depth<Word>;
  Writeln(N(4));
  M := U.Describe<Word>;
  Writeln(M);
  P := @TG.Twice<Word>;
  Writeln(TSizer(P)(), ' ', P = @TG.Twice<Word>, ' ', P = @TG.Twice<Byte>);
  P := @TG.Size<TPoint>;
  Writeln(TSizer(P)());
  P := @TRec.Size<Word>;
  Writeln(TSizer(P)());
  U.Free;
  A.Free;
  D.Free;
end.

(* Output:
1 2 4 8 8 8 8 16 6 1 1 256 8 8 2
tkInteger tkUString tkEnumeration tkRecord tkClass tkFloat tkDynArray tkPointer tkWChar tkInt64
tkSet tkMethod tkProcedure tkInterface tkInterface tkVariant tkClassRef tkString tkRecord
FALSE TRUE TRUE FALSE TRUE TRUE FALSE FALSE TRUE TRUE FALSE
FALSE FALSE
4 16 16
4 13 205 307
TUtil.4 TUtil.16
util:1 util:8 TUtil.2
40 6 24
TAnimal TDog
8 TDog TAnimal
TDog TDog TDog nil nil
TAnimal TDog
TAnimal TDog
8 8 10 6
util:2
4 TRUE FALSE
8
20
*)
