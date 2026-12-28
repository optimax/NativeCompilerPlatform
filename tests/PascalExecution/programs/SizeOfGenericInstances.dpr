program SizeOfGenericInstances;
{ SizeOf of a generic record's instance at a type parameter in a generic body (TO-DO-PAS "Native Pascal: SizeOf of a Generic
  Record's Instance at a Type Parameter in a Generic Body, as dcc64"): dcc64 37.0 gives each instance's size, of the type
  named (TDuo<T>, the record named in its own methods, TDuo<TDuo<T>>) and of a value of it (Self, a local, a pointer's target,
  an element, a function's result, a procedural value's), in the record's own methods (templates where its struct is one,
  the frontend's instances where a class variable or a layout Delphi lays out otherwise keeps it the frontend's), in a
  generic class's methods and in generic methods, at instances that lay out naturally and at those that do not (a set of 4
  bytes after a Byte, a packed record). Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TDuo<T> = record
    A, B: T;
    function Size: Integer;
    function SelfSize: Integer;
    class function ClassSize: Integer; static;
  end;

  TMixed<T> = record
    B: Byte;
    X: T;
    function Size: Integer;
  end;

  TTrio<T> = record
    A: array[0..2] of T;
  end;

  THeld<T> = record
    class var Count: Integer;
    var I: Int64;
    X: T;
    function Size: Integer;
  end;

  TSet4 = set of 0..31;
  TSet3 = set of 0..20;
  TWide = record
    D: Double;
    B: Byte;
  end;
  TPack = packed record
    B: Byte;
    I: Integer;
  end;

  TBox<T> = class
    F: TFunc<TDuo<T>>;
    function Sizes: string;
    function GetDuo: TDuo<T>;
    function Values: string;
  end;

  TUtil = class
    class function Size<T>: Integer; static;
    class function MixedSize<T>: Integer; static;
    class function Both<T, U>: Integer; static;
    class procedure ShowBox<T>(const Name: string); static;
  end;

function TDuo<T>.Size: Integer;
begin
  Result := SizeOf(TDuo<T>);
end;

function TDuo<T>.SelfSize: Integer;
begin
  Result := SizeOf(Self);
end;

class function TDuo<T>.ClassSize: Integer;
begin
  Result := SizeOf(TDuo<T>) + SizeOf(T) * 100;
end;

function TMixed<T>.Size: Integer;
begin
  Result := SizeOf(TMixed<T>) * 10 + SizeOf(Self);
end;

function THeld<T>.Size: Integer;
begin
  Result := SizeOf(THeld<T>) * 10 + SizeOf(TDuo<T>);
end;

function TBox<T>.Sizes: string;
begin
  Result := Format('%d %d %d %d %d', [SizeOf(TDuo<T>), SizeOf(TMixed<T>), SizeOf(TTrio<T>), SizeOf(THeld<T>), SizeOf(TDuo<TDuo<T>>)]);
end;

function TBox<T>.GetDuo: TDuo<T>;
begin
  Result := Default(TDuo<T>);
end;

function TBox<T>.Values: string;
var
  D: TDuo<T>;
  P: ^TDuo<T>;
  A: TArray<TDuo<T>>;
begin
  P := @D;
  SetLength(A, 1);
  Result := Format('%d %d %d %d %d %d %d', [SizeOf(D), SizeOf(P^), SizeOf(A[0]), SizeOf(A), SizeOf(F), SizeOf(GetDuo), SizeOf(TArray<TDuo<T>>)]);
  if P = nil then Result := '';
end;

class function TUtil.Size<T>: Integer;
begin
  Result := SizeOf(TDuo<T>);
end;

class function TUtil.MixedSize<T>: Integer;
begin
  Result := SizeOf(TMixed<T>);
end;

class function TUtil.Both<T, U>: Integer;
var
  D: TDuo<T>;
begin
  Result := SizeOf(TDuo<T>) * 1000 + SizeOf(TMixed<U>) * 10 + SizeOf(D) div SizeOf(TDuo<T>);
end;

class procedure TUtil.ShowBox<T>(const Name: string);
var
  Box: TBox<T>;
begin
  Box := TBox<T>.Create;
  try
    WriteLn(Name, ': ', Box.Sizes, ' / ', Box.Values);
  finally
    Box.Free;
  end;
end;

var
  DI: TDuo<Integer>;
  DS: TDuo<string>;
  DB: TDuo<Byte>;
  DW: TDuo<TWide>;
  MI: TMixed<Integer>;
  M4: TMixed<TSet4>;
  MP: TMixed<TPack>;
  HI: THeld<Integer>;
  HB: THeld<Byte>;
begin
  WriteLn('Own: ', DI.Size, ' ', DS.Size, ' ', DB.Size, ' ', DW.Size);
  WriteLn('Self: ', DI.SelfSize, ' ', DS.SelfSize, ' ', DB.SelfSize, ' ', DW.SelfSize);
  WriteLn('Class: ', TDuo<Integer>.ClassSize, ' ', TDuo<Byte>.ClassSize, ' ', TDuo<Int64>.ClassSize, ' ', TDuo<ShortString>.ClassSize);
  WriteLn('Mixed: ', MI.Size, ' ', M4.Size, ' ', MP.Size);
  WriteLn('Held: ', HI.Size, ' ', HB.Size);
  TUtil.ShowBox<Integer>('Integer');
  TUtil.ShowBox<Byte>('Byte');
  TUtil.ShowBox<string>('string');
  TUtil.ShowBox<TSet4>('TSet4');
  TUtil.ShowBox<TPack>('TPack');
  TUtil.ShowBox<TWide>('TWide');
  WriteLn('Util: ', TUtil.Size<Integer>, ' ', TUtil.Size<string>, ' ', TUtil.Size<Byte>, ' ', TUtil.Size<TWide>, ' ', TUtil.Size<TSet3>);
  WriteLn('Util mixed: ', TUtil.MixedSize<Integer>, ' ', TUtil.MixedSize<TSet4>, ' ', TUtil.MixedSize<TSet3>, ' ', TUtil.MixedSize<TPack>, ' ',
    TUtil.MixedSize<Word>, ' ', TUtil.MixedSize<Extended>, ' ', TUtil.MixedSize<ShortString>, ' ', TUtil.MixedSize<TObject>);
  WriteLn('Util both: ', TUtil.Both<Integer, Byte>, ' ', TUtil.Both<Word, Int64>, ' ', TUtil.Both<TPack, TSet4>);
end.

(* Output:
Own: 8 16 2 32
Self: 8 16 2 32
Class: 408 102 816 26112
Mixed: 88 55 66
Held: 168 162
Integer: 8 8 12 16 16 / 8 8 8 8 8 8 8
Byte: 2 2 3 16 4 / 2 2 2 8 2 2 8
string: 16 16 24 16 32 / 16 16 16 8 16 16 8
TSet4: 8 5 12 16 16 / 8 8 8 8 8 8 8
TPack: 10 6 15 16 20 / 10 10 10 8 10 10 8
TWide: 32 24 48 24 64 / 32 32 32 8 32 32 8
Util: 8 16 2 32 8
Util mixed: 8 5 5 6 4 16 257 16
Util both: 8021 4161 10051
*)
