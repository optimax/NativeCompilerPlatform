unit BareNamesGeneric;
{ A generic TBox<T>, of the name of BareNamesPlain's TBox. }

interface

type
  TBox<T> = class
  public
    Item: T;
    constructor Create(const AItem: T);
    function Describe: string;
  end;

implementation

constructor TBox<T>.Create(const AItem: T);
begin
  inherited Create;
  Item := AItem;
end;

function TBox<T>.Describe: string;
begin
  Result := 'generic box';
end;

end.
