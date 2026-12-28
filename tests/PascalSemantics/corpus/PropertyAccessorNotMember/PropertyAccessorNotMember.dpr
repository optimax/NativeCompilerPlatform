program PropertyAccessorNotMember;

{$APPTYPE CONSOLE}

// A property's read or write specifier that names no field or method of its type or its ancestors, as dcc64 37.0 reports
// it (TO-DO-PAS "Native Pascal: E2168 for a Property Accessor That Is No Member"): E2168 at the name for one undeclared, a
// global variable or routine, a field or a method declared after the property, another property, a constant, a type and
// a constructor; the property then has no such accessor, E2130 where it is read and E2129 where it is written. An
// ancestor's private field of the unit is one. dcc64's lines. Written for these checks.

var
  G: Integer;

function GetG: Integer;
begin
  Result := G;
end;

type
  TBase = class
  private
    FBase: Integer;
  end;

  TC = class(TBase)
  public const
    K = 5;
  public type
    TNested = Integer;
  private
    FX: Integer;
    function GetX: Integer;
  public
    property Other: Integer read FX;
    property P1: Integer read Missing;
    property P2: Integer read G;
    property P3: Integer read FLater;
    property P4: Integer read FX write Missing2;
    property P5: Integer read FX write G;
    property P6: Integer read GetG;
    property P7: Integer read GetLater;
    property P8: Integer read Other;
    property P9: Integer read K;
    property P10: Integer read TNested;
    property P11: Integer read Create;
    property P12: Integer read Missing3 write Missing4;
    property P13: Integer read
      Missing5;
    property P14: Integer read FBase write FBase;
    property P15: Integer read GetX write FX;
    property P16: Integer read Missing6 write FX;
  var
    FLater: Integer;
    function GetLater: Integer;
  end;

function TC.GetX: Integer;
begin
  Result := FX;
end;

function TC.GetLater: Integer;
begin
  Result := FLater;
end;

var
  C: TC;
  I: Integer;

begin
  C := TC.Create;
  I := C.P1;
  C.P1 := 1;
  I := C.P4;
  C.P4 := 1;
  I := C.P12;
  C.P12 := 1;
  C.P16 := 1;
  I := C.P16;
  C.P14 := C.P15;
  WriteLn(I);
end.
