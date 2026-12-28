program ControlsShell;

{$APPTYPE CONSOLE}

{ The Windows units of the common controls and the shell, generated from Microsoft's metadata (TO-DO-PAS "Compile VCL:
  The Windows Units of the Common Controls and the Shell"): the records the VCL uses laid out as Delphi's (sizes and the
  offsets of fields after an anonymous union or a renamed field), and the controls' macros sending their messages to a
  tree view, a list view, a tab control and a rich edit. The output is dcc64's, built with Delphi's units. }

uses
  Winapi.Windows, Winapi.Messages, Winapi.CommCtrl, Winapi.RichEdit, Winapi.ShellAPI, Winapi.ShlObj, Winapi.CommDlg,
  Winapi.UxTheme;

function Ofs(const Base, Field): NativeInt;
begin
  Result := NativeInt(@Field) - NativeInt(@Base);
end;

procedure Layouts;
var
  TV: TTVItem;
  Ins: TTVInsertStruct;
  LV: TLVItem;
  Col: TLVColumn;
  HD: THDItem;
  NTV: TNMTreeView;
  NLV: TNMListView;
  Band: TRebarBandInfo;
  Button: TTBButton;
  Draw: TImageListDrawParams;
  Task: TTaskDialogConfig;
  Hit: THDHitTestInfo;
  Notify: THDNotify;
  Tab: TTCItem;
  CF: TCharFormat2;
  PF: TParaFormat2;
  Para: TParaFormat;
  Stream: TEditStream;
  Text: TGetTextEx;
  Icon: TNotifyIconData;
  Bar: TAppBarData;
  Browse: TBrowseInfo;
  Open: TOpenFilename;
  Color: TChooseColor;
  Font: TChooseFont;
  Print: TPrintDlg;
  Page: TPageSetupDlg;
  Find: TFindReplace;
  Opts: TDTTOpts;
  Paint: TBPPaintParams;
