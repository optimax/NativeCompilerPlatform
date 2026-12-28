{ What Delphi's Winapi.RichEdit declares and Microsoft's metadata does not: the record of its controls' WM_NOTIFY
  messages and Delphi's routine reading a control's text by EM_GETTEXTEX, written for Native Pascal with Delphi's names
  and layout (TO-DO-PAS "Compile VCL: The Windows Units of the Common Controls and the Shell"). }

type
  { A rich edit control's WM_NOTIFY message, as Winapi.Messages' TWMNotify with the notifications' records. }
  TWMNotifyRE = record
    Msg: Cardinal;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (ENProtected: PENProtected);
      2: (ENSaveClipBoard: PENSaveClipBoard);
      3: (ENLink: PENLink);
      4: (ReqSize: PReqSize;
          Result: LRESULT);
  end;

{ Sends Msg (EM_GETTEXTEX) with GetTextEx to a control and sets Text to the text it gives, of at most GetTextEx.cb bytes. }
function SendEMGetTextExMessage(Wnd: HWND; Msg: UINT; const GetTextEx: TGetTextEx; var Text: string): LRESULT;
