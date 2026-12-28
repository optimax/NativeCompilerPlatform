unit OverloadReversedSecond;
{ A unit of OverloadUnitOrderReversed: an overload of P that ties with the others, deprecated with its unit's name, and one of Q
  of a string's result. Written for these checks. }

interface

function P(X: Integer): Integer; overload; deprecated 'Second';
function Q(X: TObject): string; overload;

implementation

function P(X: Integer): Integer;
begin
  Result := X;
end;

function Q(X: TObject): string;
begin
  Result := X.ClassName;
end;

end.
