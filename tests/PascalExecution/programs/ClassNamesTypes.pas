unit ClassNamesTypes;
{ ClassNames' types declared in a unit's interface, where Delphi's RTTI gives their qualified names. }

interface

uses
  System.Classes;

type
  TOuter = class
  public type
    TInner = class
    end;
    TBox<T> = class
    end;
    TPoint = record
      X: Integer;
    end;
    TPart = class(TComponent)
    end;
  end;
  TBox<T> = class
  end;
  TPair2<K, V> = class
  end;
  TRecordBox<T> = record
    Value: T;
  end;
  TMyInt = Integer;
  TGenOuter<T> = class
  public type
    TNested = class
    end;
  end;

implementation

end.
