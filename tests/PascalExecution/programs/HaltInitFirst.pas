unit HaltInitFirst;

{ HaltInInitialization's first unit (TO-DO-PAS "Native Pascal: Halt During Initialization Finalizes the Units
  Initialized"): initialized before the unit that halts, so finalized: its section, its global, its class destructor. }

interface

type
  TTracked = record
    Tag: Integer;
    class operator Initialize(out R: TTracked);
    class operator Finalize(var R: TTracked);
  end;

  TFirstSpecial = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

var
  GA: TTracked;

implementation

class operator TTracked.Initialize(out R: TTracked);
begin
  R.Tag := 0;
  WriteLn('init');
end;

class operator TTracked.Finalize(var R: TTracked);
begin
  WriteLn('fin ', R.Tag);
end;

class constructor TFirstSpecial.Create;
begin
  WriteLn('first class constructor');
end;

class destructor TFirstSpecial.Destroy;
begin
  WriteLn('first class destructor');
end;

class procedure TFirstSpecial.Touch;
begin
end;

initialization
  TFirstSpecial.Touch;
  GA.Tag := 1;
  WriteLn('first initialization');

finalization
  WriteLn('first finalization');

end.
