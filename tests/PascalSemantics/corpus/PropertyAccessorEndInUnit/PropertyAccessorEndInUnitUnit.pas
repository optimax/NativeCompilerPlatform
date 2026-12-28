unit PropertyAccessorEndInUnitUnit;

interface

type
  TR = record
    X: Integer;
  end;
  TBase = class
  public
    FI: Integer;
    class var CV: TR;
    function GetR: TR;
  end;
  T20 = class(TBase)
    property P1: Integer read GetR.X;
  public
    G: Integer;
  end;
  T22 = class(TBase)
    class property C1: Integer read CV.X;
  end;

implementation

function TBase.GetR: TR; begin end;

end.
