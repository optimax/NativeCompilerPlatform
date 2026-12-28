program WindowsStartDocExtTextOut;

{$APPTYPE CONSOLE}

{ Winapi.Windows' StartDoc, ExtTextOut and SetAbortProc's TFNAbortProc as Delphi's unit declares them (TO-DO-PAS "Native
  Pascal: Winapi.Windows' StartDoc, ExtTextOut and ABORTPROC as Delphi Declares Them"), where Windows names its printer
  escapes STARTDOC and EXTTEXTOUT, which Delphi's unit names _STARTDOC and _EXTTEXTOUT: StartDoc's and ExtTextOut's
  forms assigned to procedural variables of Delphi's signatures, ExtTextOut's string and TRect overloads among them
  (SetAbortProc, of a procedural parameter, as a procedural value: ExternalCodeParameterValues);
  ExtTextOut, ExtTextOutA and ExtTextOutW called with a PChar, a string and a TRect, as the VCL's TCanvas.TextOut and
  TextRect call them, drawing on a memory DC's bitmap, its rectangle clipping the text and its widths spacing it;
  StartDoc, StartDocA and StartDocW called on that DC, which is no printer's and refuses them; SetAbortProc given a
  routine as the VCL's printer gives its AbortProc, and the routine called through a TFNAbortProc. The other callbacks
  of the Windows units that Delphi's declare as procedural types and the VCL gives routines: SetWindowsHookEx given a
  thread's message hook as a routine, as its address and as a typed constant of TFNHookProc, as the VCL's application
  gives its HintGetMsgHook, and the hook called by Windows for a message posted to the thread; TBrowseInfo's lpfn a
  TFNBFFCallBack, given a routine, its address and a variable of the type as the VCL's TBrowseForFolder gives its
  BrowseCallbackProc, at Delphi's offset, and called through the field. The output is dcc64's. }

uses
  Winapi.Windows, Winapi.ShlObj;

var
  Aborted: Integer;
  Hook: HHOOK;
  Hooked: Integer;
  HookedMessage: UINT;

function AbortProc(Prn: HDC; Error: Integer): BOOL; stdcall;
begin
  Inc(Aborted);
  Result := Error = 0;
end;

function GetMsgHook(nCode: Integer; wParam: WPARAM; lParam: LPARAM): LRESULT; stdcall;
begin
  Result := CallNextHookEx(Hook, nCode, wParam, lParam);
  if (nCode >= 0) and (PMsg(lParam)^.message >= $0401) then
  begin
    Inc(Hooked);
    HookedMessage := PMsg(lParam)^.message;
  end;
end;

const
  HookDelegate: TFNHookProc = GetMsgHook;

function BrowseCallback(Wnd: HWND; uMsg: UINT; lParam, lpData: LPARAM): Integer; stdcall;
begin
  Result := Integer(uMsg) + Integer(lParam) * 10 + Integer(lpData) * 100;
end;

