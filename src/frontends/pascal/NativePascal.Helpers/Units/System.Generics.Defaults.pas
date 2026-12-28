unit System.Generics.Defaults;

{ Delphi's System.Generics.Defaults (TO-DO-PAS "Native Pascal: The Run-Time Library"): the interfaces of comparers and of
  equality comparers, the default ones of each type, and comparers made of anonymous methods. A default comparer chooses
  by its type argument's kind, GetTypeKind(T), a constant of each instance, as Delphi's does: ordinal values compared as
  numbers, signed or not as their type is, reals as reals, strings by their characters' codes (CompareStr's order),
  byte strings and short strings by their bytes, objects for equality by Equals and GetHashCode, pointers, class
  references, interfaces and dynamic arrays by their addresses, plain procedural values by their code, method pointers
  by their objects, then their code (as TMethod orders them), and records, static arrays, sets and the others by their
  bytes. The hashes are Native Pascal's own (FNV-1a), not Delphi's, so that a TDictionary's order differs from
  Delphi's, which no program should rely on. Written for Native Pascal: nothing in it is copied from Delphi's or Free
  Pascal's run-time libraries. }

interface

uses
  System.SysUtils;

type
  { A comparer: below 0, 0 or above 0 as Left is before, the same as, or after Right. }
  IComparer<T> = interface
    function Compare(const Left, Right: T): Integer;
  end;

  { An equality comparer: whether two values are equal, and a value's hash, the same for equal values. }
  IEqualityComparer<T> = interface
    function Equals(const Left, Right: T): Boolean;
    function GetHashCode(const Value: T): Integer;
  end;

  TComparison<T> = reference to function(const Left, Right: T): Integer;
  TEqualityComparison<T> = reference to function(const Left, Right: T): Boolean;
  THasher<T> = reference to function(const Value: T): Integer;

  { The base of comparers, as Delphi's: Default, the comparer of T's values in their natural order; Construct, a comparer
    whose Compare is a function's. }
  TComparer<T> = class(TInterfacedObject, IComparer<T>)
  public
    class function Default: IComparer<T>;
    class function Construct(const Comparison: TComparison<T>): IComparer<T>;
    function Compare(const Left, Right: T): Integer; virtual; abstract;
  end;

  { The base of equality comparers, as Delphi's: Default, T's equality and hash; Construct, functions'. }
  TEqualityComparer<T> = class(TInterfacedObject, IEqualityComparer<T>)
  public
    class function Default: IEqualityComparer<T>;
    class function Construct(const EqualityComparison: TEqualityComparison<T>; const Hasher: THasher<T>): IEqualityComparer<T>;
    function Equals(const Left, Right: T): Boolean; reintroduce; overload; virtual; abstract;
    function GetHashCode(const Value: T): Integer; reintroduce; overload; virtual; abstract;
  end;

  { A comparer whose Compare is a function's. }
  TDelegatedComparer<T> = class(TComparer<T>)
  private
    FCompare: TComparison<T>;
  public
    constructor Create(const ACompare: TComparison<T>);
    function Compare(const Left, Right: T): Integer; override;
  end;

  { An equality comparer whose Equals and GetHashCode are functions'. }
  TDelegatedEqualityComparer<T> = class(TEqualityComparer<T>)
  private
    FEquals: TEqualityComparison<T>;
    FGetHashCode: THasher<T>;
  public
    constructor Create(const AEquals: TEqualityComparison<T>; const AGetHashCode: THasher<T>);
    function Equals(const Left, Right: T): Boolean; override;
    function GetHashCode(const Value: T): Integer; override;
  end;

implementation

{$POINTERMATH ON}

type
  PAnsiString = ^AnsiString;

  { Any method pointer, as MethodAt reads one, and any plain procedural value, as CodeAt reads one. }
  TMethodPointer = procedure of object;
  TRoutinePointer = procedure;

  { The comparer of a type's values, by its kind. }
  TDefaultComparer<T> = class(TComparer<T>)
  public
    function Compare(const Left, Right: T): Integer; override;
  end;

  { The equality and hash of a type's values, by its kind. }
  TDefaultEqualityComparer<T> = class(TEqualityComparer<T>)
  public
    function Equals(const Left, Right: T): Boolean; override;
    function GetHashCode(const Value: T): Integer; override;
  end;

{ Two numbers compared: -1, 0 or 1. }
function CompareInt64(A, B: Int64): Integer;
begin
  if A < B then
    Result := -1
  else if A > B then
    Result := 1
  else
    Result := 0;
end;

function CompareUInt64(A, B: UInt64): Integer;
begin
  if A < B then
    Result := -1
  else if A > B then
    Result := 1
  else
    Result := 0;
end;

function CompareReal(A, B: Double): Integer;
begin
  if A < B then
    Result := -1
  else if A > B then
    Result := 1
  else
    Result := 0;
end;

{ Count bytes from L and from R compared in order, each as unsigned. }
function CompareBytes(L, R: PByte; Count: Integer): Integer;
var
  I: Integer;
begin
  for I := 0 to Count - 1 do
    if L[I] <> R[I] then
      Exit(Integer(L[I]) - Integer(R[I]));
  Result := 0;
end;

{ Two short strings, at the addresses of their length bytes, compared by their bytes. }
function CompareShort(L, R: PByte): Integer;
var
  Count: Integer;
begin
  Count := L[0];
  if R[0] < Count then
    Count := R[0];
  Result := CompareBytes(L + 1, R + 1, Count);
  if Result = 0 then
    Result := Integer(L[0]) - Integer(R[0]);
end;

{ Two byte strings compared by their bytes. }
function CompareAnsi(const L, R: AnsiString): Integer;
var
  I, Count: Integer;
begin
  Count := Length(L);
  if Length(R) < Count then
    Count := Length(R);
  for I := 1 to Count do
    if L[I] <> R[I] then
      Exit(Ord(L[I]) - Ord(R[I]));
  Result := Length(L) - Length(R);
end;

{ The ordinal value of Size bytes at P, of a signed type or not. }
function OrdinalAt(P: Pointer; Size: Integer; Signed: Boolean): Int64;
begin
  case Size of
    1:
      if Signed then
        Result := PShortInt(P)^
      else
        Result := PByte(P)^;
    2:
      if Signed then
        Result := PSmallInt(P)^
      else
        Result := PWord(P)^;
    4:
      if Signed then
        Result := PInteger(P)^
      else
        Result := PCardinal(P)^;
  else
    Result := PInt64(P)^;
  end;
end;

{ The FNV-1a hash of Count bytes from P, and of a string's characters' codes. }
function HashOfBytes(P: PByte; Count: Integer): Integer;
var
  Hash: Cardinal;
  I: Integer;
begin
  Hash := 2166136261;
  for I := 0 to Count - 1 do
    Hash := (Hash xor P[I]) * 16777619;
  Result := Integer(Hash);
end;

function HashOfString(const S: string): Integer;
var
  Hash: Cardinal;
  I: Integer;
begin
  Hash := 2166136261;
  for I := 1 to Length(S) do
    Hash := (Hash xor Ord(S[I])) * 16777619;
  Result := Integer(Hash);
end;

{ The code and the object of the method pointer at P. A method pointer is the platform's delegate, of 8 bytes, which
  SizeOf gives, not Delphi's TMethod of 16 (TO-DO-PAS "Native Pascal: SizeOf of a Method Pointer Type Beside Its Value's
  Bytes"): two made apart of one object's method are two delegates, equal by their code and object, not by their bytes. }
function MethodAt(P: Pointer): TMethod;
begin
  Result := TMethod(TMethodPointer(P^));
end;

{ Two method pointers compared as TMethod orders them, by their objects, then by their code, as Delphi's comparer does. }
function CompareMethods(const L, R: TMethod): Integer;
begin
  if L < R then
    Result := -1
  else if L > R then
    Result := 1
  else
    Result := 0;
end;

{ The hash of a method pointer's code and object. }
function HashOfMethod(P: Pointer): Integer;
var
  Method: TMethod;
begin
  Method := MethodAt(P);
  Result := HashOfBytes(PByte(@Method), SizeOf(TMethod));
end;

{ The code of the plain procedural value at P, a delegate of the platform's too: two made apart of one routine are equal
  by their code, as Delphi's code pointers are. }
function CodeAt(P: Pointer): Pointer;
var
  Routine: TRoutinePointer;
begin
  Routine := TRoutinePointer(P^);
  Result := @Routine;
end;

{ The hash of a plain procedural value's code. }
function HashOfCode(P: Pointer): Integer;
var
  Code: Pointer;
begin
  Code := CodeAt(P);
  Result := HashOfBytes(PByte(@Code), SizeOf(Pointer));
end;

{ TComparer<T> }

class function TComparer<T>.Default: IComparer<T>;
begin
  Result := TDefaultComparer<T>.Create;
end;

class function TComparer<T>.Construct(const Comparison: TComparison<T>): IComparer<T>;
begin
  Result := TDelegatedComparer<T>.Create(Comparison);
end;

{ TEqualityComparer<T> }

class function TEqualityComparer<T>.Default: IEqualityComparer<T>;
begin
  Result := TDefaultEqualityComparer<T>.Create;
end;

class function TEqualityComparer<T>.Construct(const EqualityComparison: TEqualityComparison<T>; const Hasher: THasher<T>): IEqualityComparer<T>;
begin
  Result := TDelegatedEqualityComparer<T>.Create(EqualityComparison, Hasher);
end;

{ TDelegatedComparer<T> }

constructor TDelegatedComparer<T>.Create(const ACompare: TComparison<T>);
begin
  inherited Create;
  FCompare := ACompare;
end;

function TDelegatedComparer<T>.Compare(const Left, Right: T): Integer;
begin
  Result := FCompare(Left, Right);
end;

{ TDelegatedEqualityComparer<T> }

constructor TDelegatedEqualityComparer<T>.Create(const AEquals: TEqualityComparison<T>; const AGetHashCode: THasher<T>);
begin
  inherited Create;
  FEquals := AEquals;
  FGetHashCode := AGetHashCode;
end;

function TDelegatedEqualityComparer<T>.Equals(const Left, Right: T): Boolean;
begin
  Result := FEquals(Left, Right);
end;

function TDelegatedEqualityComparer<T>.GetHashCode(const Value: T): Integer;
begin
  Result := FGetHashCode(Value);
end;

{ TDefaultComparer<T> }

function TDefaultComparer<T>.Compare(const Left, Right: T): Integer;
var
  L, R: Pointer;
  Signed: Boolean;
begin
  L := @Left;
  R := @Right;
  case GetTypeKind(T) of
    tkInteger, tkInt64, tkEnumeration:
      begin
        { An enumeration of given values has no information (TypeInfo nil): compared unsigned, as dcc64 37.0's
          programs compare it. }
        Signed := (TypeInfo(T) <> nil) and (_PTypeInfo(TypeInfo(T))^.TypeData.MinInt64Value < 0);
        if Signed or (SizeOf(T) < 8) then
          Result := CompareInt64(OrdinalAt(L, SizeOf(T), Signed), OrdinalAt(R, SizeOf(T), Signed))
        else
          Result := CompareUInt64(PUInt64(L)^, PUInt64(R)^);
      end;
    tkChar, tkWChar:
      Result := CompareInt64(OrdinalAt(L, SizeOf(T), False), OrdinalAt(R, SizeOf(T), False));
    tkFloat:
      if SizeOf(T) = 4 then
        Result := CompareReal(PSingle(L)^, PSingle(R)^)
      else
        Result := CompareReal(PDouble(L)^, PDouble(R)^);
    tkUString:
      Result := CompareStr(PString(L)^, PString(R)^);
    tkLString:
      Result := CompareAnsi(PAnsiString(L)^, PAnsiString(R)^);
    tkString:
      Result := CompareShort(PByte(L), PByte(R));
    tkClass, tkClassRef, tkPointer, tkInterface, tkDynArray:
      Result := CompareUInt64(UInt64(PNativeUInt(L)^), UInt64(PNativeUInt(R)^));
    tkProcedure:
      Result := CompareUInt64(UInt64(CodeAt(L)), UInt64(CodeAt(R)));
    tkMethod:
      Result := CompareMethods(MethodAt(L), MethodAt(R));
  else
    Result := CompareBytes(PByte(L), PByte(R), SizeOf(T));
  end;
end;

{ TDefaultEqualityComparer<T> }

function TDefaultEqualityComparer<T>.Equals(const Left, Right: T): Boolean;
var
  L, R: Pointer;
begin
  L := @Left;
  R := @Right;
  case GetTypeKind(T) of
    tkFloat:
      if SizeOf(T) = 4 then
        Result := PSingle(L)^ = PSingle(R)^
      else
        Result := PDouble(L)^ = PDouble(R)^;
    tkUString:
      Result := PString(L)^ = PString(R)^;
    tkLString:
      Result := CompareAnsi(PAnsiString(L)^, PAnsiString(R)^) = 0;
    tkString:
      Result := CompareShort(PByte(L), PByte(R)) = 0;
    tkClass:
      if _PObject(L)^ = nil then
        Result := _PObject(R)^ = nil
      else
        Result := _PObject(L)^.Equals(_PObject(R)^);
    tkProcedure:
      Result := CodeAt(L) = CodeAt(R);
    tkMethod:
      Result := MethodAt(L) = MethodAt(R);
  else
    Result := CompareBytes(PByte(L), PByte(R), SizeOf(T)) = 0;
  end;
end;

function TDefaultEqualityComparer<T>.GetHashCode(const Value: T): Integer;
var
  P: Pointer;
begin
  P := @Value;
  case GetTypeKind(T) of
    tkFloat:
      { 0 and -0 are equal, and so are their hashes. }
      if (SizeOf(T) = 4) and (PSingle(P)^ = 0) or (SizeOf(T) = 8) and (PDouble(P)^ = 0) then
        Result := 0
      else
        Result := HashOfBytes(PByte(P), SizeOf(T));
    tkUString:
      Result := HashOfString(PString(P)^);
    tkLString:
      Result := HashOfBytes(PByte(PAnsiChar(PAnsiString(P)^)), Length(PAnsiString(P)^));
    tkString:
      Result := HashOfBytes(PByte(P) + 1, PByte(P)[0]);
    tkClass:
      { nil's hash is 42, as dcc64 37.0's programs give it (its probes, of any class). }
      if _PObject(P)^ = nil then
        Result := 42
      else
        Result := _PObject(P)^.GetHashCode;
    tkProcedure:
      Result := HashOfCode(P);
    tkMethod:
      Result := HashOfMethod(P);
  else
    Result := HashOfBytes(PByte(P), SizeOf(T));
  end;
end;

end.