begin
  Writeln('TTVItem ', SizeOf(TV), ' ', Ofs(TV, TV.hItem), ' ', Ofs(TV, TV.pszText), ' ', Ofs(TV, TV.lParam));
  Writeln('TTVInsertStruct ', SizeOf(Ins), ' ', Ofs(Ins, Ins.hInsertAfter), ' ', Ofs(Ins, Ins.item), ' ', Ofs(Ins, Ins.itemex));
  Writeln('TLVItem ', SizeOf(LV), ' ', Ofs(LV, LV.iSubItem), ' ', Ofs(LV, LV.pszText), ' ', Ofs(LV, LV.lParam), ' ', Ofs(LV, LV.iIndent));
  Writeln('TLVColumn ', SizeOf(Col), ' ', Ofs(Col, Col.pszText), ' ', Ofs(Col, Col.iSubItem));
  Writeln('THDItem ', SizeOf(HD), ' ', Ofs(HD, HD.pszText), ' ', Ofs(HD, HD.lParam));
  Writeln('TNMTreeView ', SizeOf(NTV), ' ', Ofs(NTV, NTV.itemOld), ' ', Ofs(NTV, NTV.itemNew), ' ', Ofs(NTV, NTV.ptDrag));
  Writeln('TNMListView ', SizeOf(NLV), ' ', Ofs(NLV, NLV.iItem), ' ', Ofs(NLV, NLV.uNewState), ' ', Ofs(NLV, NLV.ptAction), ' ', Ofs(NLV, NLV.lParam));
  Writeln('TRebarBandInfo ', SizeOf(Band), ' ', Ofs(Band, Band.hwndChild), ' ', Ofs(Band, Band.cxIdeal));
  Writeln('TTBButton ', SizeOf(Button), ' ', Ofs(Button, Button.fsState), ' ', Ofs(Button, Button.dwData), ' ', Ofs(Button, Button.iString));
  Writeln('TInitCommonControlsEx ', SizeOf(TInitCommonControlsEx));
  Writeln('TImageListDrawParams ', SizeOf(Draw), ' ', Ofs(Draw, Draw.rgbBk), ' ', Ofs(Draw, Draw.crEffect));
  Writeln('TTaskDialogConfig ', SizeOf(Task), ' ', Ofs(Task, Task.hMainIcon), ' ', Ofs(Task, Task.pszMainIcon), ' ',
    Ofs(Task, Task.pszMainInstruction), ' ', Ofs(Task, Task.pfCallback), ' ', Ofs(Task, Task.hFooterIcon), ' ',
    Ofs(Task, Task.pszFooterIcon), ' ', Ofs(Task, Task.pszFooter), ' ', Ofs(Task, Task.cxWidth));
  Writeln('THDHitTestInfo ', SizeOf(Hit), ' ', Ofs(Hit, Hit.Point), ' ', Ofs(Hit, Hit.Flags), ' ', Ofs(Hit, Hit.Item));
  Writeln('THDNotify ', SizeOf(Notify), ' ', Ofs(Notify, Notify.Item), ' ', Ofs(Notify, Notify.Button), ' ', Ofs(Notify, Notify.PItem));
  Writeln('TTCItem ', SizeOf(Tab), ' ', Ofs(Tab, Tab.pszText), ' ', Ofs(Tab, Tab.lParam));
  Writeln('TCharFormat2 ', SizeOf(CF), ' ', Ofs(CF, CF.szFaceName), ' ', Ofs(CF, CF.wWeight), ' ', Ofs(CF, CF.crBackColor), ' ',
    Ofs(CF, CF.sStyle), ' ', Ofs(CF, CF.bUnderlineType));
  Writeln('TParaFormat2 ', SizeOf(PF), ' ', Ofs(PF, PF.wReserved), ' ', Ofs(PF, PF.wAlignment), ' ', Ofs(PF, PF.dxStartIndent), ' ',
    Ofs(PF, PF.rgxTabs), ' ', Ofs(PF, PF.dySpaceBefore), ' ', Ofs(PF, PF.wBorders));
  Writeln('TParaFormat ', SizeOf(Para), ' ', Ofs(Para, Para.wReserved), ' ', Ofs(Para, Para.dxStartIndent), ' ', Ofs(Para, Para.rgxTabs));
  Writeln('TCharRange ', SizeOf(TCharRange));
  Writeln('TEditStream ', SizeOf(Stream), ' ', Ofs(Stream, Stream.dwError), ' ', Ofs(Stream, Stream.pfnCallback));
  Writeln('TGetTextEx ', SizeOf(Text), ' ', Ofs(Text, Text.codepage), ' ', Ofs(Text, Text.lpDefaultChar));
  Writeln('TNotifyIconData ', SizeOf(Icon), ' ', TNotifyIconData.SizeOf, ' ', Ofs(Icon, Icon.Wnd), ' ', Ofs(Icon, Icon.szTip), ' ',
    Ofs(Icon, Icon.szInfo), ' ', Ofs(Icon, Icon.uTimeout), ' ', Ofs(Icon, Icon.uVersion), ' ', Ofs(Icon, Icon.szInfoTitle), ' ',
    Ofs(Icon, Icon.guidItem), ' ', Ofs(Icon, Icon.hBalloonIcon));
  Writeln('TAppBarData ', SizeOf(Bar), ' ', Ofs(Bar, Bar.rc), ' ', Ofs(Bar, Bar.lParam));
  Writeln('TBrowseInfo ', SizeOf(Browse), ' ', Ofs(Browse, Browse.pszDisplayName), ' ', Ofs(Browse, Browse.lpfn), ' ', Ofs(Browse, Browse.iImage));
  Writeln('TOpenFilename ', SizeOf(Open), ' ', Ofs(Open, Open.lpstrFile), ' ', Ofs(Open, Open.lpfnHook), ' ', Ofs(Open, Open.FlagsEx));
  Writeln('TChooseColor ', SizeOf(Color), ' ', Ofs(Color, Color.lpCustColors), ' ', Ofs(Color, Color.lpTemplateName));
  Writeln('TChooseFont ', SizeOf(Font), ' ', Ofs(Font, Font.lpLogFont), ' ', Ofs(Font, Font.nFontType), ' ', Ofs(Font, Font.nSizeMax));
  Writeln('TPrintDlg ', SizeOf(Print), ' ', Ofs(Print, Print.hDevMode), ' ', Ofs(Print, Print.nCopies), ' ', Ofs(Print, Print.lpPrintTemplateName));
  Writeln('TPageSetupDlg ', SizeOf(Page), ' ', Ofs(Page, Page.ptPaperSize), ' ', Ofs(Page, Page.rtMargin), ' ', Ofs(Page, Page.lpfnPagePaintHook));
  Writeln('TFindReplace ', SizeOf(Find), ' ', Ofs(Find, Find.lpstrFindWhat), ' ', Ofs(Find, Find.wFindWhatLen), ' ', Ofs(Find, Find.lCustData));
  Writeln('TMargins ', SizeOf(TMargins));
  Writeln('TDTTOpts ', SizeOf(Opts), ' ', Ofs(Opts, Opts.crText), ' ', Ofs(Opts, Opts.iTextShadowType), ' ', Ofs(Opts, Opts.pfnDrawTextCallback), ' ',
    Ofs(Opts, Opts.lParam));
  Writeln('TBPPaintParams ', SizeOf(Paint), ' ', Ofs(Paint, Paint.prcExclude), ' ', Ofs(Paint, Paint.pBlendFunction));
