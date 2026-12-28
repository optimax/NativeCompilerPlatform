unit NestedOpenArrayParametersUnit;
{ NestedOpenArrayParameters' unit: a method's and a class method's open array parameters in their nested routines. }

interface

type
  TCounter = class
    Largest: Integer;
    procedure Count(const A: array of Integer);
    class function Joined(const A: array of string): string;
  end;

implementation

uses
  System.SysUtils;

procedure TCounter.Count(const A: array of Integer);
  procedure Scan;
  var
    I: Integer;
  begin
    for I := Low(A) to High(A) do
      if A[I] > Largest then Largest := A[I];
  end;
begin
  Largest := 0;
  Scan;
end;

class function TCounter.Joined(const A: array of string): string;
  function Each(Index: Integer): string;
  begin
    Result := A[Index] + IntToStr(Length(A));
  end;
var
  I: Integer;
begin
  Result := '';
  for I := 0 to High(A) do Result := Result + Each(I);
end;

end.
