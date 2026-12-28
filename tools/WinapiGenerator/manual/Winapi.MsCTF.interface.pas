{ What Delphi's Winapi.MsCTF declares and Microsoft's metadata does not, written for Native Pascal (TO-DO-PAS "Compile
  VCL: The Other Windows Units the VCL Uses"): Delphi's names of two input scopes, the text services' library and its
  SetInputScope, and whether the library is there. }

const
  IS_HANJA_HALFWIDTH = IS_HANGUL_HALFWIDTH;
  IS_HANJA_FULLWIDTH = IS_HANGUL_FULLWIDTH;
  MsCTFModName = 'msctf.dll';

type
  TInputScope = InputScope;

function IsMSCTFAvailable: Boolean;
function SetInputScope(Wnd: HWND; Scope: InputScope): HRESULT;