end;

function NewWindow(ClassName: PChar): HWND;
begin
  Result := CreateWindowEx(0, ClassName, '', WS_POPUP, 0, 0, 300, 200, 0, 0, HInstance, nil);
end;

procedure TreeView;
var
  Tree: HWND;
  Ins: TTVInsertStruct;
  Root, Child, Second: HTreeItem;
  Item: TTVItem;
  Buffer: array[0..31] of Char;
begin
  Tree := NewWindow(WC_TREEVIEW);
  FillChar(Ins, SizeOf(Ins), 0);
  Ins.hParent := TVI_ROOT;
  Ins.hInsertAfter := TVI_LAST;
  Ins.item.mask := TVIF_TEXT;
  Ins.item.pszText := 'Root';
  Root := TreeView_InsertItem(Tree, Ins);
  Ins.hParent := Root;
  Ins.item.pszText := 'Child';
  Child := TreeView_InsertItem(Tree, Ins);
  Ins.item.pszText := 'Second';
  Second := TreeView_InsertItem(Tree, Ins);
  Writeln('tree ', Tree <> 0, ' ', TreeView_GetCount(Tree), ' ', TreeView_GetRoot(Tree) = Root, ' ', TreeView_GetChild(Tree, Root) = Child, ' ',
    TreeView_GetNextSibling(Tree, Child) = Second, ' ', TreeView_GetPrevSibling(Tree, Second) = Child, ' ', TreeView_GetParent(Tree, Second) = Root, ' ',
    TreeView_GetNextSibling(Tree, Second) = nil);
  FillChar(Item, SizeOf(Item), 0);
  Item.mask := TVIF_TEXT;
  Item.hItem := Second;
  Item.pszText := Buffer;
  Item.cchTextMax := Length(Buffer);
  Writeln('item ', TreeView_GetItem(Tree, Item), ' ', PChar(@Buffer[0]));
  Writeln('select ', TreeView_SelectItem(Tree, Child) <> nil, ' ', TreeView_GetSelection(Tree) = Child);
  Writeln('delete ', TreeView_DeleteItem(Tree, Second), ' ', TreeView_GetCount(Tree), ' ', TreeView_DeleteAllItems(Tree), ' ', TreeView_GetCount(Tree));
  DestroyWindow(Tree);
end;

procedure ListView;
var
  List: HWND;
  Col: TLVColumn;
  Item: TLVItem;
  Buffer: array[0..31] of Char;
begin
  List := NewWindow(WC_LISTVIEW);
  SetWindowLong(List, GWL_STYLE, GetWindowLong(List, GWL_STYLE) or LVS_REPORT);
  FillChar(Col, SizeOf(Col), 0);
  Col.mask := LVCF_TEXT or LVCF_WIDTH;
  Col.cx := 80;
  Col.pszText := 'Name';
  Writeln('column ', ListView_InsertColumn(List, 0, Col), ' ', ListView_GetColumnWidth(List, 0));
  Col.pszText := 'Size';
  Writeln('column ', ListView_InsertColumn(List, 1, Col), ' ', ListView_SetColumnWidth(List, 1, 60), ' ', ListView_GetColumnWidth(List, 1));
  Writeln('header ', Header_GetItemCount(ListView_GetHeader(List)));
  FillChar(Item, SizeOf(Item), 0);
  Item.mask := LVIF_TEXT;
  Item.pszText := 'First';
  Writeln('insert ', ListView_InsertItem(List, Item));
  Item.iItem := 1;
  Item.pszText := 'Second';
  Writeln('insert ', ListView_InsertItem(List, Item), ' ', ListView_GetItemCount(List));
  ListView_SetItemText(List, 1, 1, '42');
  ListView_GetItemText(List, 1, 1, Buffer, Length(Buffer));
  Write('text ', PChar(@Buffer[0]));
  ListView_GetItemText(List, 0, 0, Buffer, Length(Buffer));
  Writeln(' ', PChar(@Buffer[0]));
  Writeln('delete ', ListView_DeleteItem(List, 0), ' ', ListView_GetItemCount(List), ' ', ListView_DeleteAllItems(List), ' ', ListView_GetItemCount(List));
  DestroyWindow(List);
end;

procedure TabControl;
var
  Tabs: HWND;
  Tab: TTCItem;
  R: TRect;
begin
  Tabs := NewWindow(WC_TABCONTROL);
  FillChar(Tab, SizeOf(Tab), 0);
  Tab.mask := TCIF_TEXT;
  Tab.pszText := 'One';
  SendMessage(Tabs, TCM_INSERTITEM, 0, LPARAM(@Tab));
  Tab.pszText := 'Two';
  SendMessage(Tabs, TCM_INSERTITEM, 1, LPARAM(@Tab));
  Writeln('tabs ', SendMessage(Tabs, TCM_GETITEMCOUNT, 0, 0), ' ', TabCtrl_GetRowCount(Tabs), ' ', TabCtrl_GetItemRect(Tabs, 1, R), ' ', R.Left > 0);
  DestroyWindow(Tabs);
