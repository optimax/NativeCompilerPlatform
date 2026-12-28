{ Each macro's message, as the SDK's commctrl.h sends it. }

function Send(Wnd: HWND; Msg: UINT; W: WPARAM; L: LPARAM): LRESULT;
begin
  Result := SendMessage(Wnd, Msg, W, L);
end;

function Header_GetItem(Header: HWND; Index: Integer; var Item: THDItem): BOOL;
begin
  Result := Send(Header, HDM_GETITEMW, WPARAM(Index), LPARAM(@Item)) <> 0;
end;

function Header_GetItemCount(Header: HWND): Integer;
begin
  Result := Integer(Send(Header, HDM_GETITEMCOUNT, 0, 0));
end;

function Header_GetItemRect(Header: HWND; iItem: Integer; lprc: PRect): BOOL;
begin
  Result := Send(Header, HDM_GETITEMRECT, WPARAM(iItem), LPARAM(lprc)) <> 0;
end;

function Header_SetImageList(Header: HWND; himl: HIMAGELIST): HIMAGELIST;
begin
  Result := HIMAGELIST(Send(Header, HDM_SETIMAGELIST, 0, LPARAM(himl)));
end;

function Header_GetOrderArray(Header: HWND; iCount: Integer; lpi: PInteger): BOOL;
begin
  Result := Send(Header, HDM_GETORDERARRAY, WPARAM(iCount), LPARAM(lpi)) <> 0;
end;

function Header_SetOrderArray(Header: HWND; iCount: Integer; lpi: PInteger): BOOL;
begin
  Result := Send(Header, HDM_SETORDERARRAY, WPARAM(iCount), LPARAM(lpi)) <> 0;
end;

function ImageList_AddIcon(ImageList: HIMAGELIST; Icon: HICON): Integer;
begin
  Result := ImageList_ReplaceIcon(ImageList, -1, Icon);
end;

function IndexToOverlayMask(Index: Integer): Integer;
begin
  Result := Index shl 8;
end;

function IndexToStateImageMask(I: Longint): Longint;
begin
  Result := I shl 12;
end;

function StateImageMaskToIndex(I: Integer): Longint;
begin
  Result := I shr 12;
end;

function Button_SetElevationRequiredState(Wnd: HWND; fRequired: BOOL): LRESULT;
begin
  Result := Send(Wnd, BCM_SETSHIELD, 0, LPARAM(Ord(Boolean(fRequired))));
end;

function Button_SetImageList(Wnd: HWND; const pbuttonImagelist: TButtonImageList): BOOL;
begin
  Result := Send(Wnd, BCM_SETIMAGELIST, 0, LPARAM(@pbuttonImagelist)) <> 0;
end;

function Button_SetNote(Wnd: HWND; psz: LPCWSTR): BOOL;
begin
  Result := Send(Wnd, BCM_SETNOTE, 0, LPARAM(psz)) <> 0;
end;

function Button_SetNote(Wnd: HWND; const psz: string): BOOL;
begin
  Result := Button_SetNote(Wnd, LPCWSTR(PChar(psz)));
end;

function Button_GetImageList(Wnd: HWND; var pbuttonImagelist: TButtonImageList): BOOL;
begin
  Result := Send(Wnd, BCM_GETIMAGELIST, 0, LPARAM(@pbuttonImagelist)) <> 0;
end;

function Button_GetNoteLength(Wnd: HWND): LRESULT;
begin
  Result := Send(Wnd, BCM_GETNOTELENGTH, 0, 0);
end;

function Button_GetNote(Wnd: HWND; psz: LPCWSTR; var pcc: Integer): BOOL;
begin
  Result := Send(Wnd, BCM_GETNOTE, WPARAM(@pcc), LPARAM(psz)) <> 0;
end;

function Button_GetSplitInfo(Wnd: HWND; var pInfo: TButtonSplitInfo): BOOL;
begin
  Result := Send(Wnd, BCM_GETSPLITINFO, 0, LPARAM(@pInfo)) <> 0;
