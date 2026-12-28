{ The text services' library loaded when first asked for, its SetInputScope called through its address, so that a
  program runs where the library is not (TO-DO-PAS "Compile VCL: The Other Windows Units the VCL Uses"). }

type
  TSetInputScopeRoutine = function(Wnd: HWND; Scope: InputScope): HRESULT; stdcall;

var
  MsCTFLoaded: Boolean;
  MsCTFModule: HMODULE;

function MsCTF: HMODULE;
begin
  if not MsCTFLoaded then
  begin
    MsCTFModule := LoadLibrary(MsCTFModName);
    MsCTFLoaded := True;
  end;
  Result := MsCTFModule;
end;

function IsMSCTFAvailable: Boolean;
begin
  Result := MsCTF <> 0;
end;

function SetInputScope(Wnd: HWND; Scope: InputScope): HRESULT;
var
  Routine: Pointer;
begin
  Result := E_NOTIMPL;
  if MsCTF = 0 then Exit;
  Routine := GetProcAddress(MsCTF, 'SetInputScope');
  if Routine <> nil then Result := TSetInputScopeRoutine(Routine)(Wnd, Scope);
end;
