unit MethodResultsPix;
{ A routine for MethodResults whose name a method has: TCanvas.GetPixel calls it qualified. }

interface

function GetPixel(X, Y: Integer): Integer;

implementation

function GetPixel(X, Y: Integer): Integer;
begin
  Result := X * 10 + Y;
end;

end.
