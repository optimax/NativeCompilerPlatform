unit GlobalsHeld;
{ A unit with a global interface, which GlobalsReleased.dpr uses (TO-DO-PAS "Native Pascal: Globals Released at the
  End"): its finalization section runs while the global still holds its object, and the global is released after the
  program's globals, its object destroyed then. }

interface

type
  TTracked = class(TInterfacedObject)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

var
  UnitHeld: IInterface;

implementation

constructor TTracked.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  WriteLn('made ', FName);
end;

destructor TTracked.Destroy;
begin
  WriteLn('destroyed ', FName);
  inherited;
end;

initialization
  UnitHeld := TTracked.Create('the unit''s global');

finalization
  WriteLn('GlobalsHeld finalized, its global held: ', UnitHeld <> nil);
end.
