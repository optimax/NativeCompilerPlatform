{ What Delphi's Winapi.ShellAPI declares and Microsoft's metadata does not: its library's name, written for Native
  Pascal (TO-DO-PAS "Compile VCL: The Windows Units of the Common Controls and the Shell"). }

const
  shell32 = 'shell32.dll';

type
  { Delphi's TNotifyIconData.SizeOf, the size Shell_NotifyIcon takes in cbSize: the whole record's, as Windows Vista and
    later take it. }
  TNotifyIconDataWHelper = record helper for TNotifyIconDataW
    class function SizeOf: Integer; static;
  end;
