program GenericRecordTemplates;
{ Generic records whose structs and methods npas lowers once as templates (TO-DO-PAS "Native Pascal: Generic Records as
  Templates"; Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3): records of one and of two type
  parameters, their fields beside closed ones, at plain arguments (an Integer, a Byte, an Int64, a Double, an enumeration, a set, a
  short string, a class, a pointer, a plain record, another generic record's instance), at counted ones whose release runs no code
  (a string, a dynamic array, a record of a string), and at those the frontend still specializes (an interface, a variant, a
  WideString, a managed record); their methods (a procedure swapping two fields through a local, a function giving a field, a
  constructor and a class method, a method calling another on Self, one with a const parameter of a type parameter, one asking
  SizeOf and TypeInfo of one) called on variables, on an array's elements, through a pointer, from a generic class's methods and
  through System.Generics.Collections' TPair<TKey, TValue> and TDictionary<TKey, TValue>; values assigned, copied, given to value
  and var parameters, held in dynamic and static arrays and in a class's field. dcc64 37.0's output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo, System.Generics.Collections;

type
  TColor = (Red, Green, Blue);
  TColors = set of TColor;
  TPlain = record
    X, Y: Integer;
  end;
  TNamed = record
    Name: string;
    Age: Integer;
  end;

  TCounted = record
    N: Integer;
    class operator Initialize(out Dest: TCounted);
    class operator Finalize(var Dest: TCounted);
  end;

  TDuo<T> = record
    A, B: T;
    procedure Swap;
    function First: T;
    procedure Put(const X: T);
    procedure Both(const X, Y: T);
    function Described: string;
    constructor Create(const AA, AB: T);
    class function Size: Integer; static;
  end;

  TTagged<K, V> = record
    Key: K;
    Count: Integer;
    Value: V;
    procedure Bump;
    function Text: string;
  end;

  TKeeper<T> = class
    Item: TDuo<T>;
    procedure Keep(const A, B: T);
    function Swapped: T;
  end;

  TRecordAndThing = record
    Inner: TDuo<Integer>;
    Tag: string;
  end;

  TIntDuo = TDuo<Integer>;
  TPDuo = ^TIntDuo;
  TShort = string[5];
  TInts = TArray<Integer>;

var
  Freed: Integer;

class operator TCounted.Initialize(out Dest: TCounted);
begin
  Dest.N := 0;
end;

class operator TCounted.Finalize(var Dest: TCounted);
begin
  Inc(Freed);
end;

procedure TDuo<T>.Swap;
var
  X: T;
begin
  X := A;
  A := B;
  B := X;
end;

function TDuo<T>.First: T;
begin
  Result := A;
end;

procedure TDuo<T>.Put(const X: T);
begin
  B := X;
end;

procedure TDuo<T>.Both(const X, Y: T);
begin
  Put(Y);
  A := X;
  Swap;
end;

function TDuo<T>.Described: string;
var
  Info: PTypeInfo;
begin
  Info := TypeInfo(T);
  if Info = nil then Result := '?' else Result := string(Info.Name);
  Result := Result + ':' + IntToStr(SizeOf(T));
end;

constructor TDuo<T>.Create(const AA, AB: T);
begin
  A := AA;
  B := AB;
end;

class function TDuo<T>.Size: Integer;
begin
  Result := 2 * SizeOf(T);
end;

procedure TTagged<K, V>.Bump;
begin
  Inc(Count);
end;

function TTagged<K, V>.Text: string;
begin
  Result := IntToStr(Count) + ' of ' + IntToStr(SizeOf(K)) + '/' + IntToStr(SizeOf(V));
end;

procedure TKeeper<T>.Keep(const A, B: T);
begin
  Item := TDuo<T>.Create(A, B);
end;

function TKeeper<T>.Swapped: T;
begin
  Item.Swap;
  Result := Item.First;
end;

procedure Twice(var D: TDuo<string>);
begin
  D.Swap;
  D.Swap;
  D.Put(D.A + D.B);
end;

function Copied(D: TDuo<Integer>): Integer;
begin
  D.Swap;
  Result := D.A;
end;

procedure Plains;
var
  I: TDuo<Integer>;
  B: TDuo<Byte>;
  L: TDuo<Int64>;
  F: TDuo<Double>;
  C: TDuo<TColor>;
  S: TDuo<TColors>;
  H: TDuo<TShort>;
  P: TDuo<TPlain>;
  N: TDuo<TDuo<Integer>>;
  Q: TPDuo;
  O: TDuo<TObject>;
begin
  I := TDuo<Integer>.Create(1, 2);
  I.Swap;
  WriteLn('Integer ', I.A, ' ', I.B, ' ', I.First, ' ', I.Described, ' ', TDuo<Integer>.Size);
  B.A := 200;
  B.Put(7);
  B.Swap;
  WriteLn('Byte ', B.A, ' ', B.B, ' ', B.Described, ' ', TDuo<Byte>.Size);
  L := TDuo<Int64>.Create(High(Int64), -1);
  L.Both(5, 6);
  WriteLn('Int64 ', L.A, ' ', L.B, ' ', TDuo<Int64>.Size);
  F := TDuo<Double>.Create(1.5, 2.25);
  F.Swap;
  WriteLn('Double ', F.A:0:2, ' ', F.B:0:2, ' ', F.Described);
  C := TDuo<TColor>.Create(Red, Blue);
  C.Swap;
  WriteLn('enumeration ', Ord(C.A), ' ', Ord(C.B), ' ', C.Described);
  S := TDuo<TColors>.Create([Red], [Green, Blue]);
  S.Swap;
  WriteLn('set ', Green in S.A, ' ', Red in S.B, ' ', TDuo<TColors>.Size);
  H := TDuo<TShort>.Create('ab', 'cdefg');
  H.Swap;
  WriteLn('short string ', H.A, ' ', H.B, ' ', TDuo<TShort>.Size);
  P.A.X := 3;
  P.B.Y := 4;
  P.Swap;
  WriteLn('record ', P.A.Y, ' ', P.B.X, ' ', TDuo<TPlain>.Size);
  N.A := TDuo<Integer>.Create(8, 9);
  N.B := TDuo<Integer>.Create(4, 5);
  N.Swap;
  N.B.Swap;
  WriteLn('nested ', N.B.A, ' ', N.B.B, ' ', N.A.A, ' ', TDuo<TDuo<Integer>>.Size);
  Q := @I;
  Q^.Swap;
  Q.Put(10);
  WriteLn('pointer ', I.A, ' ', I.B, ' ', Copied(I), ' ', I.A);
  O := TDuo<TObject>.Create(nil, TObject.Create);
  O.Swap;
  WriteLn('class ', O.A.ClassName, ' ', O.B = nil);
  O.A.Free;
end;

procedure Counted;
var
  S: TDuo<string>;
  D: TDuo<TInts>;
  R: TDuo<TNamed>;
  T: TTagged<string, Integer>;
  U: TTagged<Byte, TNamed>;
  Many: TArray<TDuo<string>>;
  Fixed: array[0..1] of TDuo<string>;
  Box: TRecordAndThing;
  Keeper: TKeeper<string>;
  K: Integer;
begin
  S := TDuo<string>.Create('left', 'right');
  S.Swap;
  Twice(S);
  WriteLn('string ', S.A, ' ', S.B, ' ', S.First, ' ', S.Described);
  D := TDuo<TInts>.Create([1, 2, 3], [4]);
  D.Swap;
  WriteLn('dynamic array ', Length(D.A), ' ', Length(D.B), ' ', D.B[2], ' ', TDuo<TInts>.Size);
  R.A.Name := 'Ann';
  R.A.Age := 30;
  R.Put(R.A);
  R.B.Name := 'Bob';
  R.Swap;
  WriteLn('record of a string ', R.A.Name, ' ', R.B.Name, ' ', R.B.Age);
  T.Key := 'k';
  T.Value := 5;
  T.Count := 0;
  T.Bump;
  T.Bump;
  WriteLn('two parameters ', T.Key, ' ', T.Value, ' ', T.Text);
  U.Key := 1;
  U.Count := 0;
  U.Value.Name := 'v';
  U.Bump;
  WriteLn('a byte and a record ', U.Key, ' ', U.Value.Name, ' ', U.Text, ' ', SizeOf(U));
  SetLength(Many, 3);
  for K := 0 to High(Many) do Many[K] := TDuo<string>.Create(IntToStr(K), 'x');
  Many[1].Swap;
  Fixed[0] := Many[1];
  Fixed[1] := Fixed[0];
  Fixed[1].Put('y');
  WriteLn('arrays ', Many[1].A, Many[1].B, ' ', Fixed[0].B, ' ', Fixed[1].B, ' ', Length(Many));
  Box.Inner := TDuo<Integer>.Create(11, 12);
  Box.Inner.Swap;
  Box.Tag := 'tag';
  WriteLn('field ', Box.Inner.A, ' ', Box.Tag);
  Keeper := TKeeper<string>.Create;
  Keeper.Keep('p', 'q');
  WriteLn('generic class ', Keeper.Swapped, ' ', Keeper.Item.B);
  Keeper.Free;
end;

procedure Others;
var
  I: TDuo<IInterface>;
  V: TDuo<Variant>;
  W: TDuo<WideString>;
  M: TDuo<TCounted>;
  Keeper: TKeeper<Integer>;
begin
  I := TDuo<IInterface>.Create(TInterfacedObject.Create, nil);
  I.Swap;
  WriteLn('interface ', I.A = nil, ' ', I.B <> nil);
  V := TDuo<Variant>.Create(1, 'two');
  V.Swap;
  WriteLn('variant ', V.A, ' ', V.B);
  W := TDuo<WideString>.Create('w', 'ide');
  W.Swap;
  WriteLn('WideString ', W.A, W.B);
  Freed := 0;
  M.A.N := 1;
  M.B.N := 2;
  M.Swap;
  WriteLn('managed record ', M.A.N, ' ', M.B.N, ' ', Freed > 0);
  Keeper := TKeeper<Integer>.Create;
  Keeper.Keep(1, 2);
  WriteLn('generic class ', Keeper.Swapped);
  Keeper.Free;
end;

procedure FromLibrary;
var
  P: TPair<string, Integer>;
  D: TDictionary<string, Integer>;
  E: TPair<string, Integer>;
  Keys: TArray<string>;
  Pairs: TArray<TPair<string, Integer>>;
begin
  P := TPair<string, Integer>.Create('one', 1);
  WriteLn('pair ', P.Key, ' ', P.Value);
  D := TDictionary<string, Integer>.Create;
  D.Add('a', 1);
  D.Add('b', 2);
  D.AddOrSetValue('a', 3);
  Pairs := D.ToArray;
  WriteLn('dictionary ', D['a'], ' ', D.Count, ' ', Length(Pairs));
  for E in D do
    if E.Key = 'b' then WriteLn('entry ', E.Key, '=', E.Value);
  Keys := D.Keys.ToArray;
  WriteLn('keys ', Length(Keys));
  D.Free;
end;

begin
  Plains;
  Counted;
  Others;
  FromLibrary;
end.

(* Output:
Integer 2 1 2 Integer:4 8
Byte 7 200 Byte:1 2
Int64 6 5 16
Double 2.25 1.50 Double:8
enumeration 2 0 TColor:1
set TRUE TRUE 2
short string cdefg ab 12
record 4 3 16
nested 9 8 4 16
pointer 1 10 10 1
class TObject TRUE
string right rightleft right string:8
dynamic array 1 3 3 16
record of a string Bob Ann 30
two parameters k 5 2 of 8/4
a byte and a record 1 v 1 of 1/16 24
arrays x1 1 y 3
field 12 tag
generic class q p
interface TRUE TRUE
variant two 1
WideString idew
managed record 2 1 TRUE
generic class 2
pair one 1
dictionary 3 2 2
entry b=2
keys 2
*)
