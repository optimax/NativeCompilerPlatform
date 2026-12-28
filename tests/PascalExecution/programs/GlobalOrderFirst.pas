unit GlobalOrderFirst;

{ GlobalOrder's first unit (TO-DO-PAS "Native Pascal: Managed Global Records Finalized in Declaration Order"): its class
  constructor, then its globals' Initialize in the order they are declared, then its initialization section; at the end
  its finalization section, then its globals finalized in that order, then its class destructor. }

interface

type
  TTracked = record
    Tag: Integer;
    class operator Initialize(out R: TTracked);
    class operator Finalize(var R: TTracked);
  end;

  TNoisy = class(TInterfacedObject)
    Tag: Integer;
    constructor Create(ATag: Integer);
    destructor Destroy; override;
  end;

  TFirstSpecial = class
    class constructor Create;
    class destructor Destroy;
    class procedure Touch;
  end;

var
  U1: TTracked;
  UI: IInterface;
  U2: TTracked;

procedure FirstTouch;

implementation

var
  U3: TTracked;

class operator TTracked.Initialize(out R: TTracked);
begin
  R.Tag := 0;
  WriteLn('init');
end;

class operator TTracked.Finalize(var R: TTracked);
begin
  WriteLn('fin ', R.Tag);
end;

constructor TNoisy.Create(ATag: Integer);
begin
  inherited Create;
  Tag := ATag;
end;

destructor TNoisy.Destroy;
begin
  WriteLn('destroy ', Tag);
  inherited;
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

procedure FirstTouch;
begin
  TFirstSpecial.Touch;
  U1.Tag := 11;
  UI := TNoisy.Create(12);
  U2.Tag := 13;
  U3.Tag := 14;
end;

initialization
  WriteLn('first initialization');

finalization
  WriteLn('first finalization');

end.
