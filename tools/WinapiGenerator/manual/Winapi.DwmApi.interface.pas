{ What Delphi's Winapi.DwmApi declares and Microsoft's metadata does not: its library's name and Delphi's test of the
  desktop's composition, written for Native Pascal (TO-DO-PAS "Compile VCL: The Windows Units of the Common Controls and
  the Shell"). }

const
  dwmapi = 'dwmapi.dll';

{ Whether the desktop window manager composes the desktop (always, from Windows 8 on). }
function DwmCompositionEnabled: Boolean;
