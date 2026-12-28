unit GenericRecordStaticThunksUnit;
{ The generic record of GenericRecordStaticThunks: static methods whose templates make plain procedural values and references
  to routines of its other static methods and take their addresses. Written for these checks. }

interface

uses
  System.SysUtils;

type
  TTwice = function(X: Integer): Integer;
  TNameOf = function(const S: string): string;
  TTwiceRef = reference to function(X: Integer): Integer;
  TSum = function(const A: array of Int64): Int64;

  TNamed<T> = record
    V: T;
    Tag: Integer;
    class function Twice(X: Integer): Integer; static;
    class function NameOf(const S: string): string; static;
    class function Fails(X: Integer): Integer; static;
    class function Sum(const A: array of NativeInt): NativeInt; static;
    function Taken: TTwice;
    function Code: Pointer;
    function BareCode: Pointer;
    function Same(F: TTwice): Boolean;
    function NameTaken: TNameOf;
    function RefTaken: TTwiceRef;
    class function StaticTaken: TTwice; static;
    class function StaticCode: Pointer; static;
    function Failing: TTwice;
    function Called(F: TTwice; X: Integer): Integer;
    function Given(X: Integer): Integer;
    function SumCode: Pointer;
  end;

implementation

class function TNamed<T>.Twice(X: Integer): Integer;
begin
  Result := X * 2 + SizeOf(T);
end;

class function TNamed<T>.NameOf(const S: string): string;
begin
  Result := S + IntToStr(SizeOf(T));
end;

class function TNamed<T>.Fails(X: Integer): Integer;
begin
  raise Exception.Create('fails' + IntToStr(X));
end;

class function TNamed<T>.Sum(const A: array of NativeInt): NativeInt;
var
  I: Integer;
begin
  Result := SizeOf(T);
  for I := 0 to High(A) do
    Inc(Result, A[I]);
end;

function TNamed<T>.Taken: TTwice;
begin
  Result := TNamed<T>.Twice;
end;

function TNamed<T>.Code: Pointer;
begin
  Result := Addr(TNamed<T>.Twice);
end;

function TNamed<T>.BareCode: Pointer;
begin
  Result := @Twice;
end;

function TNamed<T>.Same(F: TTwice): Boolean;
begin
  Result := @F = @TNamed<T>.Twice;
end;

function TNamed<T>.NameTaken: TNameOf;
begin
  Result := NameOf;
end;

function TNamed<T>.RefTaken: TTwiceRef;
begin
  Result := Twice;
end;

class function TNamed<T>.StaticTaken: TTwice;
begin
  Result := Twice;
end;

class function TNamed<T>.StaticCode: Pointer;
begin
  Result := @TNamed<T>.Twice;
end;

function TNamed<T>.Failing: TTwice;
begin
  Result := Fails;
end;

function TNamed<T>.Called(F: TTwice; X: Integer): Integer;
begin
  Result := F(X) + Tag;
end;

function TNamed<T>.Given(X: Integer): Integer;
begin
  Result := Called(Twice, X);
end;

function TNamed<T>.SumCode: Pointer;
begin
  Result := @TNamed<T>.Sum;
end;

end.
