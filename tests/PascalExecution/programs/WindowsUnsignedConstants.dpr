program WindowsUnsignedConstants;

{$APPTYPE CONSOLE}

{ The Windows constants Delphi's units give unsigned values where Microsoft's metadata gives negative ones (TO-DO-PAS
  "Compile VCL: Windows Constants Delphi Writes Unsigned"): the image lists' CLR_NONE and CLR_DEFAULT as a DWORD's value,
  as case labels and as a colour Windows gives back, the accessibility objects' identifiers, unsigned and as the Integers
  Windows takes, and the shell's SIGDN_ names given to IShellItem.GetDisplayName. The output is dcc64's, built with
  Delphi's units. }

uses
  Winapi.Windows, Winapi.ActiveX, Winapi.CommCtrl, Winapi.ShlObj;

function ColorName(Value: DWORD): string;
begin
  case Value of
    CLR_NONE: Result := 'none';
    CLR_DEFAULT: Result := 'default';
  else
    Result := 'other';
  end;
end;

function NoColor: DWORD;
begin
  Result := CLR_NONE;
end;

var
  Images: HIMAGELIST;
  Item: IShellItem;
  Name: PWideChar;
  Identifier: Integer;
begin
  Writeln(CLR_NONE, ' ', CLR_DEFAULT, ' ', NoColor, ' ', ColorName(CLR_NONE), ' ', ColorName(CLR_DEFAULT), ' ', ColorName(0));
  Images := ImageList_Create(16, 16, ILC_COLOR32, 1, 1);
  ImageList_SetBkColor(Images, CLR_DEFAULT);
  Writeln('image list ', ColorName(ImageList_SetBkColor(Images, CLR_NONE)), ' ', ColorName(ImageList_GetBkColor(Images)),
    ' ', ImageList_GetBkColor(Images) = CLR_NONE);
  ImageList_Destroy(Images);
  Identifier := Integer(OBJID_HSCROLL);
  Writeln(OBJID_CLIENT, ' ', OBJID_SOUND, ' ', OBJID_SYSMENU, ' ', Identifier, ' ', Integer(OBJID_VSCROLL));
  Writeln(SIGDN_NORMALDISPLAY, ' ', SIGDN_FILESYSPATH, ' ', SIGDN_URL, ' ', SIGDN_PARENTRELATIVE);
  CoInitialize(nil);
  if Succeeded(SHCreateItemFromParsingName('C:\', nil, IShellItem, Item)) then
  begin
    if Succeeded(Item.GetDisplayName(SIGDN_FILESYSPATH, Name)) then
    begin
      Writeln('path ', Name);
      CoTaskMemFree(Name);
    end;
    if Succeeded(Item.GetDisplayName(SIGDN_DESKTOPABSOLUTEPARSING, Name)) then
    begin
      Writeln('parsing ', Name);
      CoTaskMemFree(Name);
    end;
  end;
  Item := nil;
  CoUninitialize;
end.

(* Output:
4294967295 4278190080 4294967295 none default other
image list default none TRUE
4294967292 4294967285 4294967295 -6 -5
0 2147844096 2147909632 2148007937
path C:\
parsing C:\
*)
