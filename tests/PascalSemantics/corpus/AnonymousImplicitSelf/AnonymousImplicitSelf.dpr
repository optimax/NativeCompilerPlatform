program AnonymousImplicitSelf;

{ E2555 for a record's Self that an anonymous method uses through a member named without Self, as dcc64 37.0 reports it
  (TO-DO-PAS "Native Pascal: E2555 Only in the First Anonymous Method That Has One"): once, at the end of the method whose
  Self it is (a nested routine's anonymous method's, a nested anonymous method's too), where no error has been reported;
  a later method's, after that error, is not reported. Written for these checks. }

uses
  SysUtils;

type
  TRec = record
    X: Integer;
    function Get: Integer;
    function Twice: TFunc<Integer>;
    function Nested: Integer;
  end;

function TRec.Get: Integer;
begin
  Result := X;
end;

function TRec.Twice: TFunc<Integer>;
var
  F: TFunc<Integer>;
begin
  F := function: Integer begin Result := X end;
  Result := function: Integer
    begin
      Result := Get + 1;
    end;
end;

function TRec.Nested: Integer;
var
  F: TFunc<Integer>;

  procedure Inner;
  begin
    F := function: Integer begin Result := X end;
  end;

begin
  Inner;
  Result := 0;
end;

begin
end.
