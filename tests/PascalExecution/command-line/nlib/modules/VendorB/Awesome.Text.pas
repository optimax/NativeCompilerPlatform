unit Awesome.Text;

{ VendorB's Awesome.Text: VendorA's name, its own declarations (TO-DO-PAS "Native Pascal: Units of One Name From Two
  Modules"): its class has a field VendorA's has not, its record a third field, its list another element type; its
  TCounter counts otherwise, its maker of the name VendorA's has (TO-DO-PAS "Native Pascal: A Twin Unit's Makers Renamed
  by UnitLibrary.OwnNames"). }

interface

type
  TGreeter = class
  private
    FCount: Integer;
  public
    function Greet(const Name: string): string; virtual;
  end;

  TCounter = class
  private
    FCount: Integer;
  public
    constructor Create(AStart: Integer);
    function Next: Integer;
  end;

  TPoint = record
    X, Y, Z: Integer;
  end;

var
  Calls: Integer;

function DoThis: string;
function Vendor: string;

implementation

uses
  System.SysUtils, System.Generics.Collections;

function TGreeter.Greet(const Name: string): string;
begin
  Inc(FCount);
  Result := 'Hi, ' + Name + ' (B' + IntToStr(FCount) + ')';
end;

constructor TCounter.Create(AStart: Integer);
begin
  FCount := AStart * 10;
end;

function TCounter.Next: Integer;
begin
  Inc(FCount, 2);
  Result := FCount;
end;

function DoThis: string;
var
  Lengths: TList<Integer>;
  Total, Length: Integer;
begin
  Inc(Calls);
  Lengths := TList<Integer>.Create;
  try
    Lengths.Add(1);
    Lengths.Add(4);
    Lengths.Add(4);
    Total := 0;
    for Length in Lengths do Inc(Total, Length);
    Result := 'B does that, ' + IntToStr(Total);
  finally
    Lengths.Free;
  end;
end;

function Vendor: string;
begin
  Result := 'VendorB';
end;

initialization
  WriteLn('VendorB''s Awesome.Text starts');

finalization
  WriteLn('VendorB''s Awesome.Text ends');

end.
