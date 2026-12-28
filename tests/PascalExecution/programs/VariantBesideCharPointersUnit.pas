unit VariantBesideCharPointersUnit;
{ VariantBesideCharPointers' unit: a method's and a class method's Variant beside character pointers. }

interface

type
  TCharJoiner = class
    Tag: Variant;
    function Join(PA: PAnsiChar; PC: PChar): AnsiString;
    class function Order(const V: Variant; PA: PAnsiChar): Integer;
  end;

implementation

function TCharJoiner.Join(PA: PAnsiChar; PC: PChar): AnsiString;
begin
  Result := (Tag + PA) + '|' + (PC + Tag);
  if Tag = PA then Result := Result + '=';
  if PA < Tag then Result := Result + '<';
end;

class function TCharJoiner.Order(const V: Variant; PA: PAnsiChar): Integer;
begin
  if V < PA then Exit(-1);
  if V > PA then Exit(1);
  Result := 0;
end;

end.
