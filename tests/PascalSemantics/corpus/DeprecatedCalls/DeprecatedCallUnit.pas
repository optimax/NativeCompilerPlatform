unit DeprecatedCallUnit;

// The routines and methods DeprecatedCalls calls from another unit (TO-DO-PAS "Native Pascal: W1000 for a Deprecated
// Symbol").

interface

type
  TBase = class
    constructor Make; deprecated;
    class procedure CM2; deprecated;
  end;
  IOld = interface
    procedure IM; deprecated;
  end;

procedure UR; deprecated;

const
  UK = 1 deprecated;

implementation

constructor TBase.Make;
begin
end;

class procedure TBase.CM2;
begin
end;

procedure UR;
begin
end;

end.
