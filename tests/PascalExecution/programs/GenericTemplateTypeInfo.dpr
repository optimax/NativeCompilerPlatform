program GenericTemplateTypeInfo;
{ Generic routines asking TypeInfo(T) lowered once, as HNIR templates (TO-DO-PAS "Native Pascal: Generic Routines Asking
  TypeInfo(T) as Templates"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 2): TypeInfo(T) and
  System.TypeInfo(T) of a type parameter of no values, of values and constrained to classes, at many kinds of type
  argument (an enumeration of given values, which has none; a distinct type; a set, a subrange, a static and a dynamic
  array, a pointer, a plain procedural type, a method pointer, a reference to a routine, a record, a class, an interface,
  a short string, a variant, TArray<Integer>), its name and kind read from it and compared with TypeInfo of a type itself;
  templates asking it through one another, given their own type parameters and closed types; instances of counted types,
  and of the anonymous subranges of integer constants, whose information at a later place among an instance's is named
  apart. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo;

type
  TColor = (Red, Green, Blue);
  TGiven = (One = 1, Three = 3);
  TColors = set of TColor;
  TCount = type Integer;
  TRange = 1..10;
  TInts = array of Integer;
  TTriple = array[0..2] of Integer;
  PInt = ^Integer;
  TProc = procedure(A: Integer);
  TNotify = procedure of object;
  TFunc = reference to function: Integer;
  TPoint = record X, Y: Integer; end;
  TThing = class end;
  TDog = class(TThing) end;
  IThing = interface ['{6B0C2E2A-6C55-4C48-9B53-1D0D9D7B1A01}'] end;
  TShort = string[10];

  TU = class
    class function Name<T>: string; static;
    class function Kind<T>: string; static;
    class function Same<T>(P: Pointer): Boolean; static;
    class function Twice<T>: string; static;
    class function Both<T, U>: string; static;
    class function Held<T>(const A: T): string; static;
    class function Swapped<T>(var A, B: T): string; static;
    class function Named<T: class>(A: T): string; static;
    class function One<T>(A: T): string; static;
    class function Two<T, U>(A: T; B: U): string; static;
    class function Mixed<T>: string; static;
    class function IsInt<T>: Boolean; static;
    class function Through<T>(A: T): string; static;
    class function Pair<T>(A: T): string; static;
  end;

function InfoName(P: PTypeInfo): string;
begin
  if P = nil then Result := 'nil' else Result := GetTypeName(P);
end;

class function TU.Name<T>: string;
begin
  Result := InfoName(TypeInfo(T));
end;

class function TU.Kind<T>: string;
begin
  if TypeInfo(T) = nil then Result := 'none'
  else Result := GetEnumName(TypeInfo(TTypeKind), Ord(PTypeInfo(TypeInfo(T))^.Kind));
end;

class function TU.Same<T>(P: Pointer): Boolean;
begin
  Result := TypeInfo(T) = P;
end;

class function TU.Twice<T>: string;
begin
  Result := TU.Name<T> + '/' + TU.Kind<T>;
end;

class function TU.Both<T, U>: string;
begin
  Result := InfoName(TypeInfo(T)) + ',' + InfoName(System.TypeInfo(U));
end;

class function TU.Held<T>(const A: T): string;
begin
  Result := InfoName(TypeInfo(T)) + ' ' + IntToStr(SizeOf(A));
end;

class function TU.Swapped<T>(var A, B: T): string;
var
  C: T;
begin
  C := A;
  A := B;
  B := C;
  Result := InfoName(TypeInfo(T));
end;

class function TU.Named<T>(A: T): string;
begin
  Result := InfoName(TypeInfo(T)) + ' ' + TObject(A).ClassName;
end;

class function TU.One<T>(A: T): string;
begin
  Result := InfoName(TypeInfo(T));
end;

class function TU.Two<T, U>(A: T; B: U): string;
begin
  Result := InfoName(TypeInfo(T)) + ' ' + InfoName(TypeInfo(U));
end;

class function TU.Mixed<T>: string;
begin
  Result := Both<T, Integer> + ';' + Both<Boolean, T>;
end;

class function TU.IsInt<T>: Boolean;
begin
  Result := TypeInfo(T) = TypeInfo(Integer);
end;

class function TU.Through<T>(A: T): string;
begin
  Result := One<T>(A);
end;

class function TU.Pair<T>(A: T): string;
begin
  Result := Two<T, T>(A, A);
end;

var
  I, J: Integer;
  S1, S2: string;
  P1, P2: TPoint;
  D: TDog;
begin
  WriteLn(TU.Name<Integer>, ' ', TU.Name<string>, ' ', TU.Name<TColor>, ' ', TU.Name<TGiven>, ' ', TU.Name<TColors>);
  WriteLn(TU.Name<TCount>, ' ', TU.Name<TRange>, ' ', TU.Name<TInts>, ' ', TU.Name<TTriple>, ' ', TU.Name<PInt>);
  WriteLn(TU.Name<TProc>, ' ', TU.Name<TNotify>, ' ', TU.Name<TFunc>, ' ', TU.Name<TPoint>, ' ', TU.Name<TThing>);
  WriteLn(TU.Name<IThing>, ' ', TU.Name<TShort>, ' ', TU.Name<Double>, ' ', TU.Name<Int64>, ' ', TU.Name<TArray<Integer>>, ' ', TU.Name<Variant>);
  WriteLn(TU.Kind<Integer>, ' ', TU.Kind<string>, ' ', TU.Kind<TColor>, ' ', TU.Kind<TGiven>, ' ', TU.Kind<TPoint>, ' ', TU.Kind<TThing>, ' ',
    TU.Kind<Variant>, ' ', TU.Kind<TNotify>, ' ', TU.Kind<TInts>);
  WriteLn(TU.Same<Integer>(TypeInfo(Integer)), ' ', TU.Same<TCount>(TypeInfo(Integer)), ' ', TU.Same<TCount>(TypeInfo(TCount)), ' ',
    TU.Same<TPoint>(TypeInfo(TPoint)), ' ', TU.Same<string>(TypeInfo(string)));
  WriteLn(TU.Twice<Byte>, ' ', TU.Twice<TColor>, ' ', TU.Twice<TGiven>);
  WriteLn(TU.Both<Word, TDog>, ' ', TU.Both<TThing, Char>);
  I := 1;
  J := 2;
  S1 := 'a';
  S2 := 'b';
  P1.X := 3;
  P2.X := 4;
  WriteLn(TU.Held<Integer>(I), ' ', TU.Held<string>(S1), ' ', TU.Held<TPoint>(P1), ' ', TU.Held<TColors>([Red]));
  WriteLn(TU.Swapped<Integer>(I, J), ' ', TU.Swapped<string>(S1, S2), ' ', TU.Swapped<TPoint>(P1, P2), ' ', I, J, S1, S2, P1.X, P2.X);
  D := TDog.Create;
  WriteLn(TU.Named<TThing>(D), ' ', TU.Named<TDog>(D));
  D.Free;
  WriteLn(TU.One(5), ' ', TU.One(300), ' ', TU.Two(5, 300), ' ', TU.Two('a', 5), ' ', TU.One(Red));
  WriteLn(TU.Mixed<TColor>, ' ', TU.Mixed<string>, ' ', TU.IsInt<Integer>, ' ', TU.IsInt<TCount>, ' ', TU.IsInt<Cardinal>);
  WriteLn(TU.Through(5), ' ', TU.Through(Green), ' ', TU.Pair(7), ' ', TU.Pair('z'));
end.

(* Output:
Integer string TColor nil TColors
TCount TRange TInts TTriple PInt
TProc TNotify TFunc TPoint TThing
IThing TShort Double Int64 TArray<System.Integer> Variant
tkInteger tkUString tkEnumeration none tkRecord tkClass tkVariant tkMethod tkDynArray
TRUE FALSE TRUE TRUE TRUE
Byte/tkInteger TColor/tkEnumeration nil/none
Word,TDog TThing,Char
Integer 4 string 8 TPoint 8 TColors 1
Integer string TPoint 21ba43
TThing TDog TDog TDog
:2 :2 :2 :4 Char :2 TColor
TColor,Integer;Boolean,TColor string,Integer;Boolean,string TRUE FALSE FALSE
:2 TColor :2 :4 Char Char
*)
