unit OpenCharArraysMixedUnit;
{ OpenCharArraysMixed's unit: a method's open arrays of characters beside each other, a Variant and in Concat. }

interface

type
  TMixer = class
    Tag: AnsiString;
    function Join(const AA: array of AnsiChar; const V: Variant): AnsiString;
    function Order(const A: array of Char; const AA: array of AnsiChar): Integer;
    class function Joined(const A: array of Char; const AA: array of AnsiChar): string;
  end;

implementation

function TMixer.Join(const AA: array of AnsiChar; const V: Variant): AnsiString;
begin
  Result := Tag + (V + AA) + Concat(AA, V);
  if AA = V then Result := Result + '=';
  if V < AA then Result := Result + '<';
end;

function TMixer.Order(const A: array of Char; const AA: array of AnsiChar): Integer;
begin
  if AA < A then Exit(-1);
  if AA > A then Exit(1);
  if A <> AA then Exit(2);
  Result := 0;
end;

class function TMixer.Joined(const A: array of Char; const AA: array of AnsiChar): string;
begin
  Result := Concat(A, 'mn') + Concat(AA, AA) + Concat('kk', A);
end;

end.
