program WindowsOtherUnits;

{$APPTYPE CONSOLE}

{ The other Windows units the VCL uses, generated from Microsoft's metadata (TO-DO-PAS "Compile VCL: The Other Windows
  Units the VCL Uses"): their records laid out as Delphi's, their constants with Delphi's values and names (Delphi's
  IS_HANJA_ input scopes, its type library's CLASS_TextInputPanel), the text services' SetInputScope, the session
  notifications and a COM interface of the imaging component. The output is dcc64's, built with Delphi's units. }

uses
  Winapi.Windows, Winapi.ActiveX, Winapi.Imm, Winapi.MsCTF, Winapi.UIAutomation, Winapi.TpcShrd, Winapi.PenInputPanel,
  Winapi.Wincodec, Winapi.WinSpool, Winapi.WTSApi32, System.SysUtils;

function Ofs(const Base, Field): NativeInt;
begin
  Result := NativeInt(@Field) - NativeInt(@Base);
end;

var
  Form: TCompositionForm;
  Info4: TPrinterInfo4;
  Info5: TPrinterInfo5;
  Wnd: HWND;
  Factory: IWICImagingFactory;
  Palette: IWICPalette;
  Count: Cardinal;
  Kind: WICBitmapPaletteType;
begin
  Writeln('TCompositionForm ', SizeOf(Form), ' ', Ofs(Form, Form.ptCurrentPos), ' ', Ofs(Form, Form.rcArea));
  Writeln('TPrinterInfo4 ', SizeOf(Info4), ' ', Ofs(Info4, Info4.pServerName), ' ', Ofs(Info4, Info4.Attributes));
  Writeln('TPrinterInfo5 ', SizeOf(Info5), ' ', Ofs(Info5, Info5.Attributes), ' ', Ofs(Info5, Info5.TransmissionRetryTimeout));
  Writeln('imm ', IACE_DEFAULT, ' ', IACE_IGNORENOCONTEXT, ' ', IME_CMODE_NATIVE, ' ', IME_CMODE_KATAKANA, ' ', NI_COMPOSITIONSTR, ' ', CFS_POINT);
  Writeln('scopes ', Ord(IS_DEFAULT), ' ', Ord(IS_HIRAGANA), ' ', Ord(IS_HANJA_HALFWIDTH), ' ', Ord(IS_HANJA_FULLWIDTH), ' ', Ord(IS_ALPHANUMERIC_FULLWIDTH));
  Writeln('constants ', UiaRootObjectId, ' ', TABLET_DISABLE_PRESSANDHOLD or TABLET_DISABLE_FLICKS, ' ', NOTIFY_FOR_THIS_SESSION, ' ',
    PRINTER_ENUM_LOCAL, ' ', PRINTER_ENUM_CONNECTIONS, ' ', WTS_REMOTE_CONNECT);
  Writeln('classes ', GUIDToString(CLASS_TextInputPanel), ' ', GUIDToString(CLSID_WICImagingFactory), ' ', GUIDToString(GUID_ContainerFormatPng));
  Wnd := CreateWindowEx(0, 'STATIC', '', WS_POPUP, 0, 0, 100, 100, 0, 0, HInstance, nil);
  Writeln('msctf ', IsMSCTFAvailable, ' ', SetInputScope(Wnd, IS_DEFAULT));
  Writeln('sessions ', WTSRegisterSessionNotification(Wnd, NOTIFY_FOR_THIS_SESSION), ' ', WTSUnRegisterSessionNotification(Wnd));
  DestroyWindow(Wnd);
  CoInitialize(nil);
  if Succeeded(CoCreateInstance(CLSID_WICImagingFactory, nil, CLSCTX_INPROC_SERVER, IWICImagingFactory, Factory)) then
  begin
    Write('palette ', Factory.CreatePalette(Palette), ' ', Palette.InitializePredefined(WICBitmapPaletteTypeFixedBW, False));
    Palette.GetColorCount(Count);
    Palette.GetType(Kind);
    Writeln(' ', Count, ' ', Ord(Kind));
  end;
  Palette := nil;
  Factory := nil;
  CoUninitialize;
end.

(* Output:
TCompositionForm 28 4 12
TPrinterInfo4 24 8 16
TPrinterInfo5 32 16 24
imm 16 32 1 2 21 2
scopes 0 44 48 49 41
constants 4294967271 65537 0 2 4 3
classes {F9B189D7-228B-4F2B-8650-B97F59E02C8C} {CACAF262-9370-4615-A13B-9F5539DA4C0A} {1B7CFAF4-713F-473C-BBCD-6137425FAEAF}
msctf TRUE 0
sessions TRUE TRUE
palette 0 0 2 2
*)
