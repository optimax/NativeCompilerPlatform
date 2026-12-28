unit OverloadReversedFirst;
{ A unit of OverloadUnitOrderReversed: an overload of P that ties with the others, deprecated with its unit's name, and one of Q
  of an Integer's result. Written for these checks. }

interface

function P(X: Integer): Integer; overload; deprecated 'First';
function Q(X: string): Integer; overload;

implementation

function P(X: Integer): Integer;
begin
  Result := X;
end;

function Q(X: string): Integer;
begin
  Result := Length(X);
end;

end.
