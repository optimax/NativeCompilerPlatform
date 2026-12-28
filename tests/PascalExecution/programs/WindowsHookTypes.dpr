program WindowsHookTypes;

{$APPTYPE CONSOLE}

{ The Windows units' hooks as procedural types, as Delphi's declare them (TO-DO-PAS "Compile VCL: The Windows Units' Hooks
  as Procedural Types"): a routine of the hooks' signature assigned to each common dialog record's hook field as the VCL
  assigns its DialogHook (lpfnHook := DialogHook), compared with the routine and called through the field; TEditStream's
  pfnCallback a TEditStreamCallBack, laid out at Delphi's offset in the record packed to 4, given StreamIn and StreamOut
  as the VCL's rich edit gives StreamLoad and StreamSave, and called by a rich edit's EM_STREAMIN and EM_STREAMOUT. The
  output is dcc64's. }

uses
  Winapi.Windows, Winapi.Messages, Winapi.CommDlg, Winapi.RichEdit;

var
  Hooked: Integer;
  Source: AnsiString;
  Read: Integer;
  Written: AnsiString;

function DialogHook(Wnd: HWnd; Msg: UINT; WParam: WPARAM; LParam: LPARAM): UINT_PTR; stdcall;
begin
  Inc(Hooked);
  Result := Msg + UINT(WParam) + 1;
end;

function StreamIn(dwCookie: DWORD_PTR; pbBuff: PByte; cb: Longint; var pcb: Longint): Longint; stdcall;
begin
  pcb := Length(Source) - Read;
  if pcb > cb then pcb := cb;
  if pcb > 0 then Move(Source[Read + 1], pbBuff^, pcb);
  Inc(Read, pcb);
  Result := 0;
end;

function StreamOut(dwCookie: DWORD_PTR; pbBuff: PByte; cb: Longint; var pcb: Longint): Longint; stdcall;
var
  Part: AnsiString;
begin
  SetString(Part, PAnsiChar(pbBuff), cb);
  Written := Written + Part;
  pcb := cb;
  Result := 0;
end;

var
  Open: TOpenFilename;
  Color: TChooseColor;
  Font: TChooseFont;
  Find: TFindReplace;
  Print: TPrintDlg;
  Setup: TPageSetupDlg;
  Stream: TEditStream;
  Count: Longint;
  Buffer: array[0..7] of Byte;
  Wnd: HWND;
begin
  Open.lpfnHook := DialogHook;
  Color.lpfnHook := DialogHook;
  Font.lpfnHook := DialogHook;
  Find.lpfnHook := DialogHook;
  Print.lpfnPrintHook := DialogHook;
  Print.lpfnSetupHook := DialogHook;
  Setup.lpfnPageSetupHook := DialogHook;
  Setup.lpfnPagePaintHook := DialogHook;
  Writeln(Assigned(Open.lpfnHook), ' ', @Open.lpfnHook = @DialogHook, ' ', Open.lpfnHook(0, 10, 1, 0));
  Writeln(Color.lpfnHook(0, 20, 0, 0), ' ', Font.lpfnHook(0, 30, 0, 0), ' ', Find.lpfnHook(0, 40, 0, 0));
  Writeln(Print.lpfnPrintHook(0, 50, 0, 0), ' ', Print.lpfnSetupHook(0, 60, 0, 0));
  Writeln(Setup.lpfnPageSetupHook(0, 70, 0, 0), ' ', Setup.lpfnPagePaintHook(0, 80, 0, 0), ' ', Hooked);
  Setup.lpfnPagePaintHook := nil;
  Writeln(Assigned(Setup.lpfnPagePaintHook), ' ', SizeOf(TEditStream), ' ', NativeUInt(@@Stream.pfnCallback) - NativeUInt(@Stream));

  Source := 'Hook types';
  Stream.dwCookie := 0;
  Stream.dwError := 0;
  Stream.pfnCallback := StreamIn;
  Count := 0;
  Stream.pfnCallback(0, @Buffer, 4, Count);
  Writeln(Count, ' ', Chr(Buffer[0]), Chr(Buffer[3]));
  Read := 0;
  LoadLibrary('Msftedit.dll');
  Wnd := CreateWindowEx(0, 'RICHEDIT50W', '', WS_POPUP, 0, 0, 300, 100, 0, 0, 0, nil);
  SendMessage(Wnd, EM_STREAMIN, SF_TEXT, LPARAM(@Stream));
  Stream.pfnCallback := StreamOut;
  SendMessage(Wnd, EM_STREAMOUT, SF_TEXT, LPARAM(@Stream));
  Writeln(Written, ' ', Stream.dwError);
  DestroyWindow(Wnd);
end.

(* Output:
TRUE TRUE 12
21 31 41
51 61
71 81 8
FALSE 20 12
4 Hk
Hook types 0
*)
