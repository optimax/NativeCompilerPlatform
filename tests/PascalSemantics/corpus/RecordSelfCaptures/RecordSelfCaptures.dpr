program RecordSelfCaptures;

{ A record's Self, which its methods take by reference, cannot be captured by an anonymous method (E2555), as a var
  parameter cannot (TO-DO-PAS "Native Pascal: Fields of a Record in Nested Routines"): named, or used by a field, a
  property or a method named without it, in the method's block or in a routine nested in it; nor a helper's Self where
  the type it extends is not a class, by its own members or the record's. A member after a dot, a with object's
  member, a class var, a static method and an object's Self can be captured; a nested routine uses a record's Self.
  dcc64 37.0 reports Self named at the name, used through a member at the method's end, and E2555 only where no error
  came before (TO-DO-PAS "Native Pascal: E2555 Only in the First Anonymous Method That Has One"): here Self.X alone. The
  corpus's AnonymousImplicitSelf and AnonymousCaptureKinds hold the others. }

uses
  SysUtils;

type
  TRec = record
  private
    function GetDoubled: Integer;
  public
    X: Integer;
    class var Shared: Integer;
    function Get: Integer;
    class function Zero: Integer; static;
    property Doubled: Integer read GetDoubled;
    procedure Methods;
    function Nested: Integer;
    function Allowed(const Other: TRec): TFunc<Integer>;
  end;

  TIntegerHelper = record helper for Integer
    function Twice: Integer;
    function Later: TFunc<Integer>;
  end;

  TObj = class
    Y: Integer;
    function Later: TFunc<Integer>;
  end;

function TRec.GetDoubled: Integer;
begin
  Result := X * 2;
end;

function TRec.Get: Integer;
begin
  Result := X;
end;

class function TRec.Zero: Integer;
begin
  Result := 0;
end;

procedure TRec.Methods;
var
  F: TFunc<Integer>;
  P: TProc;
begin
  F := function: Integer begin Result := X end;
  F := function: Integer begin Result := Self.X end;
  F := function: Integer begin Result := Doubled end;
  P := procedure begin Get end;
end;

function TRec.Nested: Integer;
var
  F: TFunc<Integer>;

  procedure Inner;
  begin
    F := function: Integer begin Result := X end;
  end;

  function Direct: Integer;
  begin
    Result := X + Self.X + Doubled + Get;
  end;

begin
  Inner;
  Result := Direct;
end;

function TRec.Allowed(const Other: TRec): TFunc<Integer>;
var
  Copy: TRec;
begin
  Copy := Other;
  Result := function: Integer begin Result := Copy.X + Shared + Zero end;
  Result := function: Integer
    begin
      with Copy do
        Result := X;
    end;
end;

function TIntegerHelper.Twice: Integer;
begin
  Result := Self * 2;
end;

function TIntegerHelper.Later: TFunc<Integer>;
begin
  Result := function: Integer begin Result := Self end;
  Result := function: Integer begin Result := Twice end;
end;

function TObj.Later: TFunc<Integer>;
begin
  Result := function: Integer begin Result := Y + Self.Y end;
end;

type
  TRecHelper = record helper for TRec
    function Later: TFunc<Integer>;
  end;

function TRecHelper.Later: TFunc<Integer>;
begin
  Result := function: Integer begin Result := X end;
end;

begin
end.
