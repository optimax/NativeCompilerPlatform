program OleInterfaces;

{ Winapi.ActiveX's OLE interfaces and records (TO-DO-PAS "Compile VCL: COM's Interfaces in Winapi.ActiveX"): the records'
  sizes and fields' offsets as Delphi lays them out, and an object implementing IDropTarget, IDataObject and IPropertyBag
  called through them, an OleVariant given to IPropertyBag.Write as a const parameter, and ole32's routines that take
  them. Its expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Types, System.Variants, Winapi.Windows, Winapi.ActiveX;

type
  TOle = class(TInterfacedObject, IDropTarget, IDataObject, IPropertyBag)
    Log: string;
    Saved: OleVariant;
    { IDropTarget }
    function DragEnter(const dataObj: IDataObject; grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult; stdcall;
    function DragOver(grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult; stdcall;
    function DragLeave: HResult; stdcall;
    function Drop(const dataObj: IDataObject; grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult; stdcall;
    { IDataObject }
    function GetData(const formatetcIn: TFormatEtc; out medium: TStgMedium): HResult; stdcall;
    function GetDataHere(const formatetc: TFormatEtc; out medium: TStgMedium): HResult; stdcall;
    function QueryGetData(const formatetc: TFormatEtc): HResult; stdcall;
    function GetCanonicalFormatEtc(const formatetc: TFormatEtc; out formatetcOut: TFormatEtc): HResult; stdcall;
    function SetData(const formatetc: TFormatEtc; var medium: TStgMedium; fRelease: BOOL): HResult; stdcall;
    function EnumFormatEtc(dwDirection: Longint; out enumFormatEtc: IEnumFormatEtc): HResult; stdcall;
    function DAdvise(const formatetc: TFormatEtc; advf: Longint; const advSink: IAdviseSink; out dwConnection: Longint): HResult; stdcall;
    function DUnadvise(dwConnection: Longint): HResult; stdcall;
    function EnumDAdvise(out enumAdvise: IEnumStatData): HResult; stdcall;
    { IPropertyBag }
    function Read(pszPropName: POleStr; var pvar: OleVariant; const pErrorLog: IErrorLog): HResult; stdcall;
    function Write(pszPropName: POleStr; const pvar: OleVariant): HResult; stdcall;
  end;

function TOle.DragEnter(const dataObj: IDataObject; grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult;
var
  F: TFormatEtc;
begin
  F.cfFormat := CF_TEXT;
  F.ptd := nil;
  F.dwAspect := DVASPECT_CONTENT;
  F.lindex := -1;
  F.tymed := TYMED_HGLOBAL;
  Log := Log + Format('enter %d %d,%d %d, text %d; ', [grfKeyState, pt.X, pt.Y, dwEffect, dataObj.QueryGetData(F)]);
  dwEffect := DROPEFFECT_COPY;
  Result := S_OK;
end;

function TOle.DragOver(grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult;
begin
  Log := Log + Format('over %d %d,%d; ', [grfKeyState, pt.X, pt.Y]);
  dwEffect := DROPEFFECT_MOVE;
  Result := S_OK;
end;

function TOle.DragLeave: HResult;
begin
  Log := Log + 'leave; ';
  Result := S_OK;
end;

function TOle.Drop(const dataObj: IDataObject; grfKeyState: Longint; pt: TPoint; var dwEffect: Longint): HResult;
begin
  Log := Log + Format('drop %d,%d; ', [pt.X, pt.Y]);
  dwEffect := DROPEFFECT_NONE;
  Result := S_FALSE;
end;

function TOle.GetData(const formatetcIn: TFormatEtc; out medium: TStgMedium): HResult;
begin
  medium.tymed := formatetcIn.tymed;
  medium.hGlobal := 1234;
  medium.unkForRelease := nil;
  Result := S_OK;
end;

function TOle.GetDataHere(const formatetc: TFormatEtc; out medium: TStgMedium): HResult;
begin
  Result := E_NOTIMPL;
end;

function TOle.QueryGetData(const formatetc: TFormatEtc): HResult;
begin
  if (formatetc.cfFormat = CF_TEXT) and (formatetc.tymed = TYMED_HGLOBAL) then
    Result := S_OK
  else
    Result := DV_E_FORMATETC;
end;

function TOle.GetCanonicalFormatEtc(const formatetc: TFormatEtc; out formatetcOut: TFormatEtc): HResult;
begin
  formatetcOut := formatetc;
  formatetcOut.ptd := nil;
  Result := DATA_S_SAMEFORMATETC;
end;

function TOle.SetData(const formatetc: TFormatEtc; var medium: TStgMedium; fRelease: BOOL): HResult;
begin
  Log := Log + Format('set %d %d %s; ', [formatetc.cfFormat, medium.tymed, BoolToStr(fRelease, True)]);
  Result := S_OK;
end;

function TOle.EnumFormatEtc(dwDirection: Longint; out enumFormatEtc: IEnumFormatEtc): HResult;
begin
  enumFormatEtc := nil;
  Result := E_NOTIMPL;
end;

function TOle.DAdvise(const formatetc: TFormatEtc; advf: Longint; const advSink: IAdviseSink; out dwConnection: Longint): HResult;
begin
  dwConnection := 0;
  Result := OLE_E_ADVISENOTSUPPORTED;
end;

function TOle.DUnadvise(dwConnection: Longint): HResult;
begin
  Result := OLE_E_ADVISENOTSUPPORTED;
end;

function TOle.EnumDAdvise(out enumAdvise: IEnumStatData): HResult;
begin
  enumAdvise := nil;
  Result := OLE_E_ADVISENOTSUPPORTED;
end;

function TOle.Read(pszPropName: POleStr; var pvar: OleVariant; const pErrorLog: IErrorLog): HResult;
begin
  Log := Log + 'read ' + string(pszPropName) + '; ';
  pvar := Saved;
  Result := S_OK;
end;

function TOle.Write(pszPropName: POleStr; const pvar: OleVariant): HResult;
begin
  Log := Log + 'write ' + string(pszPropName) + ' ' + string(pvar) + '; ';
  Saved := pvar;
  Result := S_OK;
end;

var
  Ole: TOle;
  Target: IDropTarget;
  Data: IDataObject;
  Bag: IPropertyBag;
  F, G: TFormatEtc;
  M: TStgMedium;
  Effect: Longint;
  V: OleVariant;
  S: TStatData;
  Verb: TOleVerb;
  Spec: TPropSpec;
  P: TPropVariant;
  PS: TStatPropStg;
  PSS: TStatPropSetStg;
  B2: TPropBag2;
  D: TDVTargetDevice;
  E: TExcepInfo;

function Off(Field, Base: Pointer): NativeInt;
begin
  Result := NativeInt(Field) - NativeInt(Base);
end;

begin
  Writeln('TFormatEtc ', SizeOf(TFormatEtc), ' ', Off(@F.ptd, @F), ' ', Off(@F.dwAspect, @F), ' ', Off(@F.lindex, @F), ' ', Off(@F.tymed, @F));
  Writeln('TStgMedium ', SizeOf(TStgMedium), ' ', Off(@M.hGlobal, @M), ' ', Off(@M.unkForRelease, @M), ' ', Off(@M.lpszFileName, @M));
  Writeln('TStatData ', SizeOf(TStatData), ' ', Off(@S.advf, @S), ' ', Off(@S.advSink, @S), ' ', Off(@S.dwConnection, @S));
  Writeln('TOleVerb ', SizeOf(TOleVerb), ' ', Off(@Verb.lpszVerbName, @Verb), ' ', Off(@Verb.fuFlags, @Verb), ' ', Off(@Verb.grfAttribs, @Verb));
  Writeln('TPropSpec ', SizeOf(TPropSpec), ' ', Off(@Spec.propid, @Spec), ' ', Off(@Spec.lpwstr, @Spec));
  Writeln('TPropVariant ', SizeOf(TPropVariant), ' ', Off(@P.lVal, @P), ' ', Off(@P.dblVal, @P), ' ', Off(@P.bstrVal, @P), ' ', Off(@P.filetime, @P));
  Writeln('TStatPropStg ', SizeOf(TStatPropStg), ' ', Off(@PS.propid, @PS), ' ', Off(@PS.vt, @PS));
  Writeln('TStatPropSetStg ', SizeOf(TStatPropSetStg), ' ', Off(@PSS.clsid, @PSS), ' ', Off(@PSS.grfFlags, @PSS), ' ', Off(@PSS.mtime, @PSS), ' ', Off(@PSS.dwOSVersion, @PSS));
  Writeln('TPropBag2 ', SizeOf(TPropBag2), ' ', Off(@B2.vt, @B2), ' ', Off(@B2.cfType, @B2), ' ', Off(@B2.dwHint, @B2), ' ', Off(@B2.pstrName, @B2), ' ', Off(@B2.clsid, @B2));
  Writeln('TDVTargetDevice ', SizeOf(TDVTargetDevice), ' ', Off(@D.tdDriverNameOffset, @D), ' ', Off(@D.tdData, @D));
  Writeln('TExcepInfo ', SizeOf(TExcepInfo), ' ', Off(@E.bstrSource, @E), ' ', Off(@E.dwHelpContext, @E), ' ', Off(@E.scode, @E));
  Writeln(GUIDToString(IDataObject), ' ', GUIDToString(IDropTarget), ' ', GUIDToString(IStorage), ' ', GUIDToString(IServiceProvider));

  Ole := TOle.Create;
  Target := Ole;
  Data := Ole;
  Bag := Ole;
  Effect := DROPEFFECT_COPY or DROPEFFECT_MOVE;
  Writeln(Target.DragEnter(Data, MK_LBUTTON, Point(10, 20), Effect), ' ', Effect);
  Writeln(Target.DragOver(MK_LBUTTON or MK_SHIFT, Point(11, 21), Effect), ' ', Effect);
  Writeln(Target.Drop(Data, 0, Point(12, 22), Effect), ' ', Effect);
  Writeln(Target.DragLeave);

  F.cfFormat := CF_UNICODETEXT;
  F.ptd := nil;
  F.dwAspect := DVASPECT_CONTENT;
  F.lindex := -1;
  F.tymed := TYMED_HGLOBAL;
  Writeln('query ', Data.QueryGetData(F) = S_OK, ' ', Data.GetData(F, M), ' ', M.tymed, ' ', M.hGlobal);
  Writeln('canonical ', Data.GetCanonicalFormatEtc(F, G), ' ', G.cfFormat, ' ', G.lindex);
  Writeln('set ', Data.SetData(F, M, True));
  Writeln('advise ', IntToHex(Data.DAdvise(F, 0, nil, Effect), 8), ' ', Effect);

  V := 'Hello';
  Writeln('write ', Bag.Write('Greeting', V));
  V := Unassigned;
  Writeln('read ', Bag.Read('Greeting', V, nil), ' ', string(V));
  Writeln(Trim(Ole.Log));

  Writeln('ole ', OleInitialize(nil));
  Writeln('current clipboard ', OleIsCurrentClipboard(Data));
  Writeln('revoke ', IntToHex(RevokeDragDrop(0), 8));
  M.tymed := TYMED_NULL;
  M.unkForRelease := nil;
  ReleaseStgMedium(M);
  Writeln('released ', M.tymed);
  OleUninitialize;
  Target := nil;
  Data := nil;
  Bag := nil;
end.

(* Output:
TFormatEtc 32 8 16 20 24
TStgMedium 24 8 16 8
TStatData 56 32 40 48
TOleVerb 24 8 16 20
TPropSpec 16 8 8
TPropVariant 24 8 8 8 8
TStatPropStg 16 8 12
TStatPropSetStg 64 16 32 36 60
TPropBag2 40 4 6 8 16 24
TDVTargetDevice 16 4 12
TExcepInfo 64 8 32 56
{0000010E-0000-0000-C000-000000000046} {00000122-0000-0000-C000-000000000046} {0000000B-0000-0000-C000-000000000046} {6D5140C1-7436-11CE-8034-00AA006009FA}
0 1
0 2
1 0
0
query FALSE 0 1 1234
canonical 262448 13 -1
set 0
advise 80040003 0
write 0
read 0 Hello
enter 1 10,20 3, text 0; over 5 11,21; drop 12,22; leave; set 13 1 True; write Greeting Hello; read Greeting;
ole 0
current clipboard 1
revoke 80040102
released 0
*)
