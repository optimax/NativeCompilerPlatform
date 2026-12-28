unit VarParameterTypeNamesUnit;

interface

type
  TURec = record A: Integer; end;
  TUC = class
  type
    TUN = record B: Integer; end;
  end;

var
  UAnon: record Z: Integer end;

implementation

end.
