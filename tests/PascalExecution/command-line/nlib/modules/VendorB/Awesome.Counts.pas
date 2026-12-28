unit Awesome.Counts;

{ VendorB's unit built against VendorB's Awesome.Text, the twin a program joins second, which makes its classes as VendorA's
  Awesome.Extra makes VendorA's: by TObject's constructor, by TCounter's and by a class reference. Its makers are named
  under VendorB's prefix, as its twin's own and the program's are, apart from VendorA's (TO-DO-PAS "Native Pascal: A Twin
  Unit's Makers Renamed by UnitLibrary.OwnNames"). }

interface

uses
  Awesome.Text;

function MakeGreeter: TGreeter;
function MakeCounter(AStart: Integer): TCounter;
function CountFrom(AStart: Integer): Integer;

implementation

type
  TCounters = class of TCounter;

function MakeGreeter: TGreeter;
begin
  Result := TGreeter.Create;
end;

function MakeCounter(AStart: Integer): TCounter;
begin
  Result := TCounter.Create(AStart);
end;

function CountFrom(AStart: Integer): Integer;
var
  Counters: TCounters;
  Counter: TCounter;
begin
  Counters := TCounter;
  Counter := Counters.Create(AStart);
  try
    Counter.Next;
    Result := Counter.Next;
  finally
    Counter.Free;
  end;
end;

end.