end;

procedure RichEdit;
var
  Library_: HMODULE;
  Rich: HWND;
  Get: TGetTextEx;
  Text: string;
  Range: TCharRange;
  Format: TCharFormat2;
begin
  Library_ := LoadLibrary('Msftedit.dll');
  Rich := NewWindow(MSFTEDIT_CLASS);
  SetWindowText(Rich, 'Hello, rich edit');
  FillChar(Get, SizeOf(Get), 0);
  SetLength(Text, 64);
  Get.cb := Length(Text) * SizeOf(Char);
  Get.flags := GT_DEFAULT;
  Get.codepage := 1200;
  Writeln('rich ', SendEMGetTextExMessage(Rich, EM_GETTEXTEX, Get, Text), ' ', Length(Text), ' ', PChar(Text));
  Range.cpMin := 7;
  Range.cpMax := 11;
  SendMessage(Rich, EM_EXSETSEL, 0, LPARAM(@Range));
  FillChar(Range, SizeOf(Range), 0);
  SendMessage(Rich, EM_EXGETSEL, 0, LPARAM(@Range));
  FillChar(Format, SizeOf(Format), 0);
  Format.cbSize := SizeOf(Format);
  Format.dwMask := CFM_BOLD;
  Format.dwEffects := CFE_BOLD;
  Writeln('selection ', Range.cpMin, ' ', Range.cpMax, ' ', SendMessage(Rich, EM_SETCHARFORMAT, SCF_SELECTION, LPARAM(@Format)));
  FillChar(Format, SizeOf(Format), 0);
  Format.cbSize := SizeOf(Format);
  SendMessage(Rich, EM_GETCHARFORMAT, SCF_SELECTION, LPARAM(@Format));
  Writeln('bold ', Format.dwEffects and CFE_BOLD <> 0);
  DestroyWindow(Rich);
  FreeLibrary(Library_);
end;

var
  Icc: TInitCommonControlsEx;
begin
  Layouts;
  Icc.dwSize := SizeOf(Icc);
  Icc.dwICC := ICC_TREEVIEW_CLASSES or ICC_LISTVIEW_CLASSES or ICC_TAB_CLASSES;
  Writeln('controls ', InitCommonControlsEx(Icc), ' ', LVHT_ONITEM, ' ', IndexToStateImageMask(2), ' ', StateImageMaskToIndex($3000));
  TreeView;
  ListView;
  TabControl;
  RichEdit;
  Writeln('dialogs ', CommDlgExtendedError, ' ', BIF_USENEWUI, ' ', UseThemes or not UseThemes);
end.

(* Output:
TTVItem 56 8 24 48
TTVInsertStruct 96 8 16 16
TLVItem 88 8 24 40 48
TLVColumn 56 16 28
THDItem 72 8 32
TNMTreeView 152 32 88 144
TNMListView 64 24 32 44 56
TRebarBandInfo 128 40 88
TTBButton 32 8 16 24
TInitCommonControlsEx 8
TImageListDrawParams 88 56 80
TTaskDialogConfig 160 36 36 44 140 124 124 132 156
THDHitTestInfo 16 0 8 12
THDNotify 40 24 28 32
TTCItem 40 16 32
TCharFormat2 116 26 90 96 108 112
TParaFormat2 188 10 24 12 28 156 186
TParaFormat 156 10 12 28
TCharRange 8
TEditStream 20 8 12
TGetTextEx 28 8 12
TNotifyIconData 976 976 8 40 304 816 816 820 952 968
TAppBarData 48 24 40
TBrowseInfo 64 16 40 56
TOpenFilename 152 48 120 148
TChooseColor 72 32 64
TChooseFont 104 24 88 96
TPrintDlg 120 16 52 88
TPageSetupDlg 128 36 60 104
TFindReplace 80 32 48 56
TMargins 16
TDTTOpts 72 8 20 56 64
TBPPaintParams 24 8 16
controls TRUE 14 8192 3
tree TRUE 3 TRUE TRUE TRUE TRUE TRUE TRUE
item TRUE Second
select TRUE TRUE
delete TRUE 2 TRUE 0
column 0 80
column 1 TRUE 60
header 2
insert 0
insert 1 2
text 42 First
delete TRUE 1 TRUE 0
tabs 2 1 TRUE TRUE
rich 16 16 Hello, rich edit
selection 7 11 1
bold TRUE
dialogs 0 80 TRUE
*)
