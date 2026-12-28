program GenericConstantRangeNames;
{ The names of the generic instances of the anonymous subranges that integer constants give a type parameter (0..127 of one
  byte, 0..32767 of two, 0..2147483647 of four), as dcc64 37.0 names them (TO-DO-PAS "Native Pascal: The Anonymous Integer
  Subranges' Instance: Class Variables of T, Shared Code and Names as dcc64's"): such a type argument is 'Integer' in the
  instance's ClassName and TypeInfo name ('TBox<Integer>', 'TPair<Integer,System.Char>'), apart from TBox<Integer>'s
  'TBox<System.Integer>'; TypeInfo(T) of such a type parameter is named ':2' for an instance's first such type argument,
  ':4' and ':6' for the next, a generic routine's as a generic type's, in the unit's code and the program's alike, its kind
  tkInteger and its bounds its own. Each instance keeps its own class variable of T. dcc64's code shared among them, of a
  method of no parameter of T, is not npas's (the Language Reference's section 16, item 34), so none is shown. }

{$APPTYPE CONSOLE}

uses
  System.TypInfo, GenericConstantRangeNamesUnit;

type
  TBox<T> = class
    class var Count: Integer;
    class var Last: T;
    class procedure Hit(X: T);
  end;
  TPair<T, U> = class
    class procedure Hit(X: T; Y: U);
  end;
  TTri<T, U, V> = class
    class procedure Hit(X: T; Y: U; Z: V);
  end;
  TUtil = class
    class procedure One<T>(X: T);
    class procedure Two<T, U>(X: T; Y: U);
    class procedure Three<T, U, V>(X: T; Y: U; Z: V);
    class procedure Bare<T>(X: T);
    class procedure Bare2<T, U>(X: T; Y: U);
  end;

class procedure TBox<T>.Hit(X: T);
var
  V: Int64;
begin
  Inc(Count);
  Last := X;
  V := 0;
  Move(Last, V, SizeOf(T));
  Write(' ', ClassName, ' ', PTypeInfo(TypeInfo(T))^.Name, ' ', Ord(PTypeInfo(TypeInfo(T))^.Kind), ' ',
    GetTypeData(TypeInfo(T))^.MinValue, '..', GetTypeData(TypeInfo(T))^.MaxValue, ' ', SizeOf(T), ':', V, '#', Count);
end;

class procedure TPair<T, U>.Hit(X: T; Y: U);
begin
  Write(' ', ClassName, ' ', PTypeInfo(TypeInfo(T))^.Name, ' ', PTypeInfo(TypeInfo(U))^.Name, ' ',
    PTypeInfo(TypeInfo(TPair<T, U>))^.Name);
end;

class procedure TTri<T, U, V>.Hit(X: T; Y: U; Z: V);
begin
  Write(' ', ClassName, ' ', PTypeInfo(TypeInfo(T))^.Name, ' ', PTypeInfo(TypeInfo(U))^.Name, ' ', PTypeInfo(TypeInfo(V))^.Name);
end;

class procedure TUtil.One<T>(X: T);
var
  V: Int64;
begin
  TBox<T>.Hit(X);
  V := 0;
  Move(TBox<T>.Last, V, SizeOf(T));
  WriteLn(' last ', V, ' ', PTypeInfo(TypeInfo(TBox<T>))^.Name);
end;

class procedure TUtil.Two<T, U>(X: T; Y: U);
begin
  TPair<T, U>.Hit(X, Y);
  WriteLn;
end;

class procedure TUtil.Three<T, U, V>(X: T; Y: U; Z: V);
begin
  TTri<T, U, V>.Hit(X, Y, Z);
  WriteLn;
end;

class procedure TUtil.Bare<T>(X: T);
begin
  WriteLn(' bare ', PTypeInfo(TypeInfo(T))^.Name, ' ', SizeOf(T));
end;

class procedure TUtil.Bare2<T, U>(X: T; Y: U);
begin
  WriteLn(' bare2 ', PTypeInfo(TypeInfo(T))^.Name, ' ', PTypeInfo(TypeInfo(U))^.Name);
end;

begin
  UnitNames;
  TUtil.One(300);
  TUtil.One(5);
  TUtil.One(70000);
  TUtil.Two('a', 5);
  TUtil.Two(5, 'a');
  TUtil.Two(300, 5);
  TUtil.Three(5, 'a', 300);
  TUtil.Three('a', 5, 300);
  TUtil.Three(5, 300, 70000);
  TUtil.Three('a', 'b', 5);
  TUtil.Bare(5);
  TUtil.Bare(300);
  TUtil.Bare2('a', 5);
  TUtil.Bare2(5, 300);
  WriteLn(TBox<Integer>.ClassName, ' ', TBox<Integer>.Count, ' ', PTypeInfo(TypeInfo(TBox<Integer>))^.Name);
end.

(* Libraries: GenericConstantRangeNamesUnit *)
(* Output:
unit: TJar<Integer> :2 1#1 TJar<Integer>
unit: TJar<Integer> :2 4#2 TJar<Integer>
unit: :2 :4
 TBox<Integer> :2 1 0..32767 2:300#1 last 300 TBox<Integer>
 TBox<Integer> :2 1 0..127 1:5#2 last 5 TBox<Integer>
 TBox<Integer> :2 1 0..2147483647 4:70000#3 last 70000 TBox<Integer>
 TPair<System.Char,Integer> Char :2 TPair<System.Char,Integer>
 TPair<Integer,System.Char> :2 Char TPair<Integer,System.Char>
 TPair<Integer,Integer> :2 :4 TPair<Integer,Integer>
 TTri<Integer,System.Char,Integer> :2 Char :4
 TTri<System.Char,Integer,Integer> Char :2 :4
 TTri<Integer,Integer,Integer> :2 :4 :6
 TTri<System.Char,System.Char,Integer> Char Char :2
 bare :2 1
 bare :2 2
 bare2 Char :2
 bare2 :2 :4
TBox<System.Integer> 0 TBox<System.Integer>
*)
