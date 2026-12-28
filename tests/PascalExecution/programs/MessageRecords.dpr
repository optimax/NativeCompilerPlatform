program MessageRecords;

{ Winapi.Messages (TO-DO-PAS "Compile VCL: Winapi.Messages for the VCL"): each message record's size and its fields'
  offsets as Delphi lays them out, a TMessage's parameters as words, message methods that take the records, and
  the routines that send a string or a record. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, Winapi.Windows, Winapi.Messages;

type
  TReceiver = class
    Log: string;
    procedure WMKeyDown(var Message: TWMKeyDown); message WM_KEYDOWN;
    procedure WMLButtonDown(var Message: TWMLButtonDown); message WM_LBUTTONDOWN;
    procedure WMSize(var Message: TWMSize); message WM_SIZE;
    procedure WMCommand(var Message: TWMCommand); message WM_COMMAND;
    procedure DefaultHandler(var Message); override;
  end;

var
  VMessage: TMessage;
  VWMNoParams: TWMNoParams;
  VWMKey: TWMKey;
  VWMMouse: TWMMouse;
  VWMMouseWheel: TWMMouseWheel;
  VWMScroll: TWMScroll;
  VWMWindowPosMsg: TWMWindowPosMsg;
  VWMCharToItem: TWMCharToItem;
  VWMCtlColor: TWMCtlColor;
  VWMEraseBkgnd: TWMEraseBkgnd;
  VWMNCHitMessage: TWMNCHitMessage;
  VWMPrint: TWMPrint;
  VWMActivate: TWMActivate;
  VWMActivateApp: TWMActivateApp;
  VWMCommand: TWMCommand;
  VWMCompareItem: TWMCompareItem;
  VWMContextMenu: TWMContextMenu;
  VWMCreate: TWMCreate;
  VWMDeleteItem: TWMDeleteItem;
  VWMDpi: TWMDpi;
  VWMDrawItem: TWMDrawItem;
  VWMEnable: TWMEnable;
  VWMEndSession: TWMEndSession;
  VWMGestureNotify: TWMGestureNotify;
  VWMGetMinMaxInfo: TWMGetMinMaxInfo;
  VWMGetText: TWMGetText;
  VWMHelp: TWMHelp;
  VWMInitDialog: TWMInitDialog;
  VWMInitMenuPopup: TWMInitMenuPopup;
  VWMKillFocus: TWMKillFocus;
  VWMMDIActivate: TWMMDIActivate;
  VWMMeasureItem: TWMMeasureItem;
  VWMMenuChar: TWMMenuChar;
  VWMMenuSelect: TWMMenuSelect;
  VWMMouseActivate: TWMMouseActivate;
  VWMMove: TWMMove;
  VWMNCActivate: TWMNCActivate;
  VWMNCCalcSize: TWMNCCalcSize;
  VWMNCCreate: TWMNCCreate;
  VWMNCHitTest: TWMNCHitTest;
  VWMNCPaint: TWMNCPaint;
  VWMNextDlgCtl: TWMNextDlgCtl;
  VWMNotify: TWMNotify;
  VWMNotifyFormat: TWMNotifyFormat;
  VWMPaint: TWMPaint;
  VWMParentNotify: TWMParentNotify;
  VWMQueryEndSession: TWMQueryEndSession;
  VWMSetCursor: TWMSetCursor;
  VWMSetFocus: TWMSetFocus;
  VWMSetFont: TWMSetFont;
  VWMSetIcon: TWMSetIcon;
  VWMSetText: TWMSetText;
  VWMSettingChange: TWMSettingChange;
  VWMShowWindow: TWMShowWindow;
  VWMSize: TWMSize;
  VWMSysCommand: TWMSysCommand;
  VWMTimer: TWMTimer;
  VWMWinIniChange: TWMWinIniChange;
  M: TMessage;
  I, J: Integer;
  R: TReceiver;

function Off(P, Base: Pointer): NativeInt;
begin
  Result := NativeInt(P) - NativeInt(Base);
end;

procedure TReceiver.WMKeyDown(var Message: TWMKeyDown);
begin
  Log := Log + 'key ' + IntToStr(Message.CharCode) + ' ' + IntToStr(Message.KeyData) + '; ';
  Message.Result := 11;
end;

procedure TReceiver.WMLButtonDown(var Message: TWMLButtonDown);
begin
  Log := Log + 'button ' + IntToStr(Message.Keys) + ' ' + IntToStr(Message.XPos) + ',' + IntToStr(Message.YPos) + ' ' + IntToStr(Message.Pos.x) + '; ';
  Message.Result := 22;
end;

procedure TReceiver.WMSize(var Message: TWMSize);
begin
  Log := Log + 'size ' + IntToStr(Message.SizeType) + ' ' + IntToStr(Message.Width) + 'x' + IntToStr(Message.Height) + '; ';
  Message.Result := 33;
end;

procedure TReceiver.WMCommand(var Message: TWMCommand);
begin
  Log := Log + 'command ' + IntToStr(Message.ItemID) + ' ' + IntToStr(Message.NotifyCode) + ' ' + IntToStr(Message.Ctl) + '; ';
  Message.Result := 44;
end;

procedure TReceiver.DefaultHandler(var Message);
begin
  Log := Log + 'default ' + IntToStr(TMessage(Message).Msg) + '; ';
end;

procedure Send(Msg: Cardinal; WParam: WPARAM; LParam: LPARAM);
begin
  M.Msg := Msg;
  M.WParam := WParam;
  M.LParam := LParam;
  M.Result := 0;
  R.Dispatch(M);
  Writeln(R.Log, 'result ', M.Result);
  R.Log := '';
end;

begin
  Writeln('TMessage ', SizeOf(TMessage), ' Msg=' + IntToStr(Off(@VMessage.Msg, @VMessage)) + ' WParam=' + IntToStr(Off(@VMessage.WParam, @VMessage)) + ' LParam=' + IntToStr(Off(@VMessage.LParam, @VMessage)) + ' Result=' + IntToStr(Off(@VMessage.Result, @VMessage)) + ' WParamLo=' + IntToStr(Off(@VMessage.WParamLo, @VMessage)) + ' WParamHi=' + IntToStr(Off(@VMessage.WParamHi, @VMessage)) + ' LParamLo=' + IntToStr(Off(@VMessage.LParamLo, @VMessage)) + ' LParamHi=' + IntToStr(Off(@VMessage.LParamHi, @VMessage)) + ' ResultLo=' + IntToStr(Off(@VMessage.ResultLo, @VMessage)) + ' ResultHi=' + IntToStr(Off(@VMessage.ResultHi, @VMessage)));
  Writeln('TWMNoParams ', SizeOf(TWMNoParams), ' Msg=' + IntToStr(Off(@VWMNoParams.Msg, @VWMNoParams)) + ' Unused=' + IntToStr(Off(@VWMNoParams.Unused, @VWMNoParams)) + ' Result=' + IntToStr(Off(@VWMNoParams.Result, @VWMNoParams)));
  Writeln('TWMKey ', SizeOf(TWMKey), ' Msg=' + IntToStr(Off(@VWMKey.Msg, @VWMKey)) + ' CharCode=' + IntToStr(Off(@VWMKey.CharCode, @VWMKey)) + ' Unused=' + IntToStr(Off(@VWMKey.Unused, @VWMKey)) + ' KeyData=' + IntToStr(Off(@VWMKey.KeyData, @VWMKey)) + ' Result=' + IntToStr(Off(@VWMKey.Result, @VWMKey)));
  Writeln('TWMMouse ', SizeOf(TWMMouse), ' Msg=' + IntToStr(Off(@VWMMouse.Msg, @VWMMouse)) + ' Keys=' + IntToStr(Off(@VWMMouse.Keys, @VWMMouse)) + ' XPos=' + IntToStr(Off(@VWMMouse.XPos, @VWMMouse)) + ' YPos=' + IntToStr(Off(@VWMMouse.YPos, @VWMMouse)) + ' Pos=' + IntToStr(Off(@VWMMouse.Pos, @VWMMouse)) + ' Result=' + IntToStr(Off(@VWMMouse.Result, @VWMMouse)));
  Writeln('TWMMouseWheel ', SizeOf(TWMMouseWheel), ' Msg=' + IntToStr(Off(@VWMMouseWheel.Msg, @VWMMouseWheel)) + ' Keys=' + IntToStr(Off(@VWMMouseWheel.Keys, @VWMMouseWheel)) + ' WheelDelta=' + IntToStr(Off(@VWMMouseWheel.WheelDelta, @VWMMouseWheel)) + ' XPos=' + IntToStr(Off(@VWMMouseWheel.XPos, @VWMMouseWheel)) + ' YPos=' + IntToStr(Off(@VWMMouseWheel.YPos, @VWMMouseWheel)) + ' Pos=' + IntToStr(Off(@VWMMouseWheel.Pos, @VWMMouseWheel)) + ' Result=' + IntToStr(Off(@VWMMouseWheel.Result, @VWMMouseWheel)));
  Writeln('TWMScroll ', SizeOf(TWMScroll), ' Msg=' + IntToStr(Off(@VWMScroll.Msg, @VWMScroll)) + ' ScrollCode=' + IntToStr(Off(@VWMScroll.ScrollCode, @VWMScroll)) + ' Pos=' + IntToStr(Off(@VWMScroll.Pos, @VWMScroll)) + ' ScrollBar=' + IntToStr(Off(@VWMScroll.ScrollBar, @VWMScroll)) + ' Result=' + IntToStr(Off(@VWMScroll.Result, @VWMScroll)));
  Writeln('TWMWindowPosMsg ', SizeOf(TWMWindowPosMsg), ' Msg=' + IntToStr(Off(@VWMWindowPosMsg.Msg, @VWMWindowPosMsg)) + ' Unused=' + IntToStr(Off(@VWMWindowPosMsg.Unused, @VWMWindowPosMsg)) + ' WindowPos=' + IntToStr(Off(@VWMWindowPosMsg.WindowPos, @VWMWindowPosMsg)) + ' Result=' + IntToStr(Off(@VWMWindowPosMsg.Result, @VWMWindowPosMsg)));
  Writeln('TWMCharToItem ', SizeOf(TWMCharToItem), ' Msg=' + IntToStr(Off(@VWMCharToItem.Msg, @VWMCharToItem)) + ' Key=' + IntToStr(Off(@VWMCharToItem.Key, @VWMCharToItem)) + ' CaretPos=' + IntToStr(Off(@VWMCharToItem.CaretPos, @VWMCharToItem)) + ' ListBox=' + IntToStr(Off(@VWMCharToItem.ListBox, @VWMCharToItem)) + ' Result=' + IntToStr(Off(@VWMCharToItem.Result, @VWMCharToItem)));
  Writeln('TWMCtlColor ', SizeOf(TWMCtlColor), ' Msg=' + IntToStr(Off(@VWMCtlColor.Msg, @VWMCtlColor)) + ' ChildDC=' + IntToStr(Off(@VWMCtlColor.ChildDC, @VWMCtlColor)) + ' ChildWnd=' + IntToStr(Off(@VWMCtlColor.ChildWnd, @VWMCtlColor)) + ' Result=' + IntToStr(Off(@VWMCtlColor.Result, @VWMCtlColor)));
  Writeln('TWMEraseBkgnd ', SizeOf(TWMEraseBkgnd), ' Msg=' + IntToStr(Off(@VWMEraseBkgnd.Msg, @VWMEraseBkgnd)) + ' DC=' + IntToStr(Off(@VWMEraseBkgnd.DC, @VWMEraseBkgnd)) + ' Unused=' + IntToStr(Off(@VWMEraseBkgnd.Unused, @VWMEraseBkgnd)) + ' Result=' + IntToStr(Off(@VWMEraseBkgnd.Result, @VWMEraseBkgnd)));
  Writeln('TWMNCHitMessage ', SizeOf(TWMNCHitMessage), ' Msg=' + IntToStr(Off(@VWMNCHitMessage.Msg, @VWMNCHitMessage)) + ' HitTest=' + IntToStr(Off(@VWMNCHitMessage.HitTest, @VWMNCHitMessage)) + ' XCursor=' + IntToStr(Off(@VWMNCHitMessage.XCursor, @VWMNCHitMessage)) + ' YCursor=' + IntToStr(Off(@VWMNCHitMessage.YCursor, @VWMNCHitMessage)) + ' Result=' + IntToStr(Off(@VWMNCHitMessage.Result, @VWMNCHitMessage)));
  Writeln('TWMPrint ', SizeOf(TWMPrint), ' Msg=' + IntToStr(Off(@VWMPrint.Msg, @VWMPrint)) + ' DC=' + IntToStr(Off(@VWMPrint.DC, @VWMPrint)) + ' Flags=' + IntToStr(Off(@VWMPrint.Flags, @VWMPrint)) + ' Result=' + IntToStr(Off(@VWMPrint.Result, @VWMPrint)));
  Writeln('TWMActivate ', SizeOf(TWMActivate), ' Msg=' + IntToStr(Off(@VWMActivate.Msg, @VWMActivate)) + ' Active=' + IntToStr(Off(@VWMActivate.Active, @VWMActivate)) + ' Minimized=' + IntToStr(Off(@VWMActivate.Minimized, @VWMActivate)) + ' ActiveWindow=' + IntToStr(Off(@VWMActivate.ActiveWindow, @VWMActivate)) + ' Result=' + IntToStr(Off(@VWMActivate.Result, @VWMActivate)));
  Writeln('TWMActivateApp ', SizeOf(TWMActivateApp), ' Msg=' + IntToStr(Off(@VWMActivateApp.Msg, @VWMActivateApp)) + ' Active=' + IntToStr(Off(@VWMActivateApp.Active, @VWMActivateApp)) + ' ThreadId=' + IntToStr(Off(@VWMActivateApp.ThreadId, @VWMActivateApp)) + ' Result=' + IntToStr(Off(@VWMActivateApp.Result, @VWMActivateApp)));
  Writeln('TWMCommand ', SizeOf(TWMCommand), ' Msg=' + IntToStr(Off(@VWMCommand.Msg, @VWMCommand)) + ' ItemID=' + IntToStr(Off(@VWMCommand.ItemID, @VWMCommand)) + ' NotifyCode=' + IntToStr(Off(@VWMCommand.NotifyCode, @VWMCommand)) + ' Ctl=' + IntToStr(Off(@VWMCommand.Ctl, @VWMCommand)) + ' Result=' + IntToStr(Off(@VWMCommand.Result, @VWMCommand)));
  Writeln('TWMCompareItem ', SizeOf(TWMCompareItem), ' Msg=' + IntToStr(Off(@VWMCompareItem.Msg, @VWMCompareItem)) + ' Ctl=' + IntToStr(Off(@VWMCompareItem.Ctl, @VWMCompareItem)) + ' CompareItemStruct=' + IntToStr(Off(@VWMCompareItem.CompareItemStruct, @VWMCompareItem)) + ' Result=' + IntToStr(Off(@VWMCompareItem.Result, @VWMCompareItem)));
  Writeln('TWMContextMenu ', SizeOf(TWMContextMenu), ' Msg=' + IntToStr(Off(@VWMContextMenu.Msg, @VWMContextMenu)) + ' hWnd=' + IntToStr(Off(@VWMContextMenu.hWnd, @VWMContextMenu)) + ' XPos=' + IntToStr(Off(@VWMContextMenu.XPos, @VWMContextMenu)) + ' YPos=' + IntToStr(Off(@VWMContextMenu.YPos, @VWMContextMenu)) + ' Pos=' + IntToStr(Off(@VWMContextMenu.Pos, @VWMContextMenu)) + ' Result=' + IntToStr(Off(@VWMContextMenu.Result, @VWMContextMenu)));
  Writeln('TWMCreate ', SizeOf(TWMCreate), ' Msg=' + IntToStr(Off(@VWMCreate.Msg, @VWMCreate)) + ' Unused=' + IntToStr(Off(@VWMCreate.Unused, @VWMCreate)) + ' CreateStruct=' + IntToStr(Off(@VWMCreate.CreateStruct, @VWMCreate)) + ' Result=' + IntToStr(Off(@VWMCreate.Result, @VWMCreate)));
  Writeln('TWMDeleteItem ', SizeOf(TWMDeleteItem), ' Msg=' + IntToStr(Off(@VWMDeleteItem.Msg, @VWMDeleteItem)) + ' Ctl=' + IntToStr(Off(@VWMDeleteItem.Ctl, @VWMDeleteItem)) + ' DeleteItemStruct=' + IntToStr(Off(@VWMDeleteItem.DeleteItemStruct, @VWMDeleteItem)) + ' Result=' + IntToStr(Off(@VWMDeleteItem.Result, @VWMDeleteItem)));
  Writeln('TWMDpi ', SizeOf(TWMDpi), ' Msg=' + IntToStr(Off(@VWMDpi.Msg, @VWMDpi)) + ' YDpi=' + IntToStr(Off(@VWMDpi.YDpi, @VWMDpi)) + ' XDpi=' + IntToStr(Off(@VWMDpi.XDpi, @VWMDpi)) + ' ScaledRect=' + IntToStr(Off(@VWMDpi.ScaledRect, @VWMDpi)) + ' Result=' + IntToStr(Off(@VWMDpi.Result, @VWMDpi)));
  Writeln('TWMDrawItem ', SizeOf(TWMDrawItem), ' Msg=' + IntToStr(Off(@VWMDrawItem.Msg, @VWMDrawItem)) + ' Ctl=' + IntToStr(Off(@VWMDrawItem.Ctl, @VWMDrawItem)) + ' DrawItemStruct=' + IntToStr(Off(@VWMDrawItem.DrawItemStruct, @VWMDrawItem)) + ' Result=' + IntToStr(Off(@VWMDrawItem.Result, @VWMDrawItem)));
  Writeln('TWMEnable ', SizeOf(TWMEnable), ' Msg=' + IntToStr(Off(@VWMEnable.Msg, @VWMEnable)) + ' Enabled=' + IntToStr(Off(@VWMEnable.Enabled, @VWMEnable)) + ' Unused=' + IntToStr(Off(@VWMEnable.Unused, @VWMEnable)) + ' Result=' + IntToStr(Off(@VWMEnable.Result, @VWMEnable)));
  Writeln('TWMEndSession ', SizeOf(TWMEndSession), ' Msg=' + IntToStr(Off(@VWMEndSession.Msg, @VWMEndSession)) + ' EndSession=' + IntToStr(Off(@VWMEndSession.EndSession, @VWMEndSession)) + ' Unused=' + IntToStr(Off(@VWMEndSession.Unused, @VWMEndSession)) + ' Result=' + IntToStr(Off(@VWMEndSession.Result, @VWMEndSession)));
  Writeln('TWMGestureNotify ', SizeOf(TWMGestureNotify), ' Msg=' + IntToStr(Off(@VWMGestureNotify.Msg, @VWMGestureNotify)) + ' Unused=' + IntToStr(Off(@VWMGestureNotify.Unused, @VWMGestureNotify)) + ' NotifyStruct=' + IntToStr(Off(@VWMGestureNotify.NotifyStruct, @VWMGestureNotify)) + ' Result=' + IntToStr(Off(@VWMGestureNotify.Result, @VWMGestureNotify)));
  Writeln('TWMGetMinMaxInfo ', SizeOf(TWMGetMinMaxInfo), ' Msg=' + IntToStr(Off(@VWMGetMinMaxInfo.Msg, @VWMGetMinMaxInfo)) + ' Unused=' + IntToStr(Off(@VWMGetMinMaxInfo.Unused, @VWMGetMinMaxInfo)) + ' MinMaxInfo=' + IntToStr(Off(@VWMGetMinMaxInfo.MinMaxInfo, @VWMGetMinMaxInfo)) + ' Result=' + IntToStr(Off(@VWMGetMinMaxInfo.Result, @VWMGetMinMaxInfo)));
  Writeln('TWMGetText ', SizeOf(TWMGetText), ' Msg=' + IntToStr(Off(@VWMGetText.Msg, @VWMGetText)) + ' TextMax=' + IntToStr(Off(@VWMGetText.TextMax, @VWMGetText)) + ' Text=' + IntToStr(Off(@VWMGetText.Text, @VWMGetText)) + ' Result=' + IntToStr(Off(@VWMGetText.Result, @VWMGetText)));
  Writeln('TWMHelp ', SizeOf(TWMHelp), ' Msg=' + IntToStr(Off(@VWMHelp.Msg, @VWMHelp)) + ' Unused=' + IntToStr(Off(@VWMHelp.Unused, @VWMHelp)) + ' HelpInfo=' + IntToStr(Off(@VWMHelp.HelpInfo, @VWMHelp)) + ' Result=' + IntToStr(Off(@VWMHelp.Result, @VWMHelp)));
  Writeln('TWMInitDialog ', SizeOf(TWMInitDialog), ' Msg=' + IntToStr(Off(@VWMInitDialog.Msg, @VWMInitDialog)) + ' Focus=' + IntToStr(Off(@VWMInitDialog.Focus, @VWMInitDialog)) + ' InitParam=' + IntToStr(Off(@VWMInitDialog.InitParam, @VWMInitDialog)) + ' Result=' + IntToStr(Off(@VWMInitDialog.Result, @VWMInitDialog)));
  Writeln('TWMInitMenuPopup ', SizeOf(TWMInitMenuPopup), ' Msg=' + IntToStr(Off(@VWMInitMenuPopup.Msg, @VWMInitMenuPopup)) + ' MenuPopup=' + IntToStr(Off(@VWMInitMenuPopup.MenuPopup, @VWMInitMenuPopup)) + ' Pos=' + IntToStr(Off(@VWMInitMenuPopup.Pos, @VWMInitMenuPopup)) + ' SystemMenu=' + IntToStr(Off(@VWMInitMenuPopup.SystemMenu, @VWMInitMenuPopup)) + ' Result=' + IntToStr(Off(@VWMInitMenuPopup.Result, @VWMInitMenuPopup)));
  Writeln('TWMKillFocus ', SizeOf(TWMKillFocus), ' Msg=' + IntToStr(Off(@VWMKillFocus.Msg, @VWMKillFocus)) + ' FocusedWnd=' + IntToStr(Off(@VWMKillFocus.FocusedWnd, @VWMKillFocus)) + ' Unused=' + IntToStr(Off(@VWMKillFocus.Unused, @VWMKillFocus)) + ' Result=' + IntToStr(Off(@VWMKillFocus.Result, @VWMKillFocus)));
  Writeln('TWMMDIActivate ', SizeOf(TWMMDIActivate), ' Msg=' + IntToStr(Off(@VWMMDIActivate.Msg, @VWMMDIActivate)) + ' ChildWnd=' + IntToStr(Off(@VWMMDIActivate.ChildWnd, @VWMMDIActivate)) + ' DeactiveWnd=' + IntToStr(Off(@VWMMDIActivate.DeactiveWnd, @VWMMDIActivate)) + ' ActiveWnd=' + IntToStr(Off(@VWMMDIActivate.ActiveWnd, @VWMMDIActivate)) + ' Result=' + IntToStr(Off(@VWMMDIActivate.Result, @VWMMDIActivate)));
  Writeln('TWMMeasureItem ', SizeOf(TWMMeasureItem), ' Msg=' + IntToStr(Off(@VWMMeasureItem.Msg, @VWMMeasureItem)) + ' IDCtl=' + IntToStr(Off(@VWMMeasureItem.IDCtl, @VWMMeasureItem)) + ' MeasureItemStruct=' + IntToStr(Off(@VWMMeasureItem.MeasureItemStruct, @VWMMeasureItem)) + ' Result=' + IntToStr(Off(@VWMMeasureItem.Result, @VWMMeasureItem)));
  Writeln('TWMMenuChar ', SizeOf(TWMMenuChar), ' Msg=' + IntToStr(Off(@VWMMenuChar.Msg, @VWMMenuChar)) + ' User=' + IntToStr(Off(@VWMMenuChar.User, @VWMMenuChar)) + ' MenuFlag=' + IntToStr(Off(@VWMMenuChar.MenuFlag, @VWMMenuChar)) + ' Menu=' + IntToStr(Off(@VWMMenuChar.Menu, @VWMMenuChar)) + ' Result=' + IntToStr(Off(@VWMMenuChar.Result, @VWMMenuChar)));
  Writeln('TWMMenuSelect ', SizeOf(TWMMenuSelect), ' Msg=' + IntToStr(Off(@VWMMenuSelect.Msg, @VWMMenuSelect)) + ' IDItem=' + IntToStr(Off(@VWMMenuSelect.IDItem, @VWMMenuSelect)) + ' MenuFlag=' + IntToStr(Off(@VWMMenuSelect.MenuFlag, @VWMMenuSelect)) + ' Menu=' + IntToStr(Off(@VWMMenuSelect.Menu, @VWMMenuSelect)) + ' Result=' + IntToStr(Off(@VWMMenuSelect.Result, @VWMMenuSelect)));
  Writeln('TWMMouseActivate ', SizeOf(TWMMouseActivate), ' Msg=' + IntToStr(Off(@VWMMouseActivate.Msg, @VWMMouseActivate)) + ' TopLevel=' + IntToStr(Off(@VWMMouseActivate.TopLevel, @VWMMouseActivate)) + ' HitTestCode=' + IntToStr(Off(@VWMMouseActivate.HitTestCode, @VWMMouseActivate)) + ' MouseMsg=' + IntToStr(Off(@VWMMouseActivate.MouseMsg, @VWMMouseActivate)) + ' HitTestCodeMouseMsg=' + IntToStr(Off(@VWMMouseActivate.HitTestCodeMouseMsg, @VWMMouseActivate)) + ' Result=' + IntToStr(Off(@VWMMouseActivate.Result, @VWMMouseActivate)));
  Writeln('TWMMove ', SizeOf(TWMMove), ' Msg=' + IntToStr(Off(@VWMMove.Msg, @VWMMove)) + ' Unused=' + IntToStr(Off(@VWMMove.Unused, @VWMMove)) + ' XPos=' + IntToStr(Off(@VWMMove.XPos, @VWMMove)) + ' YPos=' + IntToStr(Off(@VWMMove.YPos, @VWMMove)) + ' Pos=' + IntToStr(Off(@VWMMove.Pos, @VWMMove)) + ' Result=' + IntToStr(Off(@VWMMove.Result, @VWMMove)));
  Writeln('TWMNCActivate ', SizeOf(TWMNCActivate), ' Msg=' + IntToStr(Off(@VWMNCActivate.Msg, @VWMNCActivate)) + ' Active=' + IntToStr(Off(@VWMNCActivate.Active, @VWMNCActivate)) + ' Unused=' + IntToStr(Off(@VWMNCActivate.Unused, @VWMNCActivate)) + ' Result=' + IntToStr(Off(@VWMNCActivate.Result, @VWMNCActivate)));
  Writeln('TWMNCCalcSize ', SizeOf(TWMNCCalcSize), ' Msg=' + IntToStr(Off(@VWMNCCalcSize.Msg, @VWMNCCalcSize)) + ' CalcValidRects=' + IntToStr(Off(@VWMNCCalcSize.CalcValidRects, @VWMNCCalcSize)) + ' CalcSize_Params=' + IntToStr(Off(@VWMNCCalcSize.CalcSize_Params, @VWMNCCalcSize)) + ' Result=' + IntToStr(Off(@VWMNCCalcSize.Result, @VWMNCCalcSize)));
  Writeln('TWMNCCreate ', SizeOf(TWMNCCreate), ' Msg=' + IntToStr(Off(@VWMNCCreate.Msg, @VWMNCCreate)) + ' Unused=' + IntToStr(Off(@VWMNCCreate.Unused, @VWMNCCreate)) + ' CreateStruct=' + IntToStr(Off(@VWMNCCreate.CreateStruct, @VWMNCCreate)) + ' Result=' + IntToStr(Off(@VWMNCCreate.Result, @VWMNCCreate)));
  Writeln('TWMNCHitTest ', SizeOf(TWMNCHitTest), ' Msg=' + IntToStr(Off(@VWMNCHitTest.Msg, @VWMNCHitTest)) + ' Unused=' + IntToStr(Off(@VWMNCHitTest.Unused, @VWMNCHitTest)) + ' XPos=' + IntToStr(Off(@VWMNCHitTest.XPos, @VWMNCHitTest)) + ' YPos=' + IntToStr(Off(@VWMNCHitTest.YPos, @VWMNCHitTest)) + ' Pos=' + IntToStr(Off(@VWMNCHitTest.Pos, @VWMNCHitTest)) + ' Result=' + IntToStr(Off(@VWMNCHitTest.Result, @VWMNCHitTest)));
  Writeln('TWMNCPaint ', SizeOf(TWMNCPaint), ' Msg=' + IntToStr(Off(@VWMNCPaint.Msg, @VWMNCPaint)) + ' RGN=' + IntToStr(Off(@VWMNCPaint.RGN, @VWMNCPaint)) + ' Unused=' + IntToStr(Off(@VWMNCPaint.Unused, @VWMNCPaint)) + ' Result=' + IntToStr(Off(@VWMNCPaint.Result, @VWMNCPaint)));
  Writeln('TWMNextDlgCtl ', SizeOf(TWMNextDlgCtl), ' Msg=' + IntToStr(Off(@VWMNextDlgCtl.Msg, @VWMNextDlgCtl)) + ' CtlFocus=' + IntToStr(Off(@VWMNextDlgCtl.CtlFocus, @VWMNextDlgCtl)) + ' Handle=' + IntToStr(Off(@VWMNextDlgCtl.Handle, @VWMNextDlgCtl)) + ' Result=' + IntToStr(Off(@VWMNextDlgCtl.Result, @VWMNextDlgCtl)));
  Writeln('TWMNotify ', SizeOf(TWMNotify), ' Msg=' + IntToStr(Off(@VWMNotify.Msg, @VWMNotify)) + ' IDCtrl=' + IntToStr(Off(@VWMNotify.IDCtrl, @VWMNotify)) + ' NMHdr=' + IntToStr(Off(@VWMNotify.NMHdr, @VWMNotify)) + ' Result=' + IntToStr(Off(@VWMNotify.Result, @VWMNotify)));
  Writeln('TWMNotifyFormat ', SizeOf(TWMNotifyFormat), ' Msg=' + IntToStr(Off(@VWMNotifyFormat.Msg, @VWMNotifyFormat)) + ' From=' + IntToStr(Off(@VWMNotifyFormat.From, @VWMNotifyFormat)) + ' Command=' + IntToStr(Off(@VWMNotifyFormat.Command, @VWMNotifyFormat)) + ' Result=' + IntToStr(Off(@VWMNotifyFormat.Result, @VWMNotifyFormat)));
  Writeln('TWMPaint ', SizeOf(TWMPaint), ' Msg=' + IntToStr(Off(@VWMPaint.Msg, @VWMPaint)) + ' DC=' + IntToStr(Off(@VWMPaint.DC, @VWMPaint)) + ' Unused=' + IntToStr(Off(@VWMPaint.Unused, @VWMPaint)) + ' Result=' + IntToStr(Off(@VWMPaint.Result, @VWMPaint)));
  Writeln('TWMParentNotify ', SizeOf(TWMParentNotify), ' Msg=' + IntToStr(Off(@VWMParentNotify.Msg, @VWMParentNotify)) + ' Unused1=' + IntToStr(Off(@VWMParentNotify.Unused1, @VWMParentNotify)) + ' ChildID=' + IntToStr(Off(@VWMParentNotify.ChildID, @VWMParentNotify)) + ' ChildWnd=' + IntToStr(Off(@VWMParentNotify.ChildWnd, @VWMParentNotify)) + ' Unused2=' + IntToStr(Off(@VWMParentNotify.Unused2, @VWMParentNotify)) + ' Value=' + IntToStr(Off(@VWMParentNotify.Value, @VWMParentNotify)) + ' XPos=' + IntToStr(Off(@VWMParentNotify.XPos, @VWMParentNotify)) + ' YPos=' + IntToStr(Off(@VWMParentNotify.YPos, @VWMParentNotify)) + ' Event=' + IntToStr(Off(@VWMParentNotify.Event, @VWMParentNotify)) + ' Value1=' + IntToStr(Off(@VWMParentNotify.Value1, @VWMParentNotify)) + ' Value2=' + IntToStr(Off(@VWMParentNotify.Value2, @VWMParentNotify)) + ' Result=' + IntToStr(Off(@VWMParentNotify.Result, @VWMParentNotify)));
  Writeln('TWMQueryEndSession ', SizeOf(TWMQueryEndSession), ' Msg=' + IntToStr(Off(@VWMQueryEndSession.Msg, @VWMQueryEndSession)) + ' Source=' + IntToStr(Off(@VWMQueryEndSession.Source, @VWMQueryEndSession)) + ' Unused=' + IntToStr(Off(@VWMQueryEndSession.Unused, @VWMQueryEndSession)) + ' Result=' + IntToStr(Off(@VWMQueryEndSession.Result, @VWMQueryEndSession)));
  Writeln('TWMSetCursor ', SizeOf(TWMSetCursor), ' Msg=' + IntToStr(Off(@VWMSetCursor.Msg, @VWMSetCursor)) + ' CursorWnd=' + IntToStr(Off(@VWMSetCursor.CursorWnd, @VWMSetCursor)) + ' HitTest=' + IntToStr(Off(@VWMSetCursor.HitTest, @VWMSetCursor)) + ' MouseMsg=' + IntToStr(Off(@VWMSetCursor.MouseMsg, @VWMSetCursor)) + ' Result=' + IntToStr(Off(@VWMSetCursor.Result, @VWMSetCursor)));
  Writeln('TWMSetFocus ', SizeOf(TWMSetFocus), ' Msg=' + IntToStr(Off(@VWMSetFocus.Msg, @VWMSetFocus)) + ' FocusedWnd=' + IntToStr(Off(@VWMSetFocus.FocusedWnd, @VWMSetFocus)) + ' Unused=' + IntToStr(Off(@VWMSetFocus.Unused, @VWMSetFocus)) + ' Result=' + IntToStr(Off(@VWMSetFocus.Result, @VWMSetFocus)));
  Writeln('TWMSetFont ', SizeOf(TWMSetFont), ' Msg=' + IntToStr(Off(@VWMSetFont.Msg, @VWMSetFont)) + ' Font=' + IntToStr(Off(@VWMSetFont.Font, @VWMSetFont)) + ' Redraw=' + IntToStr(Off(@VWMSetFont.Redraw, @VWMSetFont)) + ' Result=' + IntToStr(Off(@VWMSetFont.Result, @VWMSetFont)));
  Writeln('TWMSetIcon ', SizeOf(TWMSetIcon), ' Msg=' + IntToStr(Off(@VWMSetIcon.Msg, @VWMSetIcon)) + ' BigIcon=' + IntToStr(Off(@VWMSetIcon.BigIcon, @VWMSetIcon)) + ' Icon=' + IntToStr(Off(@VWMSetIcon.Icon, @VWMSetIcon)) + ' Result=' + IntToStr(Off(@VWMSetIcon.Result, @VWMSetIcon)));
  Writeln('TWMSetText ', SizeOf(TWMSetText), ' Msg=' + IntToStr(Off(@VWMSetText.Msg, @VWMSetText)) + ' Unused=' + IntToStr(Off(@VWMSetText.Unused, @VWMSetText)) + ' Text=' + IntToStr(Off(@VWMSetText.Text, @VWMSetText)) + ' Result=' + IntToStr(Off(@VWMSetText.Result, @VWMSetText)));
  Writeln('TWMSettingChange ', SizeOf(TWMSettingChange), ' Msg=' + IntToStr(Off(@VWMSettingChange.Msg, @VWMSettingChange)) + ' Flag=' + IntToStr(Off(@VWMSettingChange.Flag, @VWMSettingChange)) + ' Section=' + IntToStr(Off(@VWMSettingChange.Section, @VWMSettingChange)) + ' Result=' + IntToStr(Off(@VWMSettingChange.Result, @VWMSettingChange)));
  Writeln('TWMShowWindow ', SizeOf(TWMShowWindow), ' Msg=' + IntToStr(Off(@VWMShowWindow.Msg, @VWMShowWindow)) + ' Show=' + IntToStr(Off(@VWMShowWindow.Show, @VWMShowWindow)) + ' Status=' + IntToStr(Off(@VWMShowWindow.Status, @VWMShowWindow)) + ' Result=' + IntToStr(Off(@VWMShowWindow.Result, @VWMShowWindow)));
  Writeln('TWMSize ', SizeOf(TWMSize), ' Msg=' + IntToStr(Off(@VWMSize.Msg, @VWMSize)) + ' SizeType=' + IntToStr(Off(@VWMSize.SizeType, @VWMSize)) + ' Width=' + IntToStr(Off(@VWMSize.Width, @VWMSize)) + ' Height=' + IntToStr(Off(@VWMSize.Height, @VWMSize)) + ' Result=' + IntToStr(Off(@VWMSize.Result, @VWMSize)));
  Writeln('TWMSysCommand ', SizeOf(TWMSysCommand), ' Msg=' + IntToStr(Off(@VWMSysCommand.Msg, @VWMSysCommand)) + ' CmdType=' + IntToStr(Off(@VWMSysCommand.CmdType, @VWMSysCommand)) + ' ActivateWnd=' + IntToStr(Off(@VWMSysCommand.ActivateWnd, @VWMSysCommand)) + ' Key=' + IntToStr(Off(@VWMSysCommand.Key, @VWMSysCommand)) + ' XPos=' + IntToStr(Off(@VWMSysCommand.XPos, @VWMSysCommand)) + ' YPos=' + IntToStr(Off(@VWMSysCommand.YPos, @VWMSysCommand)) + ' Result=' + IntToStr(Off(@VWMSysCommand.Result, @VWMSysCommand)));
  Writeln('TWMTimer ', SizeOf(TWMTimer), ' Msg=' + IntToStr(Off(@VWMTimer.Msg, @VWMTimer)) + ' TimerID=' + IntToStr(Off(@VWMTimer.TimerID, @VWMTimer)) + ' TimerProc=' + IntToStr(Off(@VWMTimer.TimerProc, @VWMTimer)) + ' Result=' + IntToStr(Off(@VWMTimer.Result, @VWMTimer)));
  Writeln('TWMWinIniChange ', SizeOf(TWMWinIniChange), ' Msg=' + IntToStr(Off(@VWMWinIniChange.Msg, @VWMWinIniChange)) + ' Unused=' + IntToStr(Off(@VWMWinIniChange.Unused, @VWMWinIniChange)) + ' Section=' + IntToStr(Off(@VWMWinIniChange.Section, @VWMWinIniChange)) + ' Result=' + IntToStr(Off(@VWMWinIniChange.Result, @VWMWinIniChange)));
  Writeln('TWMCancelMode ', SizeOf(TWMCancelMode) = SizeOf(TWMNoParams));
  Writeln('TWMClose ', SizeOf(TWMClose) = SizeOf(TWMNoParams));
  Writeln('TWMDestroy ', SizeOf(TWMDestroy) = SizeOf(TWMNoParams));
  Writeln('TWMGetDlgCode ', SizeOf(TWMGetDlgCode) = SizeOf(TWMNoParams));
  Writeln('TWMGetTextLength ', SizeOf(TWMGetTextLength) = SizeOf(TWMNoParams));
  Writeln('TWMNCDestroy ', SizeOf(TWMNCDestroy) = SizeOf(TWMNoParams));
  Writeln('TWMQueryDragIcon ', SizeOf(TWMQueryDragIcon) = SizeOf(TWMNoParams));
  Writeln('TWMSysColorChange ', SizeOf(TWMSysColorChange) = SizeOf(TWMNoParams));
  Writeln('TWMChar ', SizeOf(TWMChar) = SizeOf(TWMKey));
  Writeln('TWMKeyDown ', SizeOf(TWMKeyDown) = SizeOf(TWMKey));
  Writeln('TWMKeyUp ', SizeOf(TWMKeyUp) = SizeOf(TWMKey));
  Writeln('TWMSysChar ', SizeOf(TWMSysChar) = SizeOf(TWMKey));
  Writeln('TWMSysKeyDown ', SizeOf(TWMSysKeyDown) = SizeOf(TWMKey));
  Writeln('TWMSysKeyUp ', SizeOf(TWMSysKeyUp) = SizeOf(TWMKey));
  Writeln('TWMLButtonDblClk ', SizeOf(TWMLButtonDblClk) = SizeOf(TWMMouse));
  Writeln('TWMLButtonDown ', SizeOf(TWMLButtonDown) = SizeOf(TWMMouse));
  Writeln('TWMLButtonUp ', SizeOf(TWMLButtonUp) = SizeOf(TWMMouse));
  Writeln('TWMMButtonDblClk ', SizeOf(TWMMButtonDblClk) = SizeOf(TWMMouse));
  Writeln('TWMMButtonDown ', SizeOf(TWMMButtonDown) = SizeOf(TWMMouse));
  Writeln('TWMMButtonUp ', SizeOf(TWMMButtonUp) = SizeOf(TWMMouse));
  Writeln('TWMRButtonDblClk ', SizeOf(TWMRButtonDblClk) = SizeOf(TWMMouse));
  Writeln('TWMRButtonDown ', SizeOf(TWMRButtonDown) = SizeOf(TWMMouse));
  Writeln('TWMRButtonUp ', SizeOf(TWMRButtonUp) = SizeOf(TWMMouse));
  Writeln('TWMMouseMove ', SizeOf(TWMMouseMove) = SizeOf(TWMMouse));
  Writeln('TWMHScroll ', SizeOf(TWMHScroll) = SizeOf(TWMScroll));
  Writeln('TWMVScroll ', SizeOf(TWMVScroll) = SizeOf(TWMScroll));
  Writeln('TWMWindowPosChanged ', SizeOf(TWMWindowPosChanged) = SizeOf(TWMWindowPosMsg));
  Writeln('TWMWindowPosChanging ', SizeOf(TWMWindowPosChanging) = SizeOf(TWMWindowPosMsg));
  Writeln('TWMVKeyToItem ', SizeOf(TWMVKeyToItem) = SizeOf(TWMCharToItem));
  Writeln('TWMCtlColorBtn ', SizeOf(TWMCtlColorBtn) = SizeOf(TWMCtlColor));
  Writeln('TWMCtlColorStatic ', SizeOf(TWMCtlColorStatic) = SizeOf(TWMCtlColor));
  Writeln('TWMIconEraseBkgnd ', SizeOf(TWMIconEraseBkgnd) = SizeOf(TWMEraseBkgnd));
  Writeln('TWMNCLButtonDown ', SizeOf(TWMNCLButtonDown) = SizeOf(TWMNCHitMessage));
  Writeln('TWMNCLButtonUp ', SizeOf(TWMNCLButtonUp) = SizeOf(TWMNCHitMessage));
  Writeln('TWMNCRButtonUp ', SizeOf(TWMNCRButtonUp) = SizeOf(TWMNCHitMessage));
  Writeln('TWMPrintClient ', SizeOf(TWMPrintClient) = SizeOf(TWMPrint));

  { A TMessage's parameters as words. }
  M.Msg := WM_MOUSEMOVE;
  M.WParam := MK_LBUTTON or MK_SHIFT;
  M.LParam := ((-5 and $FFFF) shl 16) or (-3 and $FFFF);
  Writeln('words ', M.WParamLo, ' ', M.WParamHi, ' ', M.LParamLo, ' ', M.LParamHi);

  { Message methods. }
  R := TReceiver.Create;
  Send(WM_KEYDOWN, VK_RETURN, $1C0001);
  Send(WM_LBUTTONDOWN, MK_LBUTTON, (40 shl 16) or 30);
  Send(WM_SIZE, SIZE_MAXIMIZED, (480 shl 16) or 640);
  Send(WM_COMMAND, (BN_CLICKED shl 16) or 1001, 0);
  Send(WM_PAINT, 0, 0);
  R.Free;

  { The send routines, to no window. }
  I := 5;
  J := 6;
  Writeln('send ', SendTextMessage(0, WM_SETTEXT, 0, 'x'), ' ', SendStructMessage(0, WM_GETMINMAXINFO, 0, VWMGetMinMaxInfo),
    ' ', SendGetStructMessage(0, WM_GETMINMAXINFO, 0, VWMGetMinMaxInfo), ' ', SendGetIntMessage(0, EM_GETSEL, I, J), ' ', I, ' ', J);
end.

(* Output:
TMessage 32 Msg=0 WParam=8 LParam=16 Result=24 WParamLo=8 WParamHi=10 LParamLo=16 LParamHi=18 ResultLo=24 ResultHi=26
TWMNoParams 32 Msg=0 Unused=8 Result=24
TWMKey 32 Msg=0 CharCode=8 Unused=10 KeyData=16 Result=24
TWMMouse 32 Msg=0 Keys=8 XPos=16 YPos=18 Pos=16 Result=24
TWMMouseWheel 32 Msg=0 Keys=8 WheelDelta=10 XPos=16 YPos=18 Pos=16 Result=24
TWMScroll 32 Msg=0 ScrollCode=8 Pos=10 ScrollBar=16 Result=24
TWMWindowPosMsg 32 Msg=0 Unused=8 WindowPos=16 Result=24
TWMCharToItem 32 Msg=0 Key=8 CaretPos=10 ListBox=16 Result=24
TWMCtlColor 32 Msg=0 ChildDC=8 ChildWnd=16 Result=24
TWMEraseBkgnd 32 Msg=0 DC=8 Unused=16 Result=24
TWMNCHitMessage 32 Msg=0 HitTest=8 XCursor=16 YCursor=18 Result=24
TWMPrint 32 Msg=0 DC=8 Flags=16 Result=24
TWMActivate 32 Msg=0 Active=8 Minimized=10 ActiveWindow=16 Result=24
TWMActivateApp 32 Msg=0 Active=8 ThreadId=16 Result=24
TWMCommand 32 Msg=0 ItemID=8 NotifyCode=10 Ctl=16 Result=24
TWMCompareItem 32 Msg=0 Ctl=8 CompareItemStruct=16 Result=24
TWMContextMenu 32 Msg=0 hWnd=8 XPos=16 YPos=18 Pos=16 Result=24
TWMCreate 32 Msg=0 Unused=8 CreateStruct=16 Result=24
TWMDeleteItem 32 Msg=0 Ctl=8 DeleteItemStruct=16 Result=24
TWMDpi 32 Msg=0 YDpi=8 XDpi=10 ScaledRect=16 Result=24
TWMDrawItem 32 Msg=0 Ctl=8 DrawItemStruct=16 Result=24
TWMEnable 32 Msg=0 Enabled=8 Unused=16 Result=24
TWMEndSession 32 Msg=0 EndSession=8 Unused=16 Result=24
TWMGestureNotify 32 Msg=0 Unused=8 NotifyStruct=16 Result=24
TWMGetMinMaxInfo 32 Msg=0 Unused=8 MinMaxInfo=16 Result=24
TWMGetText 32 Msg=0 TextMax=8 Text=16 Result=24
TWMHelp 32 Msg=0 Unused=8 HelpInfo=16 Result=24
TWMInitDialog 32 Msg=0 Focus=8 InitParam=16 Result=24
TWMInitMenuPopup 32 Msg=0 MenuPopup=8 Pos=16 SystemMenu=18 Result=24
TWMKillFocus 32 Msg=0 FocusedWnd=8 Unused=16 Result=24
TWMMDIActivate 32 Msg=0 ChildWnd=8 DeactiveWnd=8 ActiveWnd=16 Result=24
TWMMeasureItem 32 Msg=0 IDCtl=8 MeasureItemStruct=16 Result=24
TWMMenuChar 32 Msg=0 User=8 MenuFlag=10 Menu=16 Result=24
TWMMenuSelect 32 Msg=0 IDItem=8 MenuFlag=10 Menu=16 Result=24
TWMMouseActivate 32 Msg=0 TopLevel=8 HitTestCode=16 MouseMsg=18 HitTestCodeMouseMsg=20 Result=24
TWMMove 32 Msg=0 Unused=8 XPos=16 YPos=18 Pos=16 Result=24
TWMNCActivate 32 Msg=0 Active=8 Unused=16 Result=24
TWMNCCalcSize 32 Msg=0 CalcValidRects=8 CalcSize_Params=16 Result=24
TWMNCCreate 32 Msg=0 Unused=8 CreateStruct=16 Result=24
TWMNCHitTest 32 Msg=0 Unused=8 XPos=16 YPos=18 Pos=16 Result=24
TWMNCPaint 32 Msg=0 RGN=8 Unused=16 Result=24
TWMNextDlgCtl 32 Msg=0 CtlFocus=8 Handle=16 Result=24
TWMNotify 32 Msg=0 IDCtrl=8 NMHdr=16 Result=24
TWMNotifyFormat 32 Msg=0 From=8 Command=16 Result=24
TWMPaint 32 Msg=0 DC=8 Unused=16 Result=24
TWMParentNotify 32 Msg=0 Unused1=8 ChildID=10 ChildWnd=16 Unused2=8 Value=10 XPos=16 YPos=18 Event=8 Value1=10 Value2=16 Result=24
TWMQueryEndSession 32 Msg=0 Source=8 Unused=16 Result=24
TWMSetCursor 32 Msg=0 CursorWnd=8 HitTest=16 MouseMsg=18 Result=24
TWMSetFocus 32 Msg=0 FocusedWnd=8 Unused=16 Result=24
TWMSetFont 32 Msg=0 Font=8 Redraw=16 Result=24
TWMSetIcon 32 Msg=0 BigIcon=8 Icon=16 Result=24
TWMSetText 32 Msg=0 Unused=8 Text=16 Result=24
TWMSettingChange 32 Msg=0 Flag=8 Section=16 Result=24
TWMShowWindow 32 Msg=0 Show=8 Status=16 Result=24
TWMSize 32 Msg=0 SizeType=8 Width=16 Height=18 Result=24
TWMSysCommand 32 Msg=0 CmdType=8 ActivateWnd=16 Key=16 XPos=16 YPos=18 Result=24
TWMTimer 32 Msg=0 TimerID=8 TimerProc=16 Result=24
TWMWinIniChange 32 Msg=0 Unused=8 Section=16 Result=24
TWMCancelMode TRUE
TWMClose TRUE
TWMDestroy TRUE
TWMGetDlgCode TRUE
TWMGetTextLength TRUE
TWMNCDestroy TRUE
TWMQueryDragIcon TRUE
TWMSysColorChange TRUE
TWMChar TRUE
TWMKeyDown TRUE
TWMKeyUp TRUE
TWMSysChar TRUE
TWMSysKeyDown TRUE
TWMSysKeyUp TRUE
TWMLButtonDblClk TRUE
TWMLButtonDown TRUE
TWMLButtonUp TRUE
TWMMButtonDblClk TRUE
TWMMButtonDown TRUE
TWMMButtonUp TRUE
TWMRButtonDblClk TRUE
TWMRButtonDown TRUE
TWMRButtonUp TRUE
TWMMouseMove TRUE
TWMHScroll TRUE
TWMVScroll TRUE
TWMWindowPosChanged TRUE
TWMWindowPosChanging TRUE
TWMVKeyToItem TRUE
TWMCtlColorBtn TRUE
TWMCtlColorStatic TRUE
TWMIconEraseBkgnd TRUE
TWMNCLButtonDown TRUE
TWMNCLButtonUp TRUE
TWMNCRButtonUp TRUE
TWMPrintClient TRUE
words 5 0 65533 65531
key 13 1835009; result 11
button 1 30,40 30; result 22
size 2 640x480; result 33
command 1001 0 0; result 44
default 15; result 0
send 0 0 0 0 5 6
*)