end;

function TabCtrl_GetItemRect(Wnd: HWND; i: Integer; var prc: TRect): BOOL;
begin
  Result := Send(Wnd, TCM_GETITEMRECT, WPARAM(i), LPARAM(@prc)) <> 0;
end;

function TabCtrl_GetRowCount(Wnd: HWND): Integer;
begin
  Result := Integer(Send(Wnd, TCM_GETROWCOUNT, 0, 0));
end;

function TabCtrl_HitTest(hwndTC: HWND; pinfo: PTCHitTestInfo): Integer;
begin
  Result := Integer(Send(hwndTC, TCM_HITTEST, 0, LPARAM(pinfo)));
end;

function TabCtrl_HitTest(hwndTC: HWND; const pinfo: TTCHitTestInfo): Integer;
begin
  Result := Integer(Send(hwndTC, TCM_HITTEST, 0, LPARAM(@pinfo)));
end;

function TreeView_GetNextItem(Wnd: HWND; hitem: HTreeItem; code: Integer): HTreeItem;
begin
  Result := HTreeItem(Send(Wnd, TVM_GETNEXTITEM, WPARAM(code), LPARAM(hitem)));
end;

function TreeView_Select(Wnd: HWND; hitem: HTreeItem; code: Integer): HTreeItem;
begin
  Result := HTreeItem(Send(Wnd, TVM_SELECTITEM, WPARAM(code), LPARAM(hitem)));
end;

function TreeView_HitTest(Wnd: HWND; var lpht: TTVHitTestInfo): HTreeItem;
begin
  Result := HTreeItem(Send(Wnd, TVM_HITTEST, 0, LPARAM(@lpht)));
end;

function TreeView_SortChildrenCB(Wnd: HWND; const psort: TTVSortCB; recurse: Integer): Bool;
begin
  Result := Send(Wnd, TVM_SORTCHILDRENCB, WPARAM(recurse), LPARAM(@psort)) <> 0;
end;

function TreeView_InsertItem(Wnd: HWND; const lpis: TTVInsertStruct): HTreeItem;
begin
  Result := HTreeItem(Send(Wnd, TVM_INSERTITEMW, 0, LPARAM(@lpis)));
end;

function TreeView_DeleteItem(Wnd: HWND; hitem: HTreeItem): Bool;
begin
  Result := Send(Wnd, TVM_DELETEITEM, 0, LPARAM(hitem)) <> 0;
end;

function TreeView_DeleteAllItems(Wnd: HWND): Bool;
begin
  Result := Send(Wnd, TVM_DELETEITEM, 0, LPARAM(TVI_ROOT)) <> 0;
end;

function TreeView_Expand(Wnd: HWND; hitem: HTreeItem; code: Integer): Bool;
begin
  Result := Send(Wnd, TVM_EXPAND, WPARAM(code), LPARAM(hitem)) <> 0;
end;

function TreeView_GetItemRect(Wnd: HWND; hitem: HTreeItem; var prc: TRect; code: Bool): Bool;
begin
  { The item goes where the rectangle is, which the control fills. }
  PNativeInt(@prc)^ := NativeInt(hitem);
  Result := Send(Wnd, TVM_GETITEMRECT, WPARAM(Ord(Boolean(code))), LPARAM(@prc)) <> 0;
end;

function TreeView_GetCount(Wnd: HWND): UINT;
begin
  Result := UINT(Send(Wnd, TVM_GETCOUNT, 0, 0));
end;

function TreeView_GetIndent(Wnd: HWND): UINT;
begin
  Result := UINT(Send(Wnd, TVM_GETINDENT, 0, 0));
end;

function TreeView_SetIndent(Wnd: HWND; indent: Integer): Bool;
begin
  Result := Send(Wnd, TVM_SETINDENT, WPARAM(indent), 0) <> 0;
end;

