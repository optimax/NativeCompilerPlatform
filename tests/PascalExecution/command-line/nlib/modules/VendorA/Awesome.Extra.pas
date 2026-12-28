unit Awesome.Extra;

{ VendorA's unit built against VendorA's Awesome.Text: a program that has both vendors' binds its view's uses clause to the
  unit it was built with, by the hash its manifest names (TO-DO-PAS "Native Pascal: Units of One Name From Two Modules").
  It makes VendorA's classes, by TObject's constructor, by TCounter's and by a class reference, so its code has makers of
  the names VendorB's Awesome.Counts' code has (TO-DO-PAS "Native Pascal: A Twin Unit's Makers Renamed by
  UnitLibrary.OwnNames"). }

interface

uses
  Awesome.Text;

function Twice: string;
function Origin: TPoint;
function MakeGreeter: TGreeter;
function MakeCounter(AStart: Integer): TCounter;
function CountFrom(AStart: Integer): Integer;

implementation

type
  TCounters = class of TCounter;

function Twice: string;
begin
  Result := DoThis + '; ' + DoThis;
end;

function Origin: TPoint;
begin
  Result.X := 1;
  Result.Y := 2;
end;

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
