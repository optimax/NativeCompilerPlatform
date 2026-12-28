library Corpus;
{ A library and its exports (TO-DO-PAS "Aster: The Parser"). Written for these checks. }

uses
  System.SysUtils;

{$R *.res}

function Add(A, B: Integer): Integer; stdcall;
begin
  Result := A + B;
end;

function AddEx(A, B: Integer; C: Integer = 0): Integer; overload; stdcall;
begin
  Result := A + B + C;
end;

procedure Version(out Major, Minor: Integer); cdecl; export;
begin
  Major := 1;
  Minor := 0;
end;

function MessageBoxW(Wnd: NativeUInt; Text, Caption: PWideChar; Flags: Cardinal): Integer; stdcall;
  external 'user32.dll' name 'MessageBoxW' delayed;
function Beep(Frequency, Duration: Cardinal): LongBool; stdcall; external 'kernel32.dll';

exports
  Add,
  AddEx(A, B: Integer; C: Integer) name 'AddThree',
  Version index 3 name 'GetVersion',
  Add name 'Plus' resident;

begin
  IsMultiThread := True;
end.
