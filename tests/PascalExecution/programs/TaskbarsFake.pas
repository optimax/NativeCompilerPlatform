unit TaskbarsFake;

{ The test Taskbars' fake of Windows' taskbar list (TO-DO-PAS "Compile VCL: System.Win.TaskbarCore and
  System.Win.Taskbar"): a class factory registered for CLSID_TaskbarList in the process (CoRegisterClassObject), so that
  System.Win.Taskbar's TWinTaskbar makes this object, which writes each call with its arguments and returns Answer, or
  E_FAIL for the method named by FailOn. Level, when the object is made, says which of the four interfaces it gives (1,
  3 or 4): its class lists all four, and its own QueryInterface refuses the others, which the COM tables and Supports of
  a COM reference ask, as Delphi's (TO-DO-PAS "Native Pascal: A Class's Own QueryInterface Asked Through Its
  Interfaces"). Its methods, CoRegisterClassObject and REGCLS_MULTIPLEUSE are Winapi.ShlObj's and Winapi.ActiveX's as
  Delphi's declare them, ThumbBarAddButtons' buttons a PThumbButton and SetTabActive's flags an Integer (TO-DO-PAS
  "Compile VCL: The Taskbar's Windows Declarations as Delphi's"). RevokeFake revokes the registration with
  CoRevokeClassObject (TO-DO-PAS "Compile VCL: Winapi.ActiveX's CoRevokeClassObject"); ole32 answers S_OK to a cookie it
  never gave as well, so only the revocation of its own cookie is shown. }

interface

uses
  System.SysUtils, System.Types, Winapi.Windows, Winapi.ActiveX, Winapi.CommCtrl, Winapi.ShlObj;

type
  TFakeTaskbar = class(TInterfacedObject, ITaskbarList, ITaskbarList2, ITaskbarList3, ITaskbarList4)
  private
    FLevel: Integer;
  public
    constructor Create;
    function QueryInterface(const IID: TGUID; out Obj): HResult; stdcall;
    function HrInit: HRESULT; stdcall;
    function AddTab(hwnd: HWND): HRESULT; stdcall;
    function DeleteTab(hwnd: HWND): HRESULT; stdcall;
    function ActivateTab(hwnd: HWND): HRESULT; stdcall;
    function SetActiveAlt(hwnd: HWND): HRESULT; stdcall;
    function MarkFullscreenWindow(hwnd: HWND; fFullscreen: BOOL): HRESULT; stdcall;
    function SetProgressValue(hwnd: HWND; ullCompleted: UInt64; ullTotal: UInt64): HRESULT; stdcall;
    function SetProgressState(hwnd: HWND; tbpFlags: Integer): HRESULT; stdcall;
    function RegisterTab(hwndTab: HWND; hwndMDI: HWND): HRESULT; stdcall;
    function UnregisterTab(hwndTab: HWND): HRESULT; stdcall;
    function SetTabOrder(hwndTab: HWND; hwndInsertBefore: HWND): HRESULT; stdcall;
    function SetTabActive(hwndTab: HWND; hwndMDI: HWND; tbatFlags: Integer): HRESULT; stdcall;
    function ThumbBarAddButtons(hwnd: HWND; cButtons: Cardinal; pButton: PThumbButton): HRESULT; stdcall;
    function ThumbBarUpdateButtons(hwnd: HWND; cButtons: Cardinal; pButton: PThumbButton): HRESULT; stdcall;
    function ThumbBarSetImageList(hwnd: HWND; himl: HIMAGELIST): HRESULT; stdcall;
    function SetOverlayIcon(hwnd: HWND; hIcon: HICON; pszDescription: PWideChar): HRESULT; stdcall;
    function SetThumbnailTooltip(hwnd: HWND; pszTip: PWideChar): HRESULT; stdcall;
    function SetThumbnailClip(hwnd: HWND; prcClip: PRect): HRESULT; stdcall;
    function SetTabProperties(hwndTab: HWND; stpFlags: Integer): HRESULT; stdcall;
  end;

  TFakeFactory = class(TInterfacedObject, IClassFactory)
  public
    function CreateInstance(const unkOuter: IUnknown; const iid: TIID; out obj): HResult; stdcall;
    function LockServer(fLock: BOOL): HResult; stdcall;
  end;

