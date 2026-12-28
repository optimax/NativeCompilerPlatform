program FontEnumNames;

{ TO-DO-PAS "Compile VCL: Winapi.Windows' Other Font Enumeration Names": Winapi.Windows declares RASTER_FONTTYPE,
  DEVICE_FONTTYPE, TFNFontEnumProc and EnumFontFamilies as Delphi's unit names them. EnumFontFamilies without a family
  calls the routine once for each family; with Arial's name, once for each of its faces, each a TrueType face. The
  output below is dcc64 37.0's. }

{$APPTYPE CONSOLE}

uses
  Winapi.Windows;

var
  Families, TrueTypes, Others, ArialFaces: Integer;

function CountFamily(const LogFont: TLogFont; const Metric: TTextMetric; FontType: DWORD; Data: LPARAM): Integer; stdcall;
begin
  Inc(PInteger(Data)^);
  if FontType and TRUETYPE_FONTTYPE <> 0 then
    Inc(TrueTypes)
  else if FontType and (RASTER_FONTTYPE or DEVICE_FONTTYPE) <> 0 then
    Inc(Others);
  Result := 1;
end;

function FindArial(const LogFont: TLogFont; const Metric: TTextMetric; FontType: DWORD; Data: LPARAM): Integer; stdcall;
begin
  if (FontType and TRUETYPE_FONTTYPE <> 0) and (string(PChar(@LogFont.lfFaceName[0])) = 'Arial') then
    Inc(PInteger(Data)^);
  Result := 2;
end;

function StopAtFirst(const LogFont: TLogFont; const Metric: TTextMetric; FontType: DWORD; Data: LPARAM): Integer; stdcall;
begin
  Inc(PInteger(Data)^);
  Result := 0;
end;

var
  DC: HDC;
  Proc: TFNFontEnumProc;
  Done, Calls: Integer;
begin
  Writeln('Types ', RASTER_FONTTYPE, ' ', DEVICE_FONTTYPE, ' ', TRUETYPE_FONTTYPE, ' ', SizeOf(TFNFontEnumProc));
  DC := GetDC(0);
  Proc := @CountFamily;
  Done := EnumFontFamilies(DC, nil, Proc, LPARAM(@Families));
  Writeln('Families ', Done, ' ', Families > 10, ' ', TrueTypes > 0, ' ', TrueTypes + Others <= Families);
  Done := EnumFontFamiliesW(DC, 'Arial', @FindArial, LPARAM(@ArialFaces));
  Writeln('Arial ', Done, ' ', ArialFaces >= 1);
  Calls := 0;
  Done := EnumFontFamilies(DC, nil, @StopAtFirst, LPARAM(@Calls));
  Writeln('Stopped ', Done, ' ', Calls);
  ReleaseDC(0, DC);
end.

(* Output:
Types 1 2 4 8
Families 1 TRUE TRUE TRUE
Arial 2 TRUE
Stopped 0 1
*)
