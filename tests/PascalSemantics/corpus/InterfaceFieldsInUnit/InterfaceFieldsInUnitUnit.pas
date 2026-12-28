unit InterfaceFieldsInUnitUnit;

interface

type
  I1 = interface
    property P: Integer read GetP; deprecated;
    X: Integer;
  end;

implementation

end.
