program UsesTwinMakers;

{ Each twin's classes made by a unit built against it, VendorA's by Awesome.Extra and VendorB's, the twin joined second, by
  Awesome.Counts, and by the program: each maker named under its twin's prefix, as the program names it, so that one
  twin's makers are not taken for the other's (TO-DO-PAS "Native Pascal: A Twin Unit's Makers Renamed by
  UnitLibrary.OwnNames"). }

{$APPTYPE CONSOLE}

uses
  VendorA.Awesome.Text, VendorB.Awesome.Text, Awesome.Extra, Awesome.Counts;

var
  GreeterA: VendorA.Awesome.Text.TGreeter;
  GreeterB, GreeterC: VendorB.Awesome.Text.TGreeter;
  CounterA: VendorA.Awesome.Text.TCounter;
  CounterB, CounterC: VendorB.Awesome.Text.TCounter;
begin
  GreeterA := Awesome.Extra.MakeGreeter;
  GreeterB := Awesome.Counts.MakeGreeter;
  GreeterC := VendorB.Awesome.Text.TGreeter.Create;
  WriteLn(GreeterA.Greet('Ann'), ' / ', GreeterB.Greet('Bob'), ' / ', GreeterC.Greet('Cy'));
  WriteLn(TObject(GreeterA) is VendorB.Awesome.Text.TGreeter, ' ', TObject(GreeterB) is VendorB.Awesome.Text.TGreeter, ' ',
    TObject(GreeterC) is VendorB.Awesome.Text.TGreeter);
  CounterA := Awesome.Extra.MakeCounter(1);
  CounterB := Awesome.Counts.MakeCounter(1);
  CounterC := VendorB.Awesome.Text.TCounter.Create(2);
  WriteLn(CounterA.Next, ' ', CounterB.Next, ' ', CounterC.Next);
  WriteLn(Awesome.Extra.CountFrom(3), ' ', Awesome.Counts.CountFrom(3));
  GreeterA.Free;
  GreeterB.Free;
  GreeterC.Free;
  CounterA.Free;
  CounterB.Free;
  CounterC.Free;
end.
