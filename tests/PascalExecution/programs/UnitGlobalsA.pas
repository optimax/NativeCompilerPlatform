unit UnitGlobalsA;
{ UnitGlobalsAtTheirEnd.dpr's first unit ("Across" slice 3, Documents/architecture/pascal-csharp-across-draft.md, section
  5.7, and its question 1): UnitGlobalsB uses it in its interface, and it uses UnitGlobalsB in its implementation, so it
  starts first. Its initialization uses UnitGlobalsB's class before UnitGlobalsB starts, whose reference exists then;
  its finalization, after UnitGlobalsB's, finds UnitGlobalsB's string, interface and dynamic array released, since a
  unit's globals are finalized with it. }

interface

type
  TNoisy = class(TInterfacedObject)
  public
    Name: string;
    constructor Create(const AName: string);
    destructor Destroy; override;
  end;

implementation

uses
  UnitGlobalsB;

constructor TNoisy.Create(const AName: string);
begin
  inherited Create;
  Name := AName;
end;

destructor TNoisy.Destroy;
begin
  WriteLn(Name, ' destroyed');
  inherited;
end;

initialization
  WriteLn('A initialization, ', TFromB.ClassName, ' from ', TFromB.ClassParent.ClassName);

finalization
  WriteLn('A finalization: B.S = ''', UnitGlobalsB.S, ''', B.I assigned ', UnitGlobalsB.I <> nil, ', B.D length ', Length(UnitGlobalsB.D));
end.
