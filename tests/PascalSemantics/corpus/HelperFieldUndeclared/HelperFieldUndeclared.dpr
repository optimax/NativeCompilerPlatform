program HelperFieldUndeclared;

{$APPTYPE CONSOLE}

// A helper's field (E2599), which dcc64 37.0 does not declare (TO-DO-PAS "Native Pascal: A Helper's Field Left
// Undeclared and Field Initializers Refused, as dcc64", its probes): a property's accessor naming it E2168, a class
// property's too, its name in a method E2003, after Self too. dcc64's lines. Written for these checks.

type
  TR = record
    X: Integer;
  end;
  TH1 = record helper for TR
    F: Integer;
    function GetF: Integer;
    property P: Integer read F;
  end;
  TH2 = record helper for TR
    F: Integer;
    class property P: Integer read F;
  end;
  TH3 = class helper for TObject
    F, G: Integer;
    procedure M;
  end;

function TH1.GetF: Integer;
begin
  Result := F;
end;

procedure TH3.M;
begin
  F := 1;
  Self.G := 2;
end;

var
  Z: Integer;
begin
  Z := Gone;
end.
