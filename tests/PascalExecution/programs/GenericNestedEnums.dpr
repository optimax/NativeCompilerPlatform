program GenericNestedEnums;
{ An enumeration, a subrange and a set a generic record or class declares, each instance's its own type with information of
  its own (TO-DO-PAS "Native Pascal: TypeInfo of a Generic Record's Own Enumeration, and Its Instances' Nested Types Told
  Apart, as dcc64"): TypeInfo of the enumeration in the record's methods and of an instance's in code that is not generic,
  its name, kind and bounds, GetEnumName and GetEnumValue, two instances' information apart and one instance's the same
  from the method and from outside, the subrange's information, the set's elements, a generic class's own enumeration, and
  an instance's enumeration given to a generic routine asking TypeInfo(T). dcc64 37.0's output, at -O0 and -O2. Written
  for these checks. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils,
  System.TypInfo;

type
  TDuo<T> = record
  type
    TKind = (kA, kB, kC);
    TKinds = set of TKind;
    TSmall = 1..5;
  var
    A: T;
    K: TKind;
    S: TKinds;
    function Name: string;
    class function Info: PTypeInfo; static;
    class function SmallInfo: PTypeInfo; static;
    function Count: Integer;
  end;

  TBag<T> = class
  type
    TState = (sEmpty, sFull);
  var
    State: TState;
    function Described: string;
  end;

  TPlain = record
  type
    TKind = (pX, pY);
  var
    K: TKind;
  end;

  TU = class
    class function NameOf<T>(const V: T): string; static;
    class function InfoOf<T>: PTypeInfo; static;
  end;

function TDuo<T>.Name: string;
begin
  Result := GetEnumName(TypeInfo(TKind), Ord(K));
end;

class function TDuo<T>.Info: PTypeInfo;
begin
  Result := TypeInfo(TKind);
end;

class function TDuo<T>.SmallInfo: PTypeInfo;
begin
  Result := TypeInfo(TSmall);
end;

function TDuo<T>.Count: Integer;
var
  J: Integer;
begin
  Result := 0;
  for J := Ord(Low(TKind)) to Ord(High(TKind)) do
    if TKind(J) in S then Inc(Result);
end;

function TBag<T>.Described: string;
begin
  Result := string(PTypeInfo(TypeInfo(TState))^.Name) + ' ' + GetEnumName(TypeInfo(TState), Ord(State));
end;

class function TU.NameOf<T>(const V: T): string;
begin
  Result := string(PTypeInfo(TypeInfo(T))^.Name);
end;

class function TU.InfoOf<T>: PTypeInfo;
begin
  Result := TypeInfo(T);
end;

var
  M: TDuo<Integer>;
  N: TDuo<Byte>;
  P: TPlain;
  I: PTypeInfo;
  B: TBag<string>;

begin
  try
    M.K := TDuo<Integer>.TKind.kB;
    N.K := TDuo<Byte>.TKind.kC;
    WriteLn(M.Name, ' ', N.Name);
    WriteLn(GetEnumName(TypeInfo(TDuo<Integer>.TKind), 2));
    I := TDuo<Integer>.Info;
    WriteLn(I^.Name, ' ', Ord(I^.Kind), ' ', GetTypeData(I)^.MinValue, ' ', GetTypeData(I)^.MaxValue);
    WriteLn(TDuo<Byte>.Info^.Name);
    WriteLn(TDuo<Integer>.Info = TDuo<Byte>.Info, ' ', TDuo<Integer>.Info = TypeInfo(TDuo<Integer>.TKind));
    WriteLn(GetEnumValue(TDuo<Integer>.Info, 'kC'));
    WriteLn(TDuo<Integer>.SmallInfo^.Name, ' ', GetTypeData(TDuo<Integer>.SmallInfo)^.MaxValue);
    WriteLn(TDuo<Integer>.SmallInfo = TDuo<Byte>.SmallInfo);
    M.S := [TDuo<Integer>.TKind.kA, TDuo<Integer>.TKind.kC];
    N.S := [TDuo<Byte>.TKind.kB];
    WriteLn(M.Count, ' ', N.Count);
    P.K := TPlain.TKind.pY;
    WriteLn(GetEnumName(TypeInfo(TPlain.TKind), Ord(P.K)), ' ', PTypeInfo(TypeInfo(TPlain.TKind))^.Name);
    WriteLn(Ord(M.K), ' ', Ord(N.K));
    B := TBag<string>.Create;
    B.State := TBag<string>.TState.sFull;
    WriteLn(B.Described);
    B.Free;
    WriteLn(TU.NameOf<TDuo<Integer>.TKind>(M.K), ' ', TU.NameOf(N.K));
    WriteLn(TU.InfoOf<TDuo<Integer>.TKind> = TDuo<Integer>.Info, ' ', TU.InfoOf<TDuo<Byte>.TKind> = TDuo<Integer>.Info);
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
end.

(* Output:
kB kC
kC
TDuo<System.Integer>.TKind 3 0 2
TDuo<System.Byte>.TKind
FALSE TRUE
2
TDuo<System.Integer>.TSmall 5
FALSE
2 1
pY TPlain.TKind
1 2
TBag<System.string>.TState sFull
TDuo<System.Integer>.TKind TDuo<System.Byte>.TKind
TRUE FALSE
*)
