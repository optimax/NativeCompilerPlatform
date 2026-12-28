library Area;
{ A library without a block, which npas builds as a DLL with its import library beside it (TO-DO-PAS "Native Pascal:
  Libraries"). }

function RectangleArea(Width, Height: Double): Double;
begin
  Result := Width * Height;
end;

exports
  RectangleArea;

end.
