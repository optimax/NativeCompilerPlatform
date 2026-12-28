program PropertyAccessorEndAfterClassVar;

{$APPTYPE CONSOLE}

// What follows a property's accessor, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Property Accessor's Dot in a
// Used Unit and After a class var Accessor, as dcc64", its probes): after an instance field the elements indexed (an array's, E2010 where the element
// is not the property's type), a dereference E2010 or the property's end; after a class var, a method or a name of no
// member a bracket, a parenthesis or a caret ends the property, "';' expected but '[' found" where no error of the
// accessor's is close before it, E2459 at a class var's bracket, and what follows read as the type's next member;
// `function F: Integer;` among the names read after a class var's dot E2023. dcc64's rule for errors close together
// leaves out an error at most 10 columns after the last reported on its line. dcc64's lines. Written for these checks.

type
  TR = record
    Arr: array[0..1] of Integer;
    X: Integer;
  end;
  TBase = class
  public
    FArr: array[0..1] of Integer;
    FP: PInteger;
    FI: Integer;
    FR: TR;
    class var CI: Integer;
    class var CArr: array[0..1] of Integer;
    class var CP: PInteger;
    class var CV: TR;
    function GetI: Integer;
    class function CF(X: Integer): Integer; static;
  end;
  T1 = class(TBase)
    property P: Integer read FArr[0];
    property Q: Integer read FI;
  end;
  T2 = class(TBase)
    property P: Integer read FP^;
    property Q: Integer read FI;
  end;
  T3 = class(TBase)
    property P: Integer read GetI(1);
    property Q: Integer read FI;
  end;
  T4 = class(TBase)
    property P: Integer read FR.Arr[1];
    property Q: Integer read FI;
  end;
  T5 = class(TBase)
    property P: Integer read Missing[0];
    property Q: Integer read FI;
  end;
  T6 = class(TBase)
    class property P: Integer read CI[0];
    property Q: Integer read FI;
  end;
  T7 = class(TBase)
    class property P: Integer read CI^;
    property Q: Integer read FI;
  end;
  T8 = class(TBase)
    class property P: Integer read CArr[0];
    property Q: Integer read FI;
  end;
  T9 = class(TBase)
    class property P: Integer read CArr(0);
    property Q: Integer read FI;
  end;
  T10 = class(TBase)
    class property P: PInteger read CP^;
    property Q: Integer read FI;
  end;
  T11 = class(TBase)
    class property P: Integer read CF(1);
    property Q: Integer read FI;
  end;
  T12 = class(TBase)
    property P: Integer read GetI[1];
    property Q: Integer read FI;
  end;
  T13 = class(TBase)
    property P: Integer read FI^;
    property Q: Integer read FI;
  end;
  T14 = class(TBase)
    class property P: Integer read CI [0];
    property Q: Integer read FI;
  end;
  T15 = class(TBase)
    class property C1: Integer read CV.X;
    function F: Integer;
  end;

function TBase.GetI: Integer; begin Result := 0; end;
class function TBase.CF(X: Integer): Integer; begin Result := X; end;
function T15.F: Integer; begin Result := 0; end;

begin
end.