{ A message posted to the thread and taken from its queue, which the thread's message hook sees. }
function Posted(Number: UINT): Boolean;
var
  Msg: TMsg;
begin
  Result := PostMessage(0, Number, 0, 0) and PeekMessage(Msg, 0, Number, Number, PM_REMOVE);
end;

{ Whether the bitmap has ink from the column From on. }
function Inked(DC: HDC; From: Integer): Boolean;
var
  X, Y: Integer;
begin
  Result := False;
  for Y := 0 to 15 do
    for X := From to 63 do
      if GetPixel(DC, X, Y) <> $FFFFFF then Result := True;
end;

procedure Clear(DC: HDC);
begin
  PatBlt(DC, 0, 0, 64, 16, WHITENESS);
end;

var
  DC: HDC;
  Bitmap: HBITMAP;
  R: TRect;
  S: string;
  A: AnsiString;
  Widths: array[0..2] of Integer;
  Info: TDocInfo;
  InfoA: TDocInfoA;
  InfoW: TDocInfoW;
  Doc: function(DC: HDC; const p2: TDocInfo): Integer; stdcall;
  DocA: function(DC: HDC; const p2: TDocInfoA): Integer; stdcall;
  DocW: function(DC: HDC; const p2: TDocInfoW): Integer; stdcall;
  Text: function(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; Str: PWideChar; Count: Longint;
    Dx: PInteger): BOOL; stdcall;
  TextA: function(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; Str: PAnsiChar; Count: Longint;
    Dx: PInteger): BOOL; stdcall;
  TextW: function(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; Str: PWideChar; Count: Longint;
    Dx: PInteger): BOOL; stdcall;
  TextOfString: function(DC: HDC; X, Y: Integer; Options: Longint; Rect: PRect; const Str: string; Count: Longint;
    Dx: PInteger): BOOL;
  TextInRect: function(DC: HDC; X, Y: Integer; Options: Longint; const Rect: TRect; const Str: string; Count: Longint;
    Dx: PInteger): BOOL;
  Abort: TFNAbortProc;
  Message: TMsg;
  Browse: TBrowseInfo;
  Callback: TFNBFFCallBack;
begin
  Doc := StartDoc;
  DocA := StartDocA;
  DocW := StartDocW;
  Text := ExtTextOut;
  TextA := ExtTextOutA;
  TextW := ExtTextOutW;
  TextOfString := ExtTextOut;
  TextInRect := ExtTextOut;
  Writeln(Assigned(Doc), ' ', Assigned(DocA), ' ', Assigned(DocW), ' ', Assigned(Text), ' ', Assigned(TextA), ' ',
    Assigned(TextW), ' ', Assigned(TextOfString), ' ', Assigned(TextInRect));
  Writeln(_STARTDOC, ' ', _EXTTEXTOUT, ' ', SizeOf(TDocInfo), ' ', SizeOf(TDocInfoA), ' ', SizeOf(TDocInfoW));

  DC := CreateCompatibleDC(0);
  Bitmap := CreateCompatibleBitmap(DC, 64, 16);
  SelectObject(DC, Bitmap);
  S := 'Ink';
  A := 'Ink';
  R.Left := 0;
  R.Top := 0;
  R.Right := 4;
  R.Bottom := 16;
  Widths[0] := 20;
  Widths[1] := 20;
  Widths[2] := 20;
  Clear(DC);
  Writeln(Inked(DC, 0));
  Writeln(ExtTextOut(DC, 0, 0, 0, nil, PChar(S), Length(S), nil), ' ', Inked(DC, 0), ' ', Inked(DC, 40));
  Clear(DC);
  Writeln(ExtTextOut(DC, 0, 0, 0, nil, S, Length(S), nil), ' ', Inked(DC, 0), ' ', Inked(DC, 4));
  Clear(DC);
  Writeln(ExtTextOut(DC, 0, 0, ETO_CLIPPED, R, S, Length(S), nil), ' ', Inked(DC, 0), ' ', Inked(DC, 4));
  Clear(DC);
  Writeln(ExtTextOut(DC, 0, 0, ETO_CLIPPED, @R, PChar(S), Length(S), nil), ' ', Inked(DC, 0), ' ', Inked(DC, 4));
  Clear(DC);
  Writeln(ExtTextOut(DC, 0, 0, 0, nil, S, Length(S), @Widths[0]), ' ', Inked(DC, 40));
  Clear(DC);
  Writeln(ExtTextOutW(DC, 0, 0, 0, nil, PWideChar(S), Length(S), nil), ' ', Inked(DC, 0));
  Clear(DC);
  Writeln(ExtTextOutW(DC, 0, 0, 0, nil, S, Length(S), nil), ' ', Inked(DC, 0));
  Clear(DC);
  Writeln(ExtTextOutW(DC, 0, 0, ETO_CLIPPED, R, S, Length(S), nil), ' ', Inked(DC, 0), ' ', Inked(DC, 4));
  Clear(DC);
  Writeln(ExtTextOutA(DC, 0, 0, 0, nil, PAnsiChar(A), Length(A), nil), ' ', Inked(DC, 0));
  Clear(DC);
  Writeln(ExtTextOutA(DC, 0, 0, 0, nil, A, Length(A), @Widths[0]), ' ', Inked(DC, 40));
  Clear(DC);
  Writeln(ExtTextOutA(DC, 0, 0, ETO_CLIPPED, R, A, Length(A), nil), ' ', Inked(DC, 0), ' ', Inked(DC, 4));
  Clear(DC);
  Writeln(Text(DC, 0, 0, 0, nil, PChar(S), Length(S), nil), ' ', TextOfString(DC, 0, 0, 0, nil, S, Length(S), nil), ' ',
    TextInRect(DC, 0, 0, ETO_CLIPPED, R, S, Length(S), nil), ' ', Inked(DC, 0));

  FillChar(Info, SizeOf(Info), 0);
  Info.cbSize := SizeOf(Info);
  Info.lpszDocName := 'Document';
  FillChar(InfoA, SizeOf(InfoA), 0);
  InfoA.cbSize := SizeOf(InfoA);
  InfoA.lpszDocName := 'Document';
  FillChar(InfoW, SizeOf(InfoW), 0);
  InfoW.cbSize := SizeOf(InfoW);
  InfoW.lpszDocName := 'Document';
  Writeln(StartDoc(DC, Info) <= 0, ' ', StartDocA(DC, InfoA) <= 0, ' ', StartDocW(DC, InfoW) <= 0, ' ',
    Doc(DC, Info) <= 0);

  Writeln(SetAbortProc(DC, AbortProc), ' ', SetAbortProc(DC, nil));
  Abort := AbortProc;
  Writeln(Abort(DC, 0), ' ', Abort(DC, 1), ' ', Aborted, ' ', @Abort = @AbortProc);
  DeleteDC(DC);
  DeleteObject(Bitmap);

  PeekMessage(Message, 0, 0, 0, PM_NOREMOVE);
  Hook := SetWindowsHookEx(WH_GETMESSAGE, GetMsgHook, 0, GetCurrentThreadId);
  Writeln(Hook <> 0, ' ', Posted($0401), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  Hook := SetWindowsHookEx(WH_GETMESSAGE, @GetMsgHook, 0, GetCurrentThreadId);
  Writeln(Hook <> 0, ' ', Posted($0402), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  Hook := SetWindowsHookEx(WH_GETMESSAGE, HookDelegate, 0, GetCurrentThreadId);
  Writeln(Hook <> 0, ' ', Posted($0403), ' ', Hooked, ' ', HookedMessage, ' ', UnhookWindowsHookEx(Hook));
  Writeln(Posted($0404), ' ', Hooked, ' ', HookedMessage, ' ', HookDelegate(-1, 0, 0), ' ', Hooked);

  FillChar(Browse, SizeOf(Browse), 0);
  Browse.lpfn := BrowseCallback;
  Writeln(SizeOf(TBrowseInfo), ' ', NativeUInt(@@Browse.lpfn) - NativeUInt(@Browse), ' ', Browse.lpfn(0, 1, 2, 3));
  Browse.lpfn := @BrowseCallback;
  Callback := Browse.lpfn;
  Writeln(Assigned(Browse.lpfn), ' ', @Browse.lpfn = @BrowseCallback, ' ', Callback(0, 4, 5, 6));
  Callback := @BrowseCallback;
  Browse.lpfn := nil;
  Writeln(Assigned(Browse.lpfn));
  Browse.lpfn := Callback;
  Writeln(Assigned(Browse.lpfn), ' ', Browse.lpfn(0, 7, 8, 9));
end.

(* Output:
TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE
10 512 40 40 40
FALSE
TRUE TRUE FALSE
TRUE TRUE TRUE
TRUE TRUE FALSE
TRUE TRUE FALSE
TRUE TRUE
TRUE TRUE
TRUE TRUE
TRUE TRUE FALSE
TRUE TRUE
TRUE TRUE
TRUE TRUE FALSE
TRUE TRUE TRUE TRUE
TRUE TRUE TRUE TRUE
-1 -1
TRUE FALSE 2 TRUE
TRUE TRUE 1 1025 TRUE
TRUE TRUE 2 1026 TRUE
TRUE TRUE 3 1027 TRUE
TRUE 3 1027 0 3
64 40 321
TRUE TRUE 654
FALSE
TRUE 987
*)
