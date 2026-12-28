program GenericRecordMethods;
{ Generic records' generic methods and their last own-type forms, which npas lowers once as templates (TO-DO-PAS "Native
  Pascal: Generic Records' Generic Methods, Their Last Own-Type Forms and Their Other Kinds as Templates";
  Documents/architecture/generics-v1-draft.md, section 12.11, item 2's part 3): generic methods of a generic record (functions,
  procedures, a static class function, with value, const, var, out and open array parameters of their own type parameter,
  SizeOf of both type parameters, one calling another, one giving the record's own type), called at instances of an Integer, a
  string and a record of a string, from code that is not generic and from a generic routine; a method called on a function's
  result (Rotated.Rotated) and on a const parameter of the record's own type (D.Rotated, D.Bump, D.SelfAt), a const and a
  value parameter's address beside the caller's variable and a method writing a const parameter's Self, as dcc64 passes
  them; T(Self) and T(D) through a class operator Explicit; instances at a reference to a function holding an interface, a
  plain procedural type, a method pointer and a text file, the release order of the references' closures. dcc64 37.0's
  output. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes;

type
  TNamed = record
    Name: string;
    Age: Integer;
  end;

  TPair12 = record
    X, Y, Z: Integer;
  end;

  TDuo<T> = record
    A, B: T;
    constructor Create(const AA, AB: T);
    function Mapped<U>(const X: U): U;
    function First<U>(const X: U): T;
    procedure Put<U>(const X: U; var Into: U);
    function Both<U>(const X, Y: U): Integer;
    function Sized<U>: Integer;
    class function Twice<U>(const X: U): Integer; static;
    function Swapped<U>(const X: U): TDuo<T>;
    function Kept<U>(var X: U): T;
    function Outed<U>(out X: U): Boolean;
    function Counted<U>(const X: array of U): Integer;
    function At<U>(const X: U; P: Pointer): Boolean;
    function ValueAt<U>(X: U; P: Pointer): Boolean;
    function OwnAt<U>(const D: TDuo<T>; const X: U; P: Pointer): Boolean;
    function Rotated: TDuo<T>;
    function RotatedTwice: TDuo<T>;
    function ConstTurned(const D: TDuo<T>): TDuo<T>;
    procedure Bump;
    function SelfAt(P: Pointer): Boolean;
    function ConstSelf(const D: TDuo<T>; P: Pointer): string;
    function ValueSelf(D: TDuo<T>; P: Pointer): string;
    function ResultSelf(P: Pointer): Boolean;
    class operator Explicit(const D: TDuo<T>): T;
    function AsT: T;
    function Firsts(const D: TDuo<T>): T;
  end;

  TPlainDuo<T> = record
    A, B: T;
  end;

  TNoisy = class(TInterfacedObject)
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

  THolder = class
    Tag: Integer;
    procedure Hello(Sender: TObject);
  end;

  TIntFunc = function(X: Integer): Integer;

  TUtil = class
    class function Picked<T>(const X: T): T; static;
  end;

constructor TDuo<T>.Create(const AA, AB: T);
begin
  A := AA;
  B := AB;
end;

function TDuo<T>.Mapped<U>(const X: U): U;
begin
  Result := X;
end;

function TDuo<T>.First<U>(const X: U): T;
var
  Y: U;
begin
  Y := X;
  if SizeOf(Y) > 0 then Result := A else Result := B;
end;

procedure TDuo<T>.Put<U>(const X: U; var Into: U);
begin
  Into := X;
end;

function TDuo<T>.Both<U>(const X, Y: U): Integer;
var
  Z: U;
begin
  Put<U>(X, Z);
  Result := SizeOf(Z) + Twice<U>(Y);
end;

function TDuo<T>.Sized<U>: Integer;
begin
  Result := SizeOf(U) * 100 + SizeOf(T);
end;

class function TDuo<T>.Twice<U>(const X: U): Integer;
begin
  Result := 2 * SizeOf(X);
end;

function TDuo<T>.Swapped<U>(const X: U): TDuo<T>;
begin
  Result.A := B;
  Result.B := A;
end;

function TDuo<T>.Kept<U>(var X: U): T;
var
  Y: U;
begin
  Y := X;
  X := Y;
  Result := B;
end;

function TDuo<T>.Outed<U>(out X: U): Boolean;
begin
  X := Default(U);
  Result := True;
end;

function TDuo<T>.Counted<U>(const X: array of U): Integer;
begin
  Result := Length(X);
end;

function TDuo<T>.At<U>(const X: U; P: Pointer): Boolean;
begin
  Result := @X = P;
end;

function TDuo<T>.ValueAt<U>(X: U; P: Pointer): Boolean;
begin
  Result := @X = P;
end;

function TDuo<T>.OwnAt<U>(const D: TDuo<T>; const X: U; P: Pointer): Boolean;
begin
  Result := @D = P;
end;

function TDuo<T>.Rotated: TDuo<T>;
begin
  Result.A := B;
  Result.B := A;
end;

function TDuo<T>.RotatedTwice: TDuo<T>;
begin
  Result := Rotated.Rotated;
end;

function TDuo<T>.ConstTurned(const D: TDuo<T>): TDuo<T>;
begin
  Result := D.Rotated;
end;

procedure TDuo<T>.Bump;
begin
  A := B;
end;

function TDuo<T>.SelfAt(P: Pointer): Boolean;
begin
  Result := @Self = P;
end;

function TDuo<T>.ConstSelf(const D: TDuo<T>; P: Pointer): string;
begin
  Result := BoolToStr(D.SelfAt(P), True);
  D.Bump;
  Result := Result + ' ' + BoolToStr(CompareMem(@D, P, 2 * SizeOf(T)), True);
end;

function TDuo<T>.ValueSelf(D: TDuo<T>; P: Pointer): string;
begin
  Result := BoolToStr(D.SelfAt(P), True);
  D.Bump;
  Result := Result + ' ' + BoolToStr(CompareMem(@D, P, 2 * SizeOf(T)), True);
end;

function TDuo<T>.ResultSelf(P: Pointer): Boolean;
begin
  Result := Rotated.SelfAt(P);
end;

class operator TDuo<T>.Explicit(const D: TDuo<T>): T;
begin
  Result := D.B;
end;

function TDuo<T>.AsT: T;
begin
  Result := T(Self);
end;

function TDuo<T>.Firsts(const D: TDuo<T>): T;
begin
  Result := T(D);
end;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  Write('~', Name, ' ');
  inherited;
end;

procedure THolder.Hello(Sender: TObject);
begin
  Write('hello', Tag, ' ');
end;

function Twice(X: Integer): Integer;
begin
  Result := 2 * X;
end;

function Made(const Name: string; K: Integer): TFunc<Integer>;
var
  I: IInterface;
begin
  I := TNoisy.Create(Name);
  Result := function: Integer
    begin
      if I <> nil then Result := K else Result := 0;
    end;
end;

class function TUtil.Picked<T>(const X: T): T;
var
  D: TDuo<Integer>;
begin
  D.A := 1;
  D.B := 2;
  Result := D.Mapped<T>(X);
end;

procedure GenericMethods;
var
  I, J: TDuo<Integer>;
  S: TDuo<string>;
  N: TDuo<TNamed>;
  R: TNamed;
  K: Integer;
  Text: string;
begin
  I := TDuo<Integer>.Create(1, 2);
  S := TDuo<string>.Create('x', 'y');
  R.Name := 'n';
  R.Age := 5;
  N := TDuo<TNamed>.Create(R, R);
  WriteLn(I.Mapped<string>('m'), ' ', I.Mapped<Integer>(7), ' ', S.Mapped<Double>(1.5):0:1, ' ', S.Mapped<string>('q'));
  WriteLn(I.First<string>('z'), ' ', S.First<Integer>(3), ' ', N.First<Byte>(1).Name);
  K := 0;
  I.Put<Integer>(9, K);
  Text := '';
  S.Put<string>('t', Text);
  WriteLn(K, ' ', Text);
  WriteLn(I.Both<Byte>(1, 2), ' ', S.Both<string>('a', 'b'), ' ', I.Both<TNamed>(R, R));
  WriteLn(I.Sized<Byte>, ' ', S.Sized<Int64>, ' ', N.Sized<Word>);
  WriteLn(TDuo<Integer>.Twice<Word>(1), ' ', TDuo<string>.Twice<string>('s'));
  J := I.Swapped<string>('w');
  WriteLn(J.A, J.B, ' ', S.Swapped<Integer>(1).A);
  K := 4;
  WriteLn(I.Kept<Integer>(K), ' ', K, ' ', S.Kept<Integer>(K));
  WriteLn(I.Outed<string>(Text), ' [', Text, '] ', S.Outed<Integer>(K), ' ', K);
  WriteLn(I.Counted<Integer>([1, 2, 3]), ' ', S.Counted<string>(['a']));
  WriteLn(TUtil.Picked<string>('p'), ' ', TUtil.Picked<Integer>(8), ' ', TUtil.Picked<TNamed>(R).Name);
end;

procedure OwnForms;
var
  I, J: TDuo<Integer>;
  B: TDuo<Byte>;
  W: TDuo<Word>;
  S: TDuo<string>;
  L: TDuo<Int64>;
  P12: TPair12;
  K: Integer;
  Text: string;
begin
  I.A := 1; I.B := 2;
  B.A := 1; B.B := 2;
  W.A := 1; W.B := 2;
  S.A := 'a'; S.B := 'b';
  L.A := 1; L.B := 2;
  J := I.RotatedTwice;
  WriteLn(J.A, J.B, ' ', I.ConstTurned(I).A, ' ', S.RotatedTwice.A, S.ConstTurned(S).A);
  WriteLn('ConstSelf I ', I.ConstSelf(I, @I), ' ', I.A);
  I.A := 1;
  WriteLn('ConstSelf B ', B.ConstSelf(B, @B), ' ', B.A);
  WriteLn('ConstSelf W ', W.ConstSelf(W, @W), ' ', W.A);
  WriteLn('ConstSelf S ', S.ConstSelf(S, @S), ' ', S.A);
  S.A := 'a';
  WriteLn('ConstSelf L ', L.ConstSelf(L, @L), ' ', L.A);
  L.A := 1;
  WriteLn('ValueSelf I ', I.ValueSelf(I, @I), ' ', I.A);
  WriteLn('ValueSelf B ', B.ValueSelf(B, @B), ' ', B.A);
  WriteLn('ResultSelf ', I.ResultSelf(@I), ' ', S.ResultSelf(@S));
  P12.X := 1; P12.Y := 2; P12.Z := 3;
  K := 5;
  Text := 't';
  WriteLn('At ', I.At<TPair12>(P12, @P12), ' ', I.At<Integer>(K, @K), ' ', S.At<string>(Text, @Text), ' ', S.At<TPair12>(P12, @P12));
  WriteLn('ValueAt ', I.ValueAt<TPair12>(P12, @P12), ' ', I.ValueAt<Integer>(K, @K));
  WriteLn('OwnAt ', I.OwnAt<Byte>(I, 1, @I), ' ', B.OwnAt<Byte>(B, 1, @B), ' ', W.OwnAt<string>(W, 's', @W), ' ', S.OwnAt<Integer>(S, 1, @S), ' ',
    L.OwnAt<TPair12>(L, P12, @L));
  WriteLn('AsT ', I.AsT, ' ', S.AsT, ' ', B.AsT, ' ', I.Firsts(I), ' ', S.Firsts(S));
end;

procedure Funcs;
var
  D: TDuo<TFunc<Integer>>;
  E: TDuo<TFunc<Integer>>;
begin
  D.A := Made('a', 1);
  D.B := Made('b', 2);
  D.Rotated;
  WriteLn(D.A(), D.B());
  E := D;
  D.A := nil;
  WriteLn(E.A(), ' ', Assigned(D.A));
  D.A := Made('c', 3);
  D.B := Made('d', 4);
  WriteLn(D.A(), D.B());
  Write('end ');
end;

procedure Plain;
var
  P: TDuo<TIntFunc>;
  N: TDuo<TNotifyEvent>;
  H: THolder;
begin
  P.A := Twice;
  P.B := nil;
  P := P.Rotated;
  WriteLn(Assigned(P.A), ' ', P.B(4));
  H := THolder.Create;
  H.Tag := 7;
  N.A := H.Hello;
  N.B := nil;
  N := N.Rotated;
  N.B(nil);
  WriteLn(Assigned(N.A));
  H.Free;
end;

procedure Files;
var
  F: TPlainDuo<TextFile>;
  S: string;
begin
  AssignFile(F.A, 'GenericRecordMethods.txt');
  Rewrite(F.A);
  WriteLn(F.A, 'line');
  CloseFile(F.A);
  AssignFile(F.B, 'GenericRecordMethods.txt');
  Reset(F.B);
  ReadLn(F.B, S);
  CloseFile(F.B);
  Erase(F.B);
  WriteLn(S);
end;

begin
  try
    GenericMethods;
    OwnForms;
    Funcs;
    WriteLn;
    Plain;
    Files;
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
m 7 1.5 q
1 x n
9 t
3 24 48
104 808 216
4 16
21 y
2 4 y
TRUE [] TRUE 0
3 1
p 8 n
12 2 ab
ConstSelf I True True 2
ConstSelf B False False 1
ConstSelf W False False 1
ConstSelf S True True b
ConstSelf L True True 2
ValueSelf I False False 1
ValueSelf B False False 1
ResultSelf FALSE FALSE
At TRUE FALSE FALSE TRUE
ValueAt FALSE FALSE
OwnAt TRUE FALSE FALSE TRUE TRUE
AsT 2 b 2 2 b
12
1 FALSE
34
end ~b ~a ~d ~c 
FALSE 8
hello7 FALSE
line
*)
