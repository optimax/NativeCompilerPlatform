{ What Delphi's Winapi.Messages declares and Microsoft's metadata does not: the window message as a window procedure of a
  method (System.Classes' TWndMethod) and a message method (TObject.Dispatch) take it, TMessage, and the records that
  read a message's parameters as its message's words, handles and pointers (TWMKey, TWMMouse, TWMPaint…), each 32 bytes
  as TMessage is, so that a message method's parameter is any of them; and the routines that send a string or a record
  as a message's LParam. Written for Native Pascal with Delphi's names and layouts (TO-DO-PAS "Compile VCL:
  Winapi.Messages for the VCL"): a field's name is Delphi's, so that a program names it unchanged; a variant part's
  labels are the arms' numbers, which no program reads. }

type
  { What fills a word to a pointer's width (2 bytes on Win32, 6 on Win64), and a 32-bit value (0 on Win32, 4 on Win64). }
  TWordFiller = record
  {$IFDEF CPU64BITS}
    Filler: array[1..6] of Byte;
  {$ELSE}
    Filler: array[1..2] of Byte;
  {$ENDIF}
  end;
  TDWordFiller = record
  {$IFDEF CPU64BITS}
    Filler: array[1..4] of Byte;
  {$ENDIF}
  end;

  { A window message: its number, its two parameters and the result its handler gives, or each of them as two words. }
  PMessage = ^TMessage;
  TMessage = record
    Msg: Cardinal;
    case Integer of
      0: (WParam: WPARAM; LParam: LPARAM; Result: LRESULT);
      1: (WParamLo, WParamHi: Word; WParamFiller: TDWordFiller;
          LParamLo, LParamHi: Word; LParamFiller: TDWordFiller;
          ResultLo, ResultHi: Word; ResultFiller: TDWordFiller);
  end;

  { The shapes several messages share. }
  TWMNoParams = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: array[0..3] of Word;
    UnusedFiller, UnusedFiller2: TDWordFiller;
    Result: LRESULT;
  end;
  TWMKey = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    CharCode, Unused: Word; CharCodeUnusedFiller: TDWordFiller;
    KeyData: Longint; KeyDataFiller: TDWordFiller;
    Result: LRESULT;
  end;
  TWMMouse = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Keys: Longint; KeysFiller: TDWordFiller;
    case Integer of
      0: (XPos, YPos: Smallint; XYPosFiller: TDWordFiller);
      1: (Pos: TSmallPoint; PosFiller: TDWordFiller; Result: LRESULT);
  end;
  TWMMouseWheel = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Keys, WheelDelta: SmallInt; KeysWhellFiller: TDWordFiller;
    case Integer of
      0: (XPos, YPos: Smallint; XYPosFiller: TDWordFiller);
      1: (Pos: TSmallPoint; PosFiller: TDWordFiller; Result: LRESULT);
  end;
  TWMScroll = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    ScrollCode, Pos: Smallint; ScrollCodePosFiller: TDWordFiller;
    ScrollBar: HWND;
    Result: LRESULT;
  end;
  TWMWindowPosMsg = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: Integer; UnusedFiller: TDWordFiller;
    WindowPos: PWindowPos;
    Result: LRESULT;
  end;
  TWMCharToItem = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Key, CaretPos: Word; keyCaretPosFiller: TDWordFiller;
    ListBox: HWND;
    Result: LRESULT;
  end;
  TWMCtlColor = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    ChildDC: HDC;
    ChildWnd: HWND;
    Result: LRESULT;
  end;
  TWMEraseBkgnd = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    DC: HDC;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMNCHitMessage = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    HitTest: Longint; HitTestFiller: TDWordFiller;
    XCursor, YCursor: Smallint; XYCursorFiller: TDWordFiller;
    Result: LRESULT;
  end;
  TWMPrint = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    DC: HDC;
    Flags: Cardinal; FlagsFiller: TDWordFiller;
    Result: LRESULT;
  end;

  { The messages of a shape above. }
  TWMCancelMode = TWMNoParams;
  TWMClose = TWMNoParams;
  TWMDestroy = TWMNoParams;
  TWMGetDlgCode = TWMNoParams;
  TWMGetTextLength = TWMNoParams;
  TWMNCDestroy = TWMNoParams;
  TWMQueryDragIcon = TWMNoParams;
  TWMSysColorChange = TWMNoParams;
  TWMChar = TWMKey;
  TWMKeyDown = TWMKey;
  TWMKeyUp = TWMKey;
  TWMSysChar = TWMKey;
  TWMSysKeyDown = TWMKey;
  TWMSysKeyUp = TWMKey;
  TWMLButtonDblClk = TWMMouse;
  TWMLButtonDown = TWMMouse;
  TWMLButtonUp = TWMMouse;
  TWMMButtonDblClk = TWMMouse;
  TWMMButtonDown = TWMMouse;
  TWMMButtonUp = TWMMouse;
  TWMRButtonDblClk = TWMMouse;
  TWMRButtonDown = TWMMouse;
  TWMRButtonUp = TWMMouse;
  TWMMouseMove = TWMMouse;
  TWMHScroll = TWMScroll;
  TWMVScroll = TWMScroll;
  TWMWindowPosChanged = TWMWindowPosMsg;
  TWMWindowPosChanging = TWMWindowPosMsg;
  TWMVKeyToItem = TWMCharToItem;
  TWMCtlColorBtn = TWMCtlColor;
  TWMCtlColorStatic = TWMCtlColor;
  TWMIconEraseBkgnd = TWMEraseBkgnd;
  TWMNCLButtonDown = TWMNCHitMessage;
  TWMNCLButtonUp = TWMNCHitMessage;
  TWMNCRButtonUp = TWMNCHitMessage;
  TWMPrintClient = TWMPrint;

  { The other messages, by name. }
  TWMActivate = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Active: Word; Minimized: WordBool; ActiveMinimizedFiller: TDWordFiller;
    ActiveWindow: HWND;
    Result: LRESULT;
  end;
  TWMActivateApp = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Active: BOOL; ActiveFiller: TDWordFiller;
    ThreadId: Longint; TheadIdFiller: TDWordFiller;
    Result: LRESULT;
  end;
  TWMCommand = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    ItemID, NotifyCode: Word; ItemIDNotifyCodeFiller: TDWordFiller;
    Ctl: HWND;
    Result: LRESULT;
  end;
  TWMCompareItem = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Ctl: HWND;
    CompareItemStruct: PCompareItemStruct;
    Result: LRESULT;
  end;
  TWMContextMenu = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    hWnd: HWND;
    case Integer of
      0: (XPos, YPos: Smallint; XYPosFiller: TDWordFiller);
      1: (Pos: TSmallPoint; PosFiller: TDWordFiller; Result: LRESULT);
  end;
  TWMCreate = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    CreateStruct: PCreateStruct;
    Result: LRESULT;
  end;
  TWMDeleteItem = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Ctl: HWND;
    DeleteItemStruct: PDeleteItemStruct;
    Result: LRESULT;
  end;
  TWMDpi = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    YDpi, XDpi: Word; WParamFiller: TDWordFiller;
    ScaledRect: PRect;
    Result: LRESULT;
  end;
  TWMDrawItem = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Ctl: HWND;
    DrawItemStruct: PDrawItemStruct;
    Result: LRESULT;
  end;
  TWMEnable = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Enabled: LongBool; EnabledFiller: TDWordFiller;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMEndSession = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    EndSession: LongBool; EndSessionFiller: TDWordFiller;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMGestureNotify = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    NotifyStruct: PGestureNotifyStruct;
    Result: LRESULT;
  end;
  TWMGetMinMaxInfo = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    MinMaxInfo: PMinMaxInfo;
    Result: LRESULT;
  end;
  TWMGetText = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    TextMax: WPARAM;
    Text: PChar;
    Result: LRESULT;
  end;
  TWMHelp = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    HelpInfo: PHelpInfo;
    Result: LRESULT;
  end;
  TWMInitDialog = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Focus: HWND;
    InitParam: LPARAM;
    Result: LRESULT;
  end;
  TWMInitMenuPopup = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    MenuPopup: HMENU;
    Pos: Smallint; SystemMenu: WordBool; PosSystemMenuFiller: TDWordFiller;
    Result: LRESULT;
  end;
  TWMKillFocus = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    FocusedWnd: HWND;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMMDIActivate = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    case Integer of
      0: (ChildWnd: HWND);
      1: (DeactiveWnd, ActiveWnd: HWND; Result: LRESULT);
  end;
  TWMMeasureItem = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    IDCtl: HWND;
    MeasureItemStruct: PMeasureItemStruct;
    Result: LRESULT;
  end;
  TWMMenuChar = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    User: Char; MenuFlag: Word; UserMenuFlagFiller: TDWordFiller;
    Menu: HMENU;
    Result: LRESULT;
  end;
  TWMMenuSelect = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    IDItem, MenuFlag: Word; IDItemMenuFlagFiller: TDWordFiller;
    Menu: HMENU;
    Result: LRESULT;
  end;
  TWMMouseActivate = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    TopLevel: HWND;
    HitTestCode, MouseMsg: Word; HitTestCodeMouseMsg: TDWordFiller;
    Result: LRESULT;
  end;
  TWMMove = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    case Integer of
      0: (XPos, YPos: Smallint; XYPosFiller: TDWordFiller);
      1: (Pos: TSmallPoint; PosFiller: TDWordFiller; Result: LRESULT);
  end;
  TWMNCActivate = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Active: BOOL; ActiveFiller: TDWordFiller;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMNCCalcSize = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    CalcValidRects: BOOL; CalcValidRectsFiller: TDWordFiller;
    CalcSize_Params: PNCCalcSizeParams;
    Result: LRESULT;
  end;
  TWMNCCreate = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    CreateStruct: PCreateStruct;
    Result: LRESULT;
  end;
  TWMNCHitTest = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    case Integer of
      0: (XPos, YPos: Smallint; XYPosFiller: TDWordFiller);
      1: (Pos: TSmallPoint; PosFiller: TDWordFiller; Result: LRESULT);
  end;
  TWMNCPaint = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    RGN: HRGN;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMNextDlgCtl = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    CtlFocus: WPARAM;
    Handle: WordBool; HandleFiller: TWordFiller;
    Result: LRESULT;
  end;
  TWMNotify = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    NMHdr: PNMHdr;
    Result: LRESULT;
  end;
  TWMNotifyFormat = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    From: HWND;
    Command: LPARAM;
    Result: LRESULT;
  end;
  TWMPaint = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    DC: HDC;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMParentNotify = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    case Integer of
      0: (Unused1, ChildID: Word; EventChildIDFiller: TDWordFiller; ChildWnd: HWND);
      1: (Unused2, Value: Word; EventValueFiller: TDWordFiller; XPos, YPos: Smallint; XYPosFiller: TDWordFiller);
      2: (Event, Value1: Word; EventValue1Filler: TDWordFiller; Value2: LPARAM; Result: LRESULT);
  end;
  TWMQueryEndSession = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Source: WPARAM;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMSetCursor = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    CursorWnd: HWND;
    HitTest: SmallInt; MouseMsg: Word; HitTestMouseMsgFiller: TDWordFiller;
    Result: LRESULT;
  end;
  TWMSetFocus = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    FocusedWnd: HWND;
    Unused: LPARAM;
    Result: LRESULT;
  end;
  TWMSetFont = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Font: HFONT;
    Redraw: WordBool; RedrawFiller: TWordFiller;
    Result: LRESULT;
  end;
  TWMSetIcon = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    BigIcon: LongBool; BigIconFiller: TDWordFiller;
    Icon: HICON;
    Result: LRESULT;
  end;
  TWMSetText = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    Text: PChar;
    Result: LRESULT;
  end;
  TWMSettingChange = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Flag: WPARAM;
    Section: PChar;
    Result: LRESULT;
  end;
  TWMShowWindow = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Show: BOOL; ShowFiller: TDWordFiller;
    Status: LPARAM;
    Result: LRESULT;
  end;
  TWMSize = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    SizeType: WPARAM;
    Width, Height: Word; WidthHeightFiller: TDWordFiller;
    Result: LRESULT;
  end;
  TWMSysCommand = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    CmdType: WPARAM;
    case Integer of
      0: (ActivateWnd: HWND);
      1: (Key: Word);
      2: (XPos, YPos: Smallint; XYPosFiller: TDWordFiller; Result: LRESULT);
  end;
  TWMTimer = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    TimerID: WPARAM;
    TimerProc: TFarProc;
    Result: LRESULT;
  end;
  TWMWinIniChange = record
    Msg: Cardinal; MsgFiller: TDWordFiller;
    Unused: WPARAM;
    Section: PChar;
    Result: LRESULT;
  end;

{ SendMessage with a string's characters, a record's address or two integers' addresses as its parameters. }
function SendTextMessage(Handle: HWND; Msg: UINT; WParam: WPARAM; LParam: UnicodeString): LRESULT;
function SendStructMessage(Handle: HWND; Msg: UINT; WParam: WPARAM; const LParam): LRESULT;
function SendGetStructMessage(Handle: HWND; Msg: UINT; WParam: WPARAM; var LParam; Unused: Boolean = False): LRESULT;
function SendGetIntMessage(Handle: HWND; Msg: UINT; var WParam: Integer; var LParam: Integer): LRESULT;