var
  Answer: HRESULT = S_OK;
  FailOn: string = '';
  Level: Integer = 4;

procedure Log(const S: string);
procedure RegisterFake;
procedure RevokeFake;

implementation

var
  Cookie: Longint;

procedure Log(const S: string);
begin
  WriteLn('  ', S);
end;

function Given(const Name: string): HRESULT;
begin
  if Name = FailOn then
    Result := E_FAIL
  else
    Result := Answer;
end;

procedure RegisterFake;
begin
  WriteLn('registered: ', CoRegisterClassObject(CLSID_TaskbarList, TFakeFactory.Create, CLSCTX_INPROC_SERVER or CLSCTX_LOCAL_SERVER, REGCLS_MULTIPLEUSE, Cookie) = S_OK);
end;

procedure RevokeFake;
begin
  WriteLn('revoked: ', CoRevokeClassObject(Cookie) = S_OK);
end;

function TFakeFactory.CreateInstance(const unkOuter: IUnknown; const iid: TIID; out obj): HResult;
var
  Made: ITaskbarList;
begin
  Log('CreateInstance ' + GUIDToString(iid) + ' level ' + IntToStr(Level));
  Made := TFakeTaskbar.Create;
  Pointer(obj) := nil;
  ITaskbarList(obj) := Made;
  Result := S_OK;
end;

function TFakeFactory.LockServer(fLock: BOOL): HResult;
begin
  Result := S_OK;
end;

function Text(P: PWideChar): string;
begin
  if P = nil then
    Result := 'nil'
  else
    Result := '"' + string(P) + '"';
end;

procedure Buttons(const Name: string; hwnd: HWND; cButtons: Cardinal; pButton: PThumbButton);
var
  I: Integer;
begin
  Log(Name + ' ' + IntToStr(hwnd) + ' ' + IntToStr(cButtons));
  for I := 1 to cButtons do
  begin
    Log(Format('    mask=%d id=%d bitmap=%d icon=%d tip=%s flags=%d', [pButton^.dwMask, pButton^.iId, pButton^.iBitmap, pButton^.hIcon,
      string(PWideChar(@pButton^.szTip[0])), pButton^.dwFlags]));
    Inc(pButton);
  end;
end;

constructor TFakeTaskbar.Create;
begin
  inherited Create;
  FLevel := Level;
end;

function TFakeTaskbar.QueryInterface(const IID: TGUID; out Obj): HResult;
begin
  if (FLevel < 3) and (IsEqualGUID(IID, ITaskbarList2) or IsEqualGUID(IID, ITaskbarList3))
    or (FLevel < 4) and IsEqualGUID(IID, ITaskbarList4) then
  begin
    Pointer(Obj) := nil;
    Result := E_NOINTERFACE;
  end
  else
    Result := inherited QueryInterface(IID, Obj);
end;

function TFakeTaskbar.HrInit: HRESULT;
begin
  Log('HrInit');
  Result := Given('HrInit');
end;

function TFakeTaskbar.AddTab(hwnd: HWND): HRESULT;
begin
  Log('AddTab ' + IntToStr(hwnd));
  Result := Given('AddTab');
end;

function TFakeTaskbar.DeleteTab(hwnd: HWND): HRESULT;
begin
  Log('DeleteTab ' + IntToStr(hwnd));
  Result := Given('DeleteTab');
end;

function TFakeTaskbar.ActivateTab(hwnd: HWND): HRESULT;
begin
  Log('ActivateTab ' + IntToStr(hwnd));
  Result := Given('ActivateTab');
end;

function TFakeTaskbar.SetActiveAlt(hwnd: HWND): HRESULT;
begin
  Log('SetActiveAlt ' + IntToStr(hwnd));
  Result := Given('SetActiveAlt');
end;

function TFakeTaskbar.MarkFullscreenWindow(hwnd: HWND; fFullscreen: BOOL): HRESULT;
begin
  Log('MarkFullscreenWindow ' + IntToStr(hwnd) + ' ' + IntToStr(Ord(fFullscreen)));
  Result := Given('MarkFullscreenWindow');
end;

