{ What Delphi's Winapi.CommCtrl declares and Microsoft's metadata does not: the C macros of the controls' messages as
  routines, Delphi's records of the controls' WM_NOTIFY messages, names of Delphi's own, and constants the SDK defines from
  others. Written for Native Pascal with Delphi's names and parameters, each routine sending the message the SDK's macro
  sends (TO-DO-PAS "Compile VCL: The Windows Units of the Common Controls and the Shell"). }

const
  HOTKEYCLASS = 'msctls_hotkey32';
  RB_GETBANDINFO_PRE_IE4 = WM_USER + 5;
  TBM_GETPOS = WM_USER;
  TVIS_FOCUSED = $0001;
  LVA_ALIGNRIGHT = $0003;
  LVA_ALIGNBOTTOM = $0004;
  LVHT_ONITEM = LVHT_ONITEMICON or LVHT_ONITEMLABEL or LVHT_ONITEMSTATEICON;
  CBEM_DELETEITEM = CB_DELETESTRING;
  LPSTR_TEXTCALLBACKW = PWideChar(-1);
  LPSTR_TEXTCALLBACK = LPSTR_TEXTCALLBACKW;

type
  TOOLTIPTEXTW = TToolTipTextW;
  TOOLTIPTEXT = TToolTipTextW;
  TTVCompare = PFNTVCOMPARE;
  TLVCompare = PFNLVCOMPARE;
  PTVDispInfo = PTVDispInfoW;
  PLVDispInfo = PLVDispInfoW;
  TSystemTimeRangeArray = array[0..1] of TSystemTime;

  { The controls' WM_NOTIFY messages and TCM_ADJUSTRECT as Winapi.Messages' records: Msg and its filler, the control's ID
    or the message's word, the notification's record, and the result. }
  TTCMAdjustRect = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    Larger: LongBool;
    LargerFiller: TDWordFiller;
    case Integer of
      0: (lpPrc: PRect);
      1: (Prc: PRect;
          Result: LRESULT);
  end;
  TWMNotifyHC = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (HDNotify: PHDNotify;
          Result: LRESULT);
  end;
  TWMNotifyTV = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMCustomDraw: PNMCustomDraw);
      2: (NMTreeView: PNMTreeView);
      3: (NMTVCustomDraw: PNMTVCustomDraw);
      4: (ToolTipTextW: PToolTipTextW);
      5: (TVDispInfo: PTVDispInfo);
      6: (NMTVItemChange: PNMTVItemChange;
          Result: LRESULT);
  end;
  TWMNotifyTRB = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMReBarChevron: PNMReBarChevron);
      2: (NMCustomDraw: PNMCustomDraw;
          Result: LRESULT);
  end;
  TWMNotifyUD = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMUpDown: PNMUpDown;
          Result: LRESULT);
  end;
  TWMNotifyLV = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (HDNotify: PHDNotify);
      2: (LVDispInfo: PLVDispInfo);
      3: (NMCustomDraw: PNMCustomDraw);
      4: (NMListView: PNMListView);
      5: (NMLVCacheHint: PNMLVCacheHint);
      6: (NMLVCustomDraw: PNMLVCustomDraw);
      7: (NMLVFindItem: PNMLVFindItem);
      8: (NMLVODStateChange: PNMLVODStateChange;
          Result: LRESULT);
  end;
  TWMNotifyTLB = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMTBCustomDraw: PNMTBCustomDraw);
      2: (NMToolBar: PNMToolBar;
          Result: LRESULT);
  end;
  TWMNotifyMC = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMDayState: PNMDayState);
      2: (NMSelChange: PNMSelChange;
          Result: LRESULT);
  end;
  TWMNotifyDT = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMDateTimeChange: PNMDateTimeChange);
      2: (NMDateTimeString: PNMDateTimeString;
          Result: LRESULT);
  end;
  TWMNotifyPS = record
    Msg: Cardinal;
    MsgFiller: TDWordFiller;
    IDCtrl: WPARAM;
    case Integer of
      0: (NMHdr: PNMHdr);
      1: (NMPGCalcSize: PNMPGCalcSize);
      2: (NMPGScroll: PNMPGScroll;
          Result: LRESULT);
  end;

