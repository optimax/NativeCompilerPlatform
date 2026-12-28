{ What Delphi's Winapi.UxTheme declares and Microsoft's metadata does not (its library's name, Delphi's routines for the
  theme library, and the SDK's macros): written for Native Pascal with Delphi's names and parameters (TO-DO-PAS "Compile
  VCL: The Windows Units of the Common Controls and the Shell"). Native Pascal imports uxtheme.dll as it imports Windows'
  other libraries, so that the theme library is always there: InitThemeLibrary is True and FreeThemeLibrary does nothing. }

const
  uxtheme = 'uxtheme.dll';
  BPBF_COMPOSITED = BPBF_TOPDOWNDIB;

procedure FreeThemeLibrary;
function InitThemeLibrary: Boolean;
{ Whether the application is themed and the theme is active. }
function UseThemes: Boolean;
function BufferedPaintMakeOpaque(hBufferedPaint: HPAINTBUFFER; prc: PRect): HResult; overload;
function BufferedPaintMakeOpaque(hBufferedPaint: HPAINTBUFFER; const prc: TRect): HResult; overload;