function TreeView_SetImageList(Wnd: HWND; himl: HIMAGELIST; iImage: Integer): HIMAGELIST;
begin
  Result := HIMAGELIST(Send(Wnd, TVM_SETIMAGELIST, WPARAM(iImage), LPARAM(himl)));
end;

function TreeView_GetChild(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, hitem, TVGN_CHILD);
end;

function TreeView_GetNextSibling(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, hitem, TVGN_NEXT);
end;

function TreeView_GetPrevSibling(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, hitem, TVGN_PREVIOUS);
end;

function TreeView_GetParent(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, hitem, TVGN_PARENT);
end;

function TreeView_GetFirstVisible(Wnd: HWND): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, nil, TVGN_FIRSTVISIBLE);
end;

function TreeView_GetNextVisible(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, hitem, TVGN_NEXTVISIBLE);
end;

function TreeView_GetPrevVisible(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, hitem, TVGN_PREVIOUSVISIBLE);
end;

function TreeView_GetSelection(Wnd: HWND): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, nil, TVGN_CARET);
end;

function TreeView_GetDropHilite(Wnd: HWND): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, nil, TVGN_DROPHILITE);
end;

function TreeView_GetRoot(Wnd: HWND): HTreeItem;
begin
  Result := TreeView_GetNextItem(Wnd, nil, TVGN_ROOT);
end;