{ The header control's macros. }
function Header_GetItem(Header: HWND; Index: Integer; var Item: THDItem): BOOL;
function Header_GetItemCount(Header: HWND): Integer;
function Header_GetItemRect(Header: HWND; iItem: Integer; lprc: PRect): BOOL;
function Header_SetImageList(Header: HWND; himl: HIMAGELIST): HIMAGELIST;
function Header_GetOrderArray(Header: HWND; iCount: Integer; lpi: PInteger): BOOL;
function Header_SetOrderArray(Header: HWND; iCount: Integer; lpi: PInteger): BOOL;

{ The image lists' macros. }
function ImageList_AddIcon(ImageList: HIMAGELIST; Icon: HICON): Integer;
function IndexToOverlayMask(Index: Integer): Integer;
function IndexToStateImageMask(I: Longint): Longint;
function StateImageMaskToIndex(I: Integer): Longint;

{ The buttons' and the tab controls' macros. }
function Button_SetElevationRequiredState(Wnd: HWND; fRequired: BOOL): LRESULT;
function Button_SetImageList(Wnd: HWND; const pbuttonImagelist: TButtonImageList): BOOL;
function Button_SetNote(Wnd: HWND; psz: LPCWSTR): BOOL; overload;
function Button_SetNote(Wnd: HWND; const psz: string): BOOL; overload;
function Button_GetImageList(Wnd: HWND; var pbuttonImagelist: TButtonImageList): BOOL;
function Button_GetNoteLength(Wnd: HWND): LRESULT;
function Button_GetNote(Wnd: HWND; psz: LPCWSTR; var pcc: Integer): BOOL;
function Button_GetSplitInfo(Wnd: HWND; var pInfo: TButtonSplitInfo): BOOL;
function TabCtrl_GetItemRect(Wnd: HWND; i: Integer; var prc: TRect): BOOL;
function TabCtrl_GetRowCount(Wnd: HWND): Integer;
function TabCtrl_HitTest(hwndTC: HWND; pinfo: PTCHitTestInfo): Integer; overload;
function TabCtrl_HitTest(hwndTC: HWND; const pinfo: TTCHitTestInfo): Integer; overload;

{ The tree views' macros. }
function TreeView_InsertItem(Wnd: HWND; const lpis: TTVInsertStruct): HTreeItem;
function TreeView_DeleteItem(Wnd: HWND; hitem: HTreeItem): Bool;
function TreeView_DeleteAllItems(Wnd: HWND): Bool;
function TreeView_Expand(Wnd: HWND; hitem: HTreeItem; code: Integer): Bool;
function TreeView_GetItemRect(Wnd: HWND; hitem: HTreeItem; var prc: TRect; code: Bool): Bool;
function TreeView_GetCount(Wnd: HWND): UINT;
function TreeView_GetIndent(Wnd: HWND): UINT;
function TreeView_SetIndent(Wnd: HWND; indent: Integer): Bool;
function TreeView_SetImageList(Wnd: HWND; himl: HIMAGELIST; iImage: Integer): HIMAGELIST;
function TreeView_GetNextItem(Wnd: HWND; hitem: HTreeItem; code: Integer): HTreeItem;
function TreeView_Select(Wnd: HWND; hitem: HTreeItem; code: Integer): HTreeItem;
function TreeView_HitTest(Wnd: HWND; var lpht: TTVHitTestInfo): HTreeItem;
function TreeView_SortChildrenCB(Wnd: HWND; const psort: TTVSortCB; recurse: Integer): Bool;
function TreeView_GetChild(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetNextSibling(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetPrevSibling(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetParent(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetFirstVisible(Wnd: HWND): HTreeItem;
function TreeView_GetNextVisible(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetPrevVisible(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetSelection(Wnd: HWND): HTreeItem;
function TreeView_GetDropHilite(Wnd: HWND): HTreeItem;
function TreeView_GetRoot(Wnd: HWND): HTreeItem;
function TreeView_SelectItem(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_SelectDropTarget(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_SelectSetFirstVisible(Wnd: HWND; hitem: HTreeItem): HTreeItem;
function TreeView_GetItem(Wnd: HWND; var pitem: TTVItem): Bool;
function TreeView_SetItem(Wnd: HWND; const pitem: TTVItem): Bool; overload;
function TreeView_SetItem(Wnd: HWND; const pitem: TTVItemEx): Bool; overload;
function TreeView_EditLabel(Wnd: HWND; hitem: HTreeItem): HWND;
function TreeView_GetEditControl(Wnd: HWND): HWND;
function TreeView_CreateDragImage(Wnd: HWND; hitem: HTreeItem): HIMAGELIST;
function TreeView_EnsureVisible(Wnd: HWND; hitem: HTreeItem): Bool;
function TreeView_EndEditLabelNow(Wnd: HWND; fCancel: Bool): Bool;
function TreeView_SetBkColor(Wnd: HWND; clr: COLORREF): COLORREF;
function TreeView_SetTextColor(Wnd: HWND; clr: COLORREF): COLORREF;
function TreeView_GetItemState(hwndTV: HWND; hti: HTreeItem; mask: UINT): UINT;
function TreeView_SetItemState(hwndTV: HWND; hti: HTreeItem; State, Mask: UINT): UINT;
function TreeView_SetExtendedStyle(Wnd: HWND; dw: DWORD; mask: UINT): UINT;

{ The list views' macros. }
function ListView_SetBkColor(Wnd: HWND; clrBk: TColorRef): Bool;
function ListView_SetImageList(Wnd: HWND; himl: HIMAGELIST; iImageList: Integer): HIMAGELIST;
function ListView_GetItemCount(Wnd: HWND): Integer;
function ListView_GetItem(Wnd: HWND; var pItem: TLVItem): Bool;
function ListView_SetItem(Wnd: HWND; const pItem: TLVItem): Bool;
function ListView_InsertItem(Wnd: HWND; const pItem: TLVItem): Integer;
function ListView_DeleteItem(Wnd: HWND; i: Integer): Bool;
function ListView_DeleteAllItems(Wnd: HWND): Bool;
function ListView_GetNextItem(Wnd: HWND; iStart: Integer; Flags: UINT): Integer;
function ListView_FindItem(Wnd: HWND; iStart: Integer; const plvfi: TLVFindInfo): Integer;
function ListView_GetItemRect(Wnd: HWND; i: Integer; var prc: TRect; Code: Integer): Bool;
function ListView_GetItemPosition(hwndLV: HWND; i: Integer; var ppt: TPoint): Bool;
function ListView_GetStringWidth(hwndLV: HWND; psz: LPCWSTR): Integer;
function ListView_HitTest(hwndLV: HWND; var pinfo: TLVHitTestInfo): Integer;
function ListView_EnsureVisible(hwndLV: HWND; i: Integer; fPartialOK: Bool): Bool;
function ListView_Scroll(hwndLV: HWND; DX, DY: Integer): Bool;
function ListView_RedrawItems(hwndLV: HWND; iFirst, iLast: Integer): Bool;
function ListView_Arrange(hwndLV: HWND; Code: UINT): Bool;
function ListView_EditLabel(hwndLV: HWND; i: Integer): HWND;
function ListView_GetEditControl(hwndLV: HWND): HWND;
function ListView_InsertColumn(Wnd: HWND; iCol: Integer; const pcol: TLVColumn): Integer;
function ListView_DeleteColumn(Wnd: HWND; iCol: Integer): Bool;
function ListView_SetColumn(Wnd: HWND; iCol: Integer; const pcol: TLVColumn): Bool;
function ListView_GetColumnWidth(Wnd: HWND; iCol: Integer): Integer;
function ListView_SetColumnWidth(Wnd: HWND; iCol: Integer; cx: Integer): Bool;
function ListView_CreateDragImage(Wnd: HWND; i: Integer; const lpptUpLeft: TPoint): HIMAGELIST;
function ListView_GetViewRect(Wnd: HWND; var prc: TRect): Bool;
function ListView_SetTextColor(Wnd: HWND; clrText: TColorRef): Bool;
function ListView_SetTextBkColor(Wnd: HWND; clrTextBk: TColorRef): Bool;
function ListView_GetTopIndex(hwndLV: HWND): Integer;
function ListView_GetCountPerPage(hwndLV: HWND): Integer;
function ListView_GetOrigin(hwndLV: HWND; var ppt: TPoint): Bool;
function ListView_Update(hwndLV: HWND; i: Integer): Bool;
function ListView_SetItemState(hwndLV: HWND; i: Integer; data, mask: UINT): Bool;
function ListView_GetItemState(hwndLV: HWND; i, mask: Integer): Integer;
function ListView_GetCheckState(hwndLV: HWND; i: Integer): UINT;
procedure ListView_SetCheckState(hwndLV: HWND; i: Integer; Checked: Boolean);
function ListView_SetItemText(hwndLV: HWND; i, iSubItem: Integer; pszText: LPWSTR): Bool;
function ListView_GetItemText(hwndLV: HWND; i, iSubItem: Integer; pszText: LPWSTR; cchTextMax: Integer): Integer;
function ListView_GetHeader(Wnd: HWND): HWND;
procedure ListView_SetItemCount(hwndLV: HWND; cItems: Integer);
procedure ListView_SetItemCountEx(hwndLV: HWND; cItems: Integer; dwFlags: DWORD);
function ListView_SortItems(hwndLV: HWND; pfnCompare: TLVCompare; lPrm: LPARAM): Bool;
procedure ListView_SetItemPosition32(hwndLV: HWND; i, x, y: Integer);
function ListView_GetSelectedCount(hwndLV: HWND): UINT;
function ListView_GetISearchString(hwndLV: HWND; lpsz: LPWSTR): Bool;
function ListView_SetExtendedListViewStyle(hwndLV: HWND; dw: DWORD): BOOL;
function ListView_SetColumnOrderArray(hwndLV: HWND; iCount: Integer; pi: PInteger): BOOL;
function ListView_GetColumnOrderArray(hwndLV: HWND; iCount: Integer; pi: PInteger): BOOL;
function ListView_SetHoverTime(hwndLV: HWND; dwHoverTimeMs: DWORD): DWORD;
function ListView_GetHoverTime(hwndLV: HWND): Integer;
function ListView_SetWorkAreas(hwndLV: HWND; nWorkAreas: Integer; prc: PRect): BOOL;
function ListView_SetView(Wnd: HWND; iView: Integer): Integer;
function ListView_InsertGroup(Wnd: HWND; index: Integer; const pgrp: TLVGroup): Integer;
function ListView_RemoveGroup(Wnd: HWND; iGroupId: Integer): Integer;
function ListView_GetGroupState(Wnd: HWND; dwGroupId, dwMask: UINT): Integer;
function ListView_EnableGroupView(Wnd: HWND; fEnable: BOOL): Integer;
function ListView_SetTileViewInfo(Wnd: HWND; const ptvi: TLVTileViewInfo): Integer;
function ListView_SetTileInfo(Wnd: HWND; const pti: TLVTileInfo): Integer;

{ The month calendars' and the date and time pickers' macros. }
function MonthCal_SetCurSel(hmc: HWND; const pst: TSystemTime): BOOL;
function MonthCal_SetMaxSelCount(hmc: HWND; n: UINT): BOOL;
function MonthCal_SetSelRange(hmc: HWND; rgst: PSystemTime): BOOL;
function MonthCal_SetRange(hmc: HWND; gdtr: DWORD; rgst: PSystemTime): BOOL;
function MonthCal_GetMinReqRect(hmc: HWND; var prc: TRect): BOOL;
function MonthCal_SetColor(hmc: HWND; iColor: Integer; clr: TColorRef): TColorRef;
function MonthCal_SetFirstDayOfWeek(hmc: HWND; iDay: Integer): Integer;
function MonthCal_SetMonthDelta(hmc: HWND; n: Integer): Integer;
function DateTime_SetSystemTime(hdp: HWND; gd: DWORD; const pst: TSystemTime): BOOL;
function DateTime_SetRange(hdp: HWND; gdtr: DWORD; rgst: PSystemTime): BOOL;
function DateTime_SetFormat(hdp: HWND; sz: LPWSTR): BOOL; overload;
function DateTime_SetFormat(hdp: HWND; const sz: string): BOOL; overload;
function DateTime_SetMonthCalColor(hdp: HWND; iColor: DWORD; clr: TColorRef): TColorRef;
function DateTime_GetMonthCal(hdp: HWND): HWND;
procedure DateTime_GetDateTimePickerInfo(hdp: HWND; var pdtpi: TDateTimePickerInfo);

{ Delphi's ImageList_EndDrag, a BOOL function, which the metadata gives no result (commctrl.h's void), so that the VCL's
  TDragImageList.EndDrag gives its result (Result := ImageList_EndDrag) (TO-DO-PAS "Compile VCL: Winapi.CommCtrl's
  ImageList_EndDrag and Winapi.ShellScaling's TMonitorDpiType as Delphi Declares Them"). }
function ImageList_EndDrag: BOOL; stdcall; external comctl32 name 'ImageList_EndDrag';
