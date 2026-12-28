unit HelperScopeHelpers;

{ A class with a helper, and a helper of Integer (TO-DO-PAS "Native Pascal: Helpers"). }

interface

type
  TCounter = class
    Count: Integer;
  end;

  TCounterHelper = class helper for TCounter
    function Doubled: Integer;
  end;

  TTwiceHelper = record helper for Integer
    function Twice: Integer;
  end;

implementation

function TCounterHelper.Doubled: Integer;
begin
  Result := Count * 2;
end;

function TTwiceHelper.Twice: Integer;
begin
  Result := Self * 2;
end;

end.
