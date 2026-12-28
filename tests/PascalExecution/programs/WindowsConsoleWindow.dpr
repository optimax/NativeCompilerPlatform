program WindowsConsoleWindow;

{$APPTYPE CONSOLE}

{ Winapi.Windows' GetConsoleWindow as Delphi declares it (TO-DO-PAS "Native Pascal: Winapi.Windows' GetConsoleWindow"):
  a stdcall function of kernel32 returning THandle, called bare, unit-qualified and through a procedural variable of
  Delphi's signature, and returning either 0 (headless) or a valid window handle. The output is dcc64's. }

uses
  Winapi.Windows;

type
  TGetConsoleWindow = function: THandle; stdcall;

function ReadConsoleWindow: THandle;
begin
  Result := GetConsoleWindow;
end;

procedure StoreHandle(var H: THandle);
begin
  H := GetConsoleWindow;
end;

var
  F: TGetConsoleWindow;
  H1, H2, H3, H4, H5: THandle;
  W: HWND;
  Pid: DWORD;
begin
  H1 := GetConsoleWindow;
  H2 := Winapi.Windows.GetConsoleWindow;
  H3 := ReadConsoleWindow;
  StoreHandle(H4);
  F := GetConsoleWindow;
  H5 := F;
  W := H1;
  Pid := 0;
  WriteLn(SizeOf(GetConsoleWindow) = SizeOf(THandle));
  WriteLn(Assigned(F), ' ', @F = @GetConsoleWindow);
  WriteLn(H1 = H2, ' ', H1 = H3, ' ', H1 = H4, ' ', H1 = H5, ' ', W = H1);
  WriteLn((H1 = 0) or (IsWindow(H1) and (GetWindowThreadProcessId(H1, Pid) <> 0)));
end.

(* Output:
TRUE
TRUE TRUE
TRUE TRUE TRUE TRUE TRUE
TRUE
*)