function TreeView_SelectItem(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_Select(Wnd, hitem, TVGN_CARET);
end;

function TreeView_SelectDropTarget(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_Select(Wnd, hitem, TVGN_DROPHILITE);
end;

function TreeView_SelectSetFirstVisible(Wnd: HWND; hitem: HTreeItem): HTreeItem;
begin
  Result := TreeView_Select(Wnd, hitem, TVGN_FIRSTVISIBLE);
end;

function TreeView_GetItem(Wnd: HWND; var pitem: TTVItem): Bool;
begin
  Result := Send(Wnd, TVM_GETITEMW, 0, LPARAM(@pitem)) <> 0;
end;

function TreeView_SetItem(Wnd: HWND; const pitem: TTVItem): Bool;
begin
  Result := Send(Wnd, TVM_SETITEMW, 0, LPARAM(@pitem)) <> 0;
end;

function TreeView_SetItem(Wnd: HWND; const pitem: TTVItemEx): Bool;
begin
  Result := Send(Wnd, TVM_SETITEMW, 0, LPARAM(@pitem)) <> 0;
end;

function TreeView_EditLabel(Wnd: HWND; hitem: HTreeItem): HWND;
begin
  Result := HWND(Send(Wnd, TVM_EDITLABELW, 0, LPARAM(hitem)));
end;

function TreeView_GetEditControl(Wnd: HWND): HWND;
begin
  Result := HWND(Send(Wnd, TVM_GETEDITCONTROL, 0, 0));
end;

function TreeView_CreateDragImage(Wnd: HWND; hitem: HTreeItem): HIMAGELIST;
begin
  Result := HIMAGELIST(Send(Wnd, TVM_CREATEDRAGIMAGE, 0, LPARAM(hitem)));
end;

function TreeView_EnsureVisible(Wnd: HWND; hitem: HTreeItem): Bool;
begin
  Result := Send(Wnd, TVM_ENSUREVISIBLE, 0, LPARAM(hitem)) <> 0;
end;

function TreeView_EndEditLabelNow(Wnd: HWND; fCancel: Bool): Bool;
begin
  Result := Send(Wnd, TVM_ENDEDITLABELNOW, WPARAM(Ord(Boolean(fCancel))), 0) <> 0;
end;

function TreeView_SetBkColor(Wnd: HWND; clr: COLORREF): COLORREF;
begin
  Result := COLORREF(Send(Wnd, TVM_SETBKCOLOR, 0, LPARAM(clr)));
end;

function TreeView_SetTextColor(Wnd: HWND; clr: COLORREF): COLORREF;
begin
  Result := COLORREF(Send(Wnd, TVM_SETTEXTCOLOR, 0, LPARAM(clr)));
end;

function TreeView_GetItemState(hwndTV: HWND; hti: HTreeItem; mask: UINT): UINT;
begin
  Result := UINT(Send(hwndTV, TVM_GETITEMSTATE, WPARAM(hti), LPARAM(mask)));
end;

function TreeView_SetItemState(hwndTV: HWND; hti: HTreeItem; State, Mask: UINT): UINT;
var
  Item: TTVItem;
begin
  FillChar(Item, SizeOf(Item), 0);
  Item.mask := TVIF_STATE;
  Item.hItem := hti;
  Item.stateMask := Mask;
  Item.state := State;
  Result := UINT(Send(hwndTV, TVM_SETITEMW, 0, LPARAM(@Item)));
end;

function TreeView_SetExtendedStyle(Wnd: HWND; dw: DWORD; mask: UINT): UINT;
begin
  Result := UINT(Send(Wnd, TVM_SETEXTENDEDSTYLE, WPARAM(mask), LPARAM(dw)));
end;

function ListView_SetBkColor(Wnd: HWND; clrBk: TColorRef): Bool;
begin
  Result := Send(Wnd, LVM_SETBKCOLOR, 0, LPARAM(clrBk)) <> 0;
end;

function ListView_SetImageList(Wnd: HWND; himl: HIMAGELIST; iImageList: Integer): HIMAGELIST;
begin
  Result := HIMAGELIST(Send(Wnd, LVM_SETIMAGELIST, WPARAM(iImageList), LPARAM(himl)));
end;

function ListView_GetItemCount(Wnd: HWND): Integer;
begin
  Result := Integer(Send(Wnd, LVM_GETITEMCOUNT, 0, 0));
end;

function ListView_GetItem(Wnd: HWND; var pItem: TLVItem): Bool;
begin
  Result := Send(Wnd, LVM_GETITEMW, 0, LPARAM(@pItem)) <> 0;
end;

function ListView_SetItem(Wnd: HWND; const pItem: TLVItem): Bool;
begin
  Result := Send(Wnd, LVM_SETITEMW, 0, LPARAM(@pItem)) <> 0;
end;

function ListView_InsertItem(Wnd: HWND; const pItem: TLVItem): Integer;
begin
  Result := Integer(Send(Wnd, LVM_INSERTITEMW, 0, LPARAM(@pItem)));
end;

function ListView_DeleteItem(Wnd: HWND; i: Integer): Bool;
begin
  Result := Send(Wnd, LVM_DELETEITEM, WPARAM(i), 0) <> 0;
end;

function ListView_DeleteAllItems(Wnd: HWND): Bool;
begin
  Result := Send(Wnd, LVM_DELETEALLITEMS, 0, 0) <> 0;
end;

function ListView_GetNextItem(Wnd: HWND; iStart: Integer; Flags: UINT): Integer;
begin
  Result := Integer(Send(Wnd, LVM_GETNEXTITEM, WPARAM(iStart), LPARAM(Flags and $FFFF)));
end;

function ListView_FindItem(Wnd: HWND; iStart: Integer; const plvfi: TLVFindInfo): Integer;
begin
  Result := Integer(Send(Wnd, LVM_FINDITEMW, WPARAM(iStart), LPARAM(@plvfi)));
end;

function ListView_GetItemRect(Wnd: HWND; i: Integer; var prc: TRect; Code: Integer): Bool;
begin
  { The part of the item asked for goes where the rectangle is, which the control fills. }
  prc.Left := Code;
  Result := Send(Wnd, LVM_GETITEMRECT, WPARAM(i), LPARAM(@prc)) <> 0;
end;

function ListView_GetItemPosition(hwndLV: HWND; i: Integer; var ppt: TPoint): Bool;
begin
  Result := Send(hwndLV, LVM_GETITEMPOSITION, WPARAM(i), LPARAM(@ppt)) <> 0;
end;

function ListView_GetStringWidth(hwndLV: HWND; psz: LPCWSTR): Integer;
begin
  Result := Integer(Send(hwndLV, LVM_GETSTRINGWIDTHW, 0, LPARAM(psz)));
end;

function ListView_HitTest(hwndLV: HWND; var pinfo: TLVHitTestInfo): Integer;
begin
  Result := Integer(Send(hwndLV, LVM_HITTEST, 0, LPARAM(@pinfo)));
end;

function ListView_EnsureVisible(hwndLV: HWND; i: Integer; fPartialOK: Bool): Bool;
begin
  Result := Send(hwndLV, LVM_ENSUREVISIBLE, WPARAM(i), LPARAM(Ord(Boolean(fPartialOK)))) <> 0;
end;

function ListView_Scroll(hwndLV: HWND; DX, DY: Integer): Bool;
begin
  Result := Send(hwndLV, LVM_SCROLL, WPARAM(DX), LPARAM(DY)) <> 0;
end;

function ListView_RedrawItems(hwndLV: HWND; iFirst, iLast: Integer): Bool;
begin
  Result := Send(hwndLV, LVM_REDRAWITEMS, WPARAM(iFirst), LPARAM(iLast)) <> 0;
end;

function ListView_Arrange(hwndLV: HWND; Code: UINT): Bool;
begin
  Result := Send(hwndLV, LVM_ARRANGE, WPARAM(Code), 0) <> 0;
end;

function ListView_EditLabel(hwndLV: HWND; i: Integer): HWND;
begin
  Result := HWND(Send(hwndLV, LVM_EDITLABELW, WPARAM(i), 0));
end;

function ListView_GetEditControl(hwndLV: HWND): HWND;
begin
  Result := HWND(Send(hwndLV, LVM_GETEDITCONTROL, 0, 0));
end;

function ListView_InsertColumn(Wnd: HWND; iCol: Integer; const pcol: TLVColumn): Integer;
begin
  Result := Integer(Send(Wnd, LVM_INSERTCOLUMNW, WPARAM(iCol), LPARAM(@pcol)));
end;

function ListView_DeleteColumn(Wnd: HWND; iCol: Integer): Bool;
begin
  Result := Send(Wnd, LVM_DELETECOLUMN, WPARAM(iCol), 0) <> 0;
end;

function ListView_SetColumn(Wnd: HWND; iCol: Integer; const pcol: TLVColumn): Bool;
begin
  Result := Send(Wnd, LVM_SETCOLUMNW, WPARAM(iCol), LPARAM(@pcol)) <> 0;
end;

function ListView_GetColumnWidth(Wnd: HWND; iCol: Integer): Integer;
begin
  Result := Integer(Send(Wnd, LVM_GETCOLUMNWIDTH, WPARAM(iCol), 0));
end;

function ListView_SetColumnWidth(Wnd: HWND; iCol: Integer; cx: Integer): Bool;
begin
  { MAKELPARAM(cx, 0): LVSCW_AUTOSIZE and LVSCW_AUTOSIZE_USEHEADER, negative, in the low word. }
  Result := Send(Wnd, LVM_SETCOLUMNWIDTH, WPARAM(iCol), LPARAM(cx and $FFFF)) <> 0;
end;

function ListView_CreateDragImage(Wnd: HWND; i: Integer; const lpptUpLeft: TPoint): HIMAGELIST;
begin
  Result := HIMAGELIST(Send(Wnd, LVM_CREATEDRAGIMAGE, WPARAM(i), LPARAM(@lpptUpLeft)));
end;

function ListView_GetViewRect(Wnd: HWND; var prc: TRect): Bool;
begin
  Result := Send(Wnd, LVM_GETVIEWRECT, 0, LPARAM(@prc)) <> 0;
end;

function ListView_SetTextColor(Wnd: HWND; clrText: TColorRef): Bool;
begin
  Result := Send(Wnd, LVM_SETTEXTCOLOR, 0, LPARAM(clrText)) <> 0;
end;

function ListView_SetTextBkColor(Wnd: HWND; clrTextBk: TColorRef): Bool;
begin
  Result := Send(Wnd, LVM_SETTEXTBKCOLOR, 0, LPARAM(clrTextBk)) <> 0;
end;

function ListView_GetTopIndex(hwndLV: HWND): Integer;
begin
  Result := Integer(Send(hwndLV, LVM_GETTOPINDEX, 0, 0));
end;

function ListView_GetCountPerPage(hwndLV: HWND): Integer;
begin
  Result := Integer(Send(hwndLV, LVM_GETCOUNTPERPAGE, 0, 0));
end;

function ListView_GetOrigin(hwndLV: HWND; var ppt: TPoint): Bool;
begin
  Result := Send(hwndLV, LVM_GETORIGIN, 0, LPARAM(@ppt)) <> 0;
end;

function ListView_Update(hwndLV: HWND; i: Integer): Bool;
begin
  Result := Send(hwndLV, LVM_UPDATE, WPARAM(i), 0) <> 0;
end;

function ListView_SetItemState(hwndLV: HWND; i: Integer; data, mask: UINT): Bool;
var
  Item: TLVItem;
begin
  FillChar(Item, SizeOf(Item), 0);
  Item.stateMask := mask;
  Item.state := data;
  Result := Send(hwndLV, LVM_SETITEMSTATE, WPARAM(i), LPARAM(@Item)) <> 0;
end;

function ListView_GetItemState(hwndLV: HWND; i, mask: Integer): Integer;
begin
  Result := Integer(Send(hwndLV, LVM_GETITEMSTATE, WPARAM(i), LPARAM(mask)));
end;

function ListView_GetCheckState(hwndLV: HWND; i: Integer): UINT;
begin
  Result := (UINT(ListView_GetItemState(hwndLV, i, LVIS_STATEIMAGEMASK)) shr 12) - 1;
end;

procedure ListView_SetCheckState(hwndLV: HWND; i: Integer; Checked: Boolean);
begin
  if Checked then
    ListView_SetItemState(hwndLV, i, IndexToStateImageMask(2), LVIS_STATEIMAGEMASK)
  else
    ListView_SetItemState(hwndLV, i, IndexToStateImageMask(1), LVIS_STATEIMAGEMASK);
end;

function ListView_SetItemText(hwndLV: HWND; i, iSubItem: Integer; pszText: LPWSTR): Bool;
var
  Item: TLVItem;
begin
  FillChar(Item, SizeOf(Item), 0);
  Item.iSubItem := iSubItem;
  Item.pszText := pszText;
  Result := Send(hwndLV, LVM_SETITEMTEXTW, WPARAM(i), LPARAM(@Item)) <> 0;
end;

function ListView_GetItemText(hwndLV: HWND; i, iSubItem: Integer; pszText: LPWSTR; cchTextMax: Integer): Integer;
var
  Item: TLVItem;
begin
  FillChar(Item, SizeOf(Item), 0);
  Item.iSubItem := iSubItem;
  Item.pszText := pszText;
  Item.cchTextMax := cchTextMax;
  Result := Integer(Send(hwndLV, LVM_GETITEMTEXTW, WPARAM(i), LPARAM(@Item)));
end;

function ListView_GetHeader(Wnd: HWND): HWND;
begin
  Result := HWND(Send(Wnd, LVM_GETHEADER, 0, 0));
end;

procedure ListView_SetItemCount(hwndLV: HWND; cItems: Integer);
begin
  Send(hwndLV, LVM_SETITEMCOUNT, WPARAM(cItems), 0);
end;

procedure ListView_SetItemCountEx(hwndLV: HWND; cItems: Integer; dwFlags: DWORD);
begin
  Send(hwndLV, LVM_SETITEMCOUNT, WPARAM(cItems), LPARAM(dwFlags));
end;

function ListView_SortItems(hwndLV: HWND; pfnCompare: TLVCompare; lPrm: LPARAM): Bool;
begin
  Result := Send(hwndLV, LVM_SORTITEMS, WPARAM(lPrm), LPARAM(pfnCompare)) <> 0;
end;

procedure ListView_SetItemPosition32(hwndLV: HWND; i, x, y: Integer);
var
  Position: TPoint;
begin
  Position.X := x;
  Position.Y := y;
  Send(hwndLV, LVM_SETITEMPOSITION32, WPARAM(i), LPARAM(@Position));
end;

function ListView_GetSelectedCount(hwndLV: HWND): UINT;
begin
  Result := UINT(Send(hwndLV, LVM_GETSELECTEDCOUNT, 0, 0));
end;

function ListView_GetISearchString(hwndLV: HWND; lpsz: LPWSTR): Bool;
begin
  Result := Send(hwndLV, LVM_GETISEARCHSTRINGW, 0, LPARAM(lpsz)) <> 0;
end;

function ListView_SetExtendedListViewStyle(hwndLV: HWND; dw: DWORD): BOOL;
begin
  Result := Send(hwndLV, LVM_SETEXTENDEDLISTVIEWSTYLE, 0, LPARAM(dw)) <> 0;
end;

function ListView_SetColumnOrderArray(hwndLV: HWND; iCount: Integer; pi: PInteger): BOOL;
begin
  Result := Send(hwndLV, LVM_SETCOLUMNORDERARRAY, WPARAM(iCount), LPARAM(pi)) <> 0;
end;

function ListView_GetColumnOrderArray(hwndLV: HWND; iCount: Integer; pi: PInteger): BOOL;
begin
  Result := Send(hwndLV, LVM_GETCOLUMNORDERARRAY, WPARAM(iCount), LPARAM(pi)) <> 0;
end;

function ListView_SetHoverTime(hwndLV: HWND; dwHoverTimeMs: DWORD): DWORD;
begin
  Result := DWORD(Send(hwndLV, LVM_SETHOVERTIME, 0, LPARAM(dwHoverTimeMs)));
end;

function ListView_GetHoverTime(hwndLV: HWND): Integer;
begin
  Result := Integer(Send(hwndLV, LVM_GETHOVERTIME, 0, 0));
end;

function ListView_SetWorkAreas(hwndLV: HWND; nWorkAreas: Integer; prc: PRect): BOOL;
begin
  Result := Send(hwndLV, LVM_SETWORKAREAS, WPARAM(nWorkAreas), LPARAM(prc)) <> 0;
end;

function ListView_SetView(Wnd: HWND; iView: Integer): Integer;
begin
  Result := Integer(Send(Wnd, LVM_SETVIEW, WPARAM(iView), 0));
end;

function ListView_InsertGroup(Wnd: HWND; index: Integer; const pgrp: TLVGroup): Integer;
begin
  Result := Integer(Send(Wnd, LVM_INSERTGROUP, WPARAM(index), LPARAM(@pgrp)));
end;

function ListView_RemoveGroup(Wnd: HWND; iGroupId: Integer): Integer;
begin
  Result := Integer(Send(Wnd, LVM_REMOVEGROUP, WPARAM(iGroupId), 0));
end;

function ListView_GetGroupState(Wnd: HWND; dwGroupId, dwMask: UINT): Integer;
begin
  Result := Integer(Send(Wnd, LVM_GETGROUPSTATE, WPARAM(dwGroupId), LPARAM(dwMask)));
end;

function ListView_EnableGroupView(Wnd: HWND; fEnable: BOOL): Integer;
begin
  Result := Integer(Send(Wnd, LVM_ENABLEGROUPVIEW, WPARAM(Ord(Boolean(fEnable))), 0));
end;

function ListView_SetTileViewInfo(Wnd: HWND; const ptvi: TLVTileViewInfo): Integer;
begin
  Result := Integer(Send(Wnd, LVM_SETTILEVIEWINFO, 0, LPARAM(@ptvi)));
end;

function ListView_SetTileInfo(Wnd: HWND; const pti: TLVTileInfo): Integer;
begin
  Result := Integer(Send(Wnd, LVM_SETTILEINFO, 0, LPARAM(@pti)));
end;

function MonthCal_SetCurSel(hmc: HWND; const pst: TSystemTime): BOOL;
begin
  Result := Send(hmc, MCM_SETCURSEL, 0, LPARAM(@pst)) <> 0;
end;

function MonthCal_SetMaxSelCount(hmc: HWND; n: UINT): BOOL;
begin
  Result := Send(hmc, MCM_SETMAXSELCOUNT, WPARAM(n), 0) <> 0;
end;

function MonthCal_SetSelRange(hmc: HWND; rgst: PSystemTime): BOOL;
begin
  Result := Send(hmc, MCM_SETSELRANGE, 0, LPARAM(rgst)) <> 0;
end;

function MonthCal_SetRange(hmc: HWND; gdtr: DWORD; rgst: PSystemTime): BOOL;
begin
  Result := Send(hmc, MCM_SETRANGE, WPARAM(gdtr), LPARAM(rgst)) <> 0;
end;

function MonthCal_GetMinReqRect(hmc: HWND; var prc: TRect): BOOL;
begin
  Result := Send(hmc, MCM_GETMINREQRECT, 0, LPARAM(@prc)) <> 0;
end;

function MonthCal_SetColor(hmc: HWND; iColor: Integer; clr: TColorRef): TColorRef;
begin
  Result := TColorRef(Send(hmc, MCM_SETCOLOR, WPARAM(iColor), LPARAM(clr)));
end;

function MonthCal_SetFirstDayOfWeek(hmc: HWND; iDay: Integer): Integer;
begin
  Result := Integer(Send(hmc, MCM_SETFIRSTDAYOFWEEK, 0, LPARAM(iDay)));
end;

function MonthCal_SetMonthDelta(hmc: HWND; n: Integer): Integer;
begin
  Result := Integer(Send(hmc, MCM_SETMONTHDELTA, WPARAM(n), 0));
end;

function DateTime_SetSystemTime(hdp: HWND; gd: DWORD; const pst: TSystemTime): BOOL;
begin
  Result := Send(hdp, DTM_SETSYSTEMTIME, WPARAM(gd), LPARAM(@pst)) <> 0;
end;

function DateTime_SetRange(hdp: HWND; gdtr: DWORD; rgst: PSystemTime): BOOL;
begin
  Result := Send(hdp, DTM_SETRANGE, WPARAM(gdtr), LPARAM(rgst)) <> 0;
end;

function DateTime_SetFormat(hdp: HWND; sz: LPWSTR): BOOL;
begin
  Result := Send(hdp, DTM_SETFORMATW, 0, LPARAM(sz)) <> 0;
end;

function DateTime_SetFormat(hdp: HWND; const sz: string): BOOL;
begin
  Result := DateTime_SetFormat(hdp, LPWSTR(PChar(sz)));
end;

function DateTime_SetMonthCalColor(hdp: HWND; iColor: DWORD; clr: TColorRef): TColorRef;
begin
  Result := TColorRef(Send(hdp, DTM_SETMCCOLOR, WPARAM(iColor), LPARAM(clr)));
end;

function DateTime_GetMonthCal(hdp: HWND): HWND;
begin
  Result := HWND(Send(hdp, DTM_GETMONTHCAL, 0, 0));
end;

procedure DateTime_GetDateTimePickerInfo(hdp: HWND; var pdtpi: TDateTimePickerInfo);
begin
  Send(hdp, DTM_GETDATETIMEPICKERINFO, 0, LPARAM(@pdtpi));
end;
