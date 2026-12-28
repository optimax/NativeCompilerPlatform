procedure FreeThemeLibrary;
begin
end;

function InitThemeLibrary: Boolean;
begin
  Result := True;
end;

function UseThemes: Boolean;
begin
  Result := IsAppThemed and IsThemeActive;
end;

function BufferedPaintMakeOpaque(hBufferedPaint: HPAINTBUFFER; prc: PRect): HResult;
begin
  Result := BufferedPaintSetAlpha(hBufferedPaint, prc, 255);
end;

function BufferedPaintMakeOpaque(hBufferedPaint: HPAINTBUFFER; const prc: TRect): HResult;
begin
  Result := BufferedPaintSetAlpha(hBufferedPaint, @prc, 255);
end;
