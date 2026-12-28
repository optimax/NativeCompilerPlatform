program GenericTemplateQualified;
{ Generic routines lowered once, as HNIR templates, that give a value to another template called by a qualified name or take
  one from it (TO-DO-PAS "Native Pascal: Generic Routines Calling a Template by a Qualified Name With a Value, as Templates";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 2): a class's static and class methods called
  through the class's name (TU.Inner<T>(A)), a record's methods through a variable and named without parentheses
  (R.Get<T>), a method through the program's and the class's names, System.Rtti's TValue.From<T>, AsType<T> and
  TRttiEnumerationType.GetName<T> and GetValue<T>, at plain, counted and managed type arguments. dcc64 37.0's output, at
  -O0 and -O2. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Rtti, System.TypInfo;

type
  TColor = (Red, Green, Blue);
  TTrio = record A, B, C: Integer; end;

  TManaged = record
    N: Integer;
    class operator Initialize(out Dest: TManaged);
    class operator Finalize(var Dest: TManaged);
    class operator Assign(var Dest: TManaged; const [Ref] Src: TManaged);
  end;

  TKeeper = record
    Count: Integer;
    function Get<T>(const A: T): T;
    function Blank<T>: T;
  end;

  TU = class
    class function Inner<T>(const A: T): T; static;
    class function Outer<T>(const A: T): T; static;
    class function Counted<T>(const A: T): Integer; static;
    class procedure Swap<T>(var A, B: T); static;
    class procedure Twice<T>(var A, B: T); static;
    class function Kept<T>(var K: TKeeper; const A: T): T; static;
    class function Blanked<T>(var K: TKeeper): T; static;
    class function Boxed<T>(const A: T): T; static;
    class function Named<T>(A: T): string; static;
    class function Valued<T>(const S: string): T; static;
    class function Full<T>(const A: T): T; static;
  end;

class operator TManaged.Initialize(out Dest: TManaged);
begin
  Dest.N := 0;
  WriteLn('initialize');
end;

class operator TManaged.Finalize(var Dest: TManaged);
begin
  WriteLn('finalize ', Dest.N);
end;

class operator TManaged.Assign(var Dest: TManaged; const [Ref] Src: TManaged);
begin
  WriteLn('assign ', Src.N);
  Dest.N := Src.N + 1;
end;

function TKeeper.Get<T>(const A: T): T;
begin
  Inc(Count);
  Result := A;
end;

function TKeeper.Blank<T>: T;
begin
  Inc(Count, 10);
  Result := Default(T);
end;

class function TU.Inner<T>(const A: T): T;
begin
  Result := A;
end;

class function TU.Outer<T>(const A: T): T;
begin
  Result := TU.Inner<T>(A);
end;

class function TU.Counted<T>(const A: T): Integer;
var
  X: T;
begin
  X := TU.Outer<T>(A);
  TU.Inner<T>(X);
  Result := SizeOf(X);
end;

class procedure TU.Swap<T>(var A, B: T);
var
  Temp: T;
begin
  Temp := A;
  A := B;
  B := Temp;
end;

class procedure TU.Twice<T>(var A, B: T);
begin
  TU.Swap<T>(A, B);
  TU.Swap<T>(B, A);
  TU.Swap<T>(A, B);
end;

class function TU.Kept<T>(var K: TKeeper; const A: T): T;
begin
  Result := K.Get<T>(A);
end;

class function TU.Blanked<T>(var K: TKeeper): T;
begin
  Result := K.Blank<T>;
end;

class function TU.Boxed<T>(const A: T): T;
begin
  Result := TValue.From<T>(A).AsType<T>;
end;

class function TU.Named<T>(A: T): string;
begin
  Result := TRttiEnumerationType.GetName<T>(A);
end;

class function TU.Valued<T>(const S: string): T;
begin
  Result := TRttiEnumerationType.GetValue<T>(S);
end;

class function TU.Full<T>(const A: T): T;
begin
  Result := GenericTemplateQualified.TU.Inner<T>(A);
end;

var
  I, J: Integer;
  T1, T2: TTrio;
  S1, S2: string;
  M1, M2: TManaged;
  K: TKeeper;
begin
  I := 1; J := 2;
  T1.A := 3; T2.A := 4;
  S1 := 'a'; S2 := 'b';
  WriteLn(TU.Outer<Integer>(5), ' ', TU.Outer<TTrio>(T1).A, ' ', TU.Outer<string>(S1), ' ', TU.Counted<Integer>(7), ' ', TU.Counted<TTrio>(T2),
    ' ', TU.Counted<string>(S2));
  TU.Twice<Integer>(I, J);
  TU.Twice<TTrio>(T1, T2);
  TU.Twice<string>(S1, S2);
  WriteLn(I, J, ' ', T1.A, T2.A, ' ', S1, S2);
  K.Count := 0;
  WriteLn(TU.Kept<Integer>(K, 8), ' ', TU.Kept<string>(K, 'k'), ' ', TU.Blanked<Integer>(K), ' ', TU.Blanked<string>(K) = '', ' ', K.Count);
  WriteLn(TU.Boxed<Integer>(9), ' ', TU.Boxed<string>('v'), ' ', TU.Boxed<Double>(1.5):0:1, ' ', Ord(TU.Boxed<TColor>(Blue)));
  WriteLn(TU.Named<TColor>(Green), ' ', Ord(TU.Valued<TColor>('Blue')), ' ', TU.Named<TColor>(Red));
  WriteLn(TU.Full<Integer>(11), ' ', TU.Full<string>('u'));
  WriteLn('managed');
  M1.N := 1;
  M2.N := 10;
  TU.Twice<TManaged>(M1, M2);
  WriteLn(M1.N, ' ', M2.N);
  WriteLn('end');
end.

(* Output:
initialize
initialize
5 3 a 4 12 8
21 43 ba
8 k 0 TRUE 22
9 v 1.5 2
Green 2 Red
11 u
managed
initialize
assign 1
assign 10
assign 2
finalize 2
initialize
assign 3
assign 11
assign 4
finalize 4
initialize
assign 5
assign 12
assign 6
finalize 6
13 7
end
finalize 13
finalize 7
*)
