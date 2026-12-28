unit GenericRecordMethodThunksUnit;
{ The generic record of GenericRecordMethodThunks: methods whose templates make method pointers of its other methods and take
  their addresses. Written for these checks. }

interface

uses
  System.SysUtils;

type
  TGet = function: string of object;
  TStep = procedure of object;
  TJoin = function(N: Integer; const S: string): string of object;

  TNamed<T> = record
    V: T;
    Tag: Integer;
    function Show: string;
    procedure Bump;
    function Joined(N: Integer; const S: string): string;
    function Fails: string;
    function Taken: TGet;
    function Stepper: TStep;
    function Joiner: TJoin;
    function Failing: TGet;
    function Code: Pointer;
    function Same(const G: TGet): Boolean;
    function Called(const G: TGet): string;
    function Given: string;
    function OtherOf(var R: TNamed<T>): TGet;
    function ConstOf(const R: TNamed<T>): TGet;
  end;

  TCalls = class
    class function OfRecord<T>(var R: TNamed<T>): TGet; static;
    class function CodeOf<T>: Pointer; static;
  end;

implementation

function TNamed<T>.Show: string;
begin
  Result := 'show' + IntToStr(SizeOf(V)) + ':' + IntToStr(Tag);
end;

procedure TNamed<T>.Bump;
begin
  Inc(Tag);
end;

function TNamed<T>.Joined(N: Integer; const S: string): string;
begin
  Result := S + IntToStr(N + Tag);
end;

function TNamed<T>.Fails: string;
begin
  raise Exception.Create('fails' + IntToStr(Tag));
end;

function TNamed<T>.Taken: TGet;
begin
  Result := Show;
end;

function TNamed<T>.Stepper: TStep;
begin
  Result := Self.Bump;
end;

function TNamed<T>.Joiner: TJoin;
begin
  Result := Joined;
end;

function TNamed<T>.Failing: TGet;
begin
  Result := Fails;
end;

function TNamed<T>.Code: Pointer;
begin
  Result := Addr(TNamed<T>.Show);
end;

function TNamed<T>.Same(const G: TGet): Boolean;
begin
  Result := (TMethod(G).Data = @Self) and (TMethod(G).Code = @TNamed<T>.Show);
end;

function TNamed<T>.Called(const G: TGet): string;
begin
  Result := G();
end;

function TNamed<T>.Given: string;
begin
  Result := Called(Show);
end;

function TNamed<T>.OtherOf(var R: TNamed<T>): TGet;
begin
  Result := R.Show;
end;

function TNamed<T>.ConstOf(const R: TNamed<T>): TGet;
begin
  Result := R.Show;
end;

class function TCalls.OfRecord<T>(var R: TNamed<T>): TGet;
begin
  Result := R.Show;
end;

class function TCalls.CodeOf<T>: Pointer;
begin
  Result := Addr(TNamed<T>.Show);
end;

end.
