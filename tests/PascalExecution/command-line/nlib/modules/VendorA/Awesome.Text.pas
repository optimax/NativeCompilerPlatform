unit Awesome.Text;

{ VendorA's Awesome.Text: a unit of the name VendorB's has too (TO-DO-PAS "Native Pascal: Units of One Name From Two
  Modules"), with classes, a record, a global, a generic instance and sections of its own; TCounter's constructor gives
  its code a maker of the name VendorB's code has (TO-DO-PAS "Native Pascal: A Twin Unit's Makers Renamed by
  UnitLibrary.OwnNames"). }

interface

type
  TGreeter = class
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
    X, Y: Integer;
  end;

var
  Calls: Integer;

function DoThis: string;
function Vendor: string;

implementation

uses
  System.Generics.Collections;

function TGreeter.Greet(const Name: string): string;
begin
  Result := 'Hello, ' + Name + ' (A)';
end;

constructor TCounter.Create(AStart: Integer);
begin
  FCount := AStart;
end;

function TCounter.Next: Integer;
begin
  Inc(FCount);
  Result := FCount;
end;

function DoThis: string;
var
  Words: TList<string>;
  Word: string;
begin
  Inc(Calls);
  Words := TList<string>.Create;
  try
    Words.Add('A');
    Words.Add('does');
    Words.Add('this');
    Result := '';
    for Word in Words do
      if Result = '' then Result := Word else Result := Result + ' ' + Word;
  finally
    Words.Free;
  end;
end;

function Vendor: string;
begin
  Result := 'VendorA';
end;

initialization
  WriteLn('VendorA''s Awesome.Text starts');

finalization
  WriteLn('VendorA''s Awesome.Text ends');

end.
