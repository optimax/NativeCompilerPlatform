program WindowsThemeHandle;

{$APPTYPE CONSOLE}

{ Winapi.UxTheme's HTHEME and Winapi.CommCtrl's HIMAGELIST as Delphi's units declare them, System's THandle (TO-DO-PAS
  "Compile VCL: Winapi.UxTheme's HTHEME as the VCL Takes It"): a method declared to give a THandle and implemented to
  give an HTHEME, as the VCL's TUxThemeStyle.GetTheme is, a theme's and an image list's handles given to a var parameter
  of THandle, their sizes and ranges, a theme opened, given back through the method and closed, the theme library loaded
  first as Delphi's unit wants it, and an image list made and destroyed. The output is dcc64's, built with Delphi's
  units. }

uses
  Winapi.Windows, Winapi.CommCtrl, Winapi.UxTheme;

type
  TStyle = class
    FTheme: HTHEME;
    function GetTheme: THandle;
  end;

function TStyle.GetTheme: HTHEME;
begin
  Result := FTheme;
end;

procedure Clear(var Handle: THandle);
begin
  Handle := 0;
end;

var
  Style: TStyle;
  Theme: HTHEME;
  Images: HIMAGELIST;
begin
  Writeln('library ', InitThemeLibrary);
  Style := TStyle.Create;
  Style.FTheme := OpenThemeData(0, 'BUTTON');
  Theme := Style.GetTheme;
  Writeln('theme ', Theme <> 0, ' ', Theme = Style.FTheme, ' ', SizeOf(HTHEME), ' ', Low(HTHEME), ' ', High(HTHEME));
  Writeln('closed ', CloseThemeData(Theme));
  Clear(Theme);
  Writeln('cleared ', Theme);
  Style.Free;
  Images := ImageList_Create(16, 16, ILC_COLOR32, 1, 1);
  Writeln('images ', Images <> 0, ' ', ImageList_GetImageCount(Images), ' ', SizeOf(HIMAGELIST), ' ', Low(HIMAGELIST), ' ',
    High(HIMAGELIST));
  Writeln('destroyed ', ImageList_Destroy(Images));
  Clear(Images);
  Writeln('cleared ', Images);
end.

(* Output:
library TRUE
theme TRUE TRUE 8 0 18446744073709551615
closed 0
cleared 0
images TRUE 0 8 0 18446744073709551615
destroyed TRUE
cleared 0
*)
