program AnonymousCaptureKinds;

{ What an anonymous method cannot capture, each E2555 at its name in one anonymous method, as dcc64 37.0 reports them, which
  reports E2555 only in the first anonymous method that has one (TO-DO-PAS "Native Pascal: E2555 Only in the First
  Anonymous Method That Has One"; the corpus's Captures, RecordSelfCaptures and MethodResultErrors, written before, now
  hold dcc64's lists, the later cases left out): a helper's Self named, a var, an out and a const [Ref] parameter, Result,
  the function's name assigned and a nested routine named. Written for these checks. }

uses
  SysUtils;

type
  TIntegerHelper = record helper for Integer
    function Later(var V: Integer; out O: Integer; const [Ref] R: Integer): TFunc<Integer>;
  end;

function TIntegerHelper.Later(var V: Integer; out O: Integer; const [Ref] R: Integer): TFunc<Integer>;

  function Inner: Integer;
  begin
    Result := 1;
  end;

var
  F: TFunc<Integer>;
begin
  F := function: Integer
    begin
      Result := Self;
      Result := V + O;
      Result := R;
      Later := nil;
      Result := Inner;
    end;
  Result := F;
end;

begin
end.
