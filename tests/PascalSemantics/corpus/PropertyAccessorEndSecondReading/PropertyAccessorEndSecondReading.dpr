program PropertyAccessorEndSecondReading;

{$APPTYPE CONSOLE}

// A property's accessor followed by a dot that only the reading after another such dot reaches, as dcc64 37.0 reads it
// (TO-DO-PAS "Native Pascal: A Property Accessor's Dot in a Used Unit and After a class var Accessor, as dcc64", its
// probes): `X: Integer;` after the first dot a field, where the first reading of the property found an error and passed the second property over; each dot
// taken for its property's semicolon. dcc64's lines. Written for these checks.

type
  TR = record
    X, Y: Integer;
  end;
  TBase = class
  public
    FI: Integer;
    class var CV: TR;
    class var CW: TR;
  end;
  T1 = class(TBase)
    property P: Integer read CV.X: Integer;
    property Q: Integer read CW.Y;
  end;
  T2 = class(TBase)
    property P: Integer read CV.X: Integer;
    procedure M;
    property Q: Integer read CW.Y;
    property R: Integer read CV.Y;
  end;

begin
end.