function TFakeTaskbar.SetProgressValue(hwnd: HWND; ullCompleted: UInt64; ullTotal: UInt64): HRESULT;
begin
  Log('SetProgressValue ' + IntToStr(hwnd) + ' ' + UIntToStr(ullCompleted) + ' ' + UIntToStr(ullTotal));
  Result := Given('SetProgressValue');
end;

function TFakeTaskbar.SetProgressState(hwnd: HWND; tbpFlags: Integer): HRESULT;
begin
  Log('SetProgressState ' + IntToStr(hwnd) + ' ' + IntToStr(tbpFlags));
  Result := Given('SetProgressState');
end;

function TFakeTaskbar.RegisterTab(hwndTab: HWND; hwndMDI: HWND): HRESULT;
begin
  Log('RegisterTab ' + IntToStr(hwndTab) + ' ' + IntToStr(hwndMDI));
  Result := Given('RegisterTab');
end;

function TFakeTaskbar.UnregisterTab(hwndTab: HWND): HRESULT;
begin
  Log('UnregisterTab ' + IntToStr(hwndTab));
  Result := Given('UnregisterTab');
end;

function TFakeTaskbar.SetTabOrder(hwndTab: HWND; hwndInsertBefore: HWND): HRESULT;
begin
  Log('SetTabOrder ' + IntToStr(hwndTab) + ' ' + IntToStr(hwndInsertBefore));
  Result := Given('SetTabOrder');
end;

function TFakeTaskbar.SetTabActive(hwndTab: HWND; hwndMDI: HWND; tbatFlags: Integer): HRESULT;
begin
  Log('SetTabActive ' + IntToStr(hwndTab) + ' ' + IntToStr(hwndMDI) + ' ' + IntToStr(tbatFlags));
  Result := Given('SetTabActive');
end;

function TFakeTaskbar.ThumbBarAddButtons(hwnd: HWND; cButtons: Cardinal; pButton: PThumbButton): HRESULT;
begin
  Buttons('ThumbBarAddButtons', hwnd, cButtons, pButton);
  Result := Given('ThumbBarAddButtons');
end;

function TFakeTaskbar.ThumbBarUpdateButtons(hwnd: HWND; cButtons: Cardinal; pButton: PThumbButton): HRESULT;
begin
  Buttons('ThumbBarUpdateButtons', hwnd, cButtons, pButton);
  Result := Given('ThumbBarUpdateButtons');
end;

function TFakeTaskbar.ThumbBarSetImageList(hwnd: HWND; himl: HIMAGELIST): HRESULT;
begin
  Log('ThumbBarSetImageList ' + IntToStr(hwnd) + ' ' + IntToStr(himl));
  Result := Given('ThumbBarSetImageList');
end;

function TFakeTaskbar.SetOverlayIcon(hwnd: HWND; hIcon: HICON; pszDescription: PWideChar): HRESULT;
begin
  Log('SetOverlayIcon ' + IntToStr(hwnd) + ' ' + IntToStr(hIcon) + ' ' + Text(pszDescription));
  Result := Given('SetOverlayIcon');
end;

function TFakeTaskbar.SetThumbnailTooltip(hwnd: HWND; pszTip: PWideChar): HRESULT;
begin
  Log('SetThumbnailTooltip ' + IntToStr(hwnd) + ' ' + Text(pszTip));
  Result := Given('SetThumbnailTooltip');
end;

function TFakeTaskbar.SetThumbnailClip(hwnd: HWND; prcClip: PRect): HRESULT;
begin
  if prcClip = nil then
    Log('SetThumbnailClip ' + IntToStr(hwnd) + ' nil')
  else
    Log(Format('SetThumbnailClip %d (%d,%d,%d,%d)', [hwnd, prcClip^.Left, prcClip^.Top, prcClip^.Right, prcClip^.Bottom]));
  Result := Given('SetThumbnailClip');
end;

function TFakeTaskbar.SetTabProperties(hwndTab: HWND; stpFlags: Integer): HRESULT;
begin
  Log('SetTabProperties ' + IntToStr(hwndTab) + ' ' + IntToStr(stpFlags));
  Result := Given('SetTabProperties');
end;

end.
