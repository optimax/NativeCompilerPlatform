unit HaltInitLater;

{ HaltInInitialization's third unit (TO-DO-PAS "Native Pascal: Halt During Initialization Finalizes the Units
  Initialized"): never initialized, so never finalized: not its section, its global nor its class destructor. }

interface

uses
  HaltInitFirst;

type
  TLaterSpecial = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

var
  GC: TTracked;

implementation

class constructor TLaterSpecial.Create;
begin
  WriteLn('later class constructor');
end;

class destructor TLaterSpecial.Destroy;
begin
  WriteLn('later class destructor');
end;

class procedure TLaterSpecial.Touch;
begin
end;

initialization
  TLaterSpecial.Touch;
  GC.Tag := 4;
  WriteLn('later initialization');

finalization
  WriteLn('later finalization');

end.
