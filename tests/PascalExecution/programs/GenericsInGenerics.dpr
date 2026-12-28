program GenericsInGenerics;
{ Generic types nested in generic types (TO-DO-PAS "Native Pascal: Generic Types Nested in Generic Types"): a class and
  a record of their own parameter declared in a generic class, each instance of the outer class with its own, its fields
  and methods of both the outer's and their own parameter; named from outside through an instance of the outer class,
  inside the outer class's methods, and inside their own, bare and with other arguments; their class names, as dcc64
  37.0 gives them. Written for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.TypInfo;

type
  TOuter<T> = class
  public type
    TBox<U> = class
    public
      A: T;
      B: U;
      constructor Create(const AA: T; const AB: U);
      function Kinds: string;
      class function Sizes: string;
      function Twin: TBox<U>;
      function Texted(const Text: string): TBox<string>;
    end;
    TPairOf<U> = record
      Left: T;
      Right: U;
    end;
  public
    Value: T;
    function Boxed(Count: Integer): TBox<Integer>;
    function Paired(const Text: string): TPairOf<string>;
  end;

constructor TOuter<T>.TBox<U>.Create(const AA: T; const AB: U);
begin
  inherited Create;
  A := AA;
  B := AB;
end;

function TOuter<T>.TBox<U>.Kinds: string;
begin
  Result := string(PTypeInfo(TypeInfo(T))^.Name) + '+' + string(PTypeInfo(TypeInfo(U))^.Name);
end;

class function TOuter<T>.TBox<U>.Sizes: string;
begin
  Result := IntToStr(SizeOf(T)) + '+' + IntToStr(SizeOf(U));
end;

function TOuter<T>.TBox<U>.Twin: TBox<U>;
begin
  Result := TBox<U>.Create(A, B);
end;

function TOuter<T>.TBox<U>.Texted(const Text: string): TBox<string>;
begin
  Result := TBox<string>.Create(A, Text);
end;

function TOuter<T>.Boxed(Count: Integer): TBox<Integer>;
begin
  Result := TBox<Integer>.Create(Value, Count);
end;

function TOuter<T>.Paired(const Text: string): TPairOf<string>;
begin
  Result.Left := Value;
  Result.Right := Text;
end;

var
  S: TOuter<string>.TBox<Byte>;
  I: TOuter<Integer>.TBox<Byte>;
  O: TOuter<Double>;
  Boxed: TOuter<Double>.TBox<Integer>;
  P: TOuter<Char>.TPairOf<Boolean>;
  Q: TOuter<Double>.TPairOf<string>;
  Twin: TOuter<string>.TBox<Byte>;
  Texted: TOuter<Integer>.TBox<string>;
begin
  S := TOuter<string>.TBox<Byte>.Create('text', 7);
  I := TOuter<Integer>.TBox<Byte>.Create(42, 8);
  Writeln(S.A, ' ', S.B, ' ', I.A, ' ', I.B);
  Writeln(S.Kinds, ' ', I.Kinds, ' ', TOuter<string>.TBox<Byte>.Sizes, ' ', TOuter<Integer>.TBox<Byte>.Sizes);
  Writeln(S.ClassName, ' ', I.ClassName, ' ', S.ClassType = I.ClassType);
  Twin := S.Twin;
  Texted := I.Texted('more');
  Writeln(Twin.A, ' ', Twin.B, ' ', Twin.ClassName, ' ', Twin.ClassType = S.ClassType);
  Writeln(Texted.A, ' ', Texted.B, ' ', Texted.Kinds, ' ', Texted.ClassName);
  Twin.Free;
  Texted.Free;
  O := TOuter<Double>.Create;
  O.Value := 2.5;
  Boxed := O.Boxed(3);
  Writeln(Boxed.A:0:2, ' ', Boxed.B, ' ', Boxed.Kinds, ' ', Boxed.ClassName);
  P.Left := 'x';
  P.Right := True;
  Writeln(P.Left, ' ', P.Right, ' ', SizeOf(P));
  Q := O.Paired('y');
  Writeln(Q.Left:0:2, ' ', Q.Right, ' ', SizeOf(Q));
  Boxed.Free;
  O.Free;
  I.Free;
  S.Free;
end.

(* Output:
text 7 42 8
string+Byte Integer+Byte 8+1 4+1
TOuter<System.string>.TBox<System.Byte> TOuter<System.Integer>.TBox<System.Byte> FALSE
text 7 TOuter<System.string>.TBox<System.Byte> TRUE
42 more Integer+string TOuter<System.Integer>.TBox<System.string>
2.50 3 Double+Integer TOuter<System.Double>.TBox<System.Integer>
x TRUE 4
2.50 y 16
*)
