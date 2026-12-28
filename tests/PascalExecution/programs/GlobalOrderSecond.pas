unit GlobalOrderSecond;

{ GlobalOrder's second unit, which uses the first (TO-DO-PAS "Native Pascal: Managed Global Records Finalized in
  Declaration Order"): initialized after it, finalized before it, its globals in the order they are declared, a record's
  fields from the last. }

interface

uses
  GlobalOrderFirst;

type
  TMixed = record
    I1: IInterface;
    T1: TTracked;
    I2: IInterface;
    T2: TTracked;
  end;

var
  V1: TTracked;
  VM: TMixed;
  V2: TTracked;

procedure SecondTouch;

implementation

procedure SecondTouch;
begin
  V1.Tag := 21;
  VM.I1 := TNoisy.Create(22);
  VM.T1.Tag := 23;
  VM.I2 := TNoisy.Create(24);
  VM.T2.Tag := 25;
  V2.Tag := 26;
end;

initialization
  WriteLn('second initialization');

finalization
  WriteLn('second finalization');

end.
