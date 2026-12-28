program WindowsApi;
{ Winapi.Windows (TO-DO-PAS "Native Pascal: Winapi.Windows"), named by its short name, each group of its declarations:
  the types' sizes and System.Types' geometry as its own, the constants; kernel32's time, errors, process and threads;
  its modules; the console's routines (on an invalid handle, so that nothing changes on the screen); the computer and
  the environment, both GetEnvironmentVariables, SysUtils' winning as the unit named last; files and folders in a
  folder of the test's own under the temporary folder, removed at the end; waits and events; user32's message boxes,
  with an owner that is not a window, which fail shown to no one, and MessageBeep and Windows.Beep (SysUtils' Beep
  winning as the unit named last) linked but not called; and
  advapi32's registry functions in a key of the test's own under HKEY_CURRENT_USER\Software, deleted at the end. }

{$APPTYPE CONSOLE}

uses
  Windows, Types, SysUtils;

var
  Buffer: array[0..MAX_PATH] of WideChar;
  N, Done, Kind, Size, Disposition, Number, Values, SubKeys: DWORD;
  WP: Windows.TPoint;
  WR: Windows.TRect;
  ST: TSystemTime;
  FT: TFileTime;
  Info: TConsoleScreenBufferInfo;
  Where: TCoord;
  Mode: DWORD;
  Ticks, Later: UInt64;
  Year, Month, Day, Hour, Minute, Second, MSec: Word;
  Days: Int64;
  Counter, Frequency: TLargeInteger;
  Library_: HMODULE;
  Folder, Path, Name, KeyPath, Text: string;
  F, Event: THandle;
  Data, Back: array[0..9] of Byte;
  I: Integer;
  Key, Child: HKEY;

function Text0: string;
begin
  Result := PWideChar(@Buffer[0]);
end;

begin
  { Types and constants. }
  WriteLn('sizes ', SizeOf(DWORD), ' ', SizeOf(BOOL), ' ', SizeOf(UINT), ' ', SizeOf(WPARAM), ' ', SizeOf(LPARAM), ' ', SizeOf(HWND), ' ',
    SizeOf(HKEY), ' ', SizeOf(HMODULE), ' ', SizeOf(TFileTime), ' ', SizeOf(TSystemTime), ' ', SizeOf(TCoord), ' ', SizeOf(TSmallRect), ' ',
    SizeOf(TConsoleScreenBufferInfo), ' ', SizeOf(TSecurityAttributes), ' ', SizeOf(TOverlapped));
  WP := Point(1, 2);
  WR := Rect(1, 2, 11, 22);
  WriteLn('geometry ', WP.X, ',', WP.Y, ' ', WR.Width, 'x', WR.Height, ' ', WR.Contains(WP));
  WriteLn('constants ', MAX_PATH, ' ', IntToHex(INFINITE, 8), ' ', INVALID_HANDLE_VALUE = THandle(-1), ' ', IntToHex(STD_OUTPUT_HANDLE, 8), ' ',
    IntToHex(HKEY_CURRENT_USER, 8), ' ', IntToHex(KEY_READ, 8), ' ', IntToHex(GENERIC_READ or GENERIC_WRITE, 8), ' ', MB_YESNO or MB_ICONQUESTION, ' ',
    IDYES, ' ', ERROR_FILE_NOT_FOUND, ' ', FOREGROUND_RED or FOREGROUND_INTENSITY, ' ', IntToHex(_DELETE, 8));
  Text := 'abcdef';
  Delete(Text, 2, 3);
  WriteLn('System''s Delete ', Text);

  { Time. }
  Ticks := GetTickCount64;
  Sleep(30);
  Later := GetTickCount64;
  WriteLn('ticks ', Later - Ticks >= 15, ' ', Abs(Int64(GetTickCount) - Int64(Later and $FFFFFFFF)) < 10000);
  WriteLn('performance ', QueryPerformanceFrequency(Frequency), ' ', Frequency > 0, ' ', QueryPerformanceCounter(Counter), ' ', Counter > 0);
  GetLocalTime(ST);
  DecodeDate(Date, Year, Month, Day);
  DecodeTime(Time, Hour, Minute, Second, MSec);
  { The local time's hour is SysUtils', unless the hour turned between the two. }
  Write('local time ', ST.wYear = Year, ' ', ST.wMonth = Month, ' ', ST.wDay = Day, ' ', ST.wDayOfWeek = DayOfWeek(Date) - 1, ' ',
    (ST.wHour = Hour) or (Minute = 0) and (Second = 0));
  GetSystemTime(ST);
  GetSystemTimeAsFileTime(FT);
  { A file time counts 100 ns from 1601, whose day 109205 is a TDateTime's 0; its day, in UTC, is today's or a day beside it. }
  Days := Int64((UInt64(FT.dwHighDateTime) shl 32 or FT.dwLowDateTime) div 864000000000) - 109205;
  WriteLn(' ', Abs(ST.wYear - Year) <= 1, ' ', Abs(Days - Trunc(Date)) <= 1);

  { Errors, the process and its threads. }
  SetLastError(ERROR_FILE_EXISTS);
  Write('errors ', GetLastError);
  SetLastError(0);
  WriteLn(' ', GetLastError);
  WriteLn('process ', GetCurrentProcessId <> 0, ' ', GetCurrentThreadId = MainThreadID, ' ', GetCurrentProcess = THandle(-1), ' ',
    GetCurrentThread = THandle(-2), ' ', Pos(ExtractFileName(ParamStr(0)), string(GetCommandLine)) > 0, ' ', GetCommandLineW = GetCommandLine);
  WriteLn('MulDiv ', MulDiv(10, 3, 4), ' ', MulDiv(-10, 3, 4), ' ', MulDiv(1, 1, 0), ' lstrlen ', lstrlen('hello'), ' ', lstrlenW(''));

  { Modules. }
  N := GetModuleFileName(0, @Buffer[0], MAX_PATH);
  WriteLn('module ', SameText(Text0, ParamStr(0)), ' ', N = DWORD(Length(ParamStr(0))), ' ', GetModuleHandle(nil) <> 0, ' ',
    GetModuleHandle('kernel32.dll') <> 0, ' ', GetModuleHandleW('KERNEL32') = GetModuleHandle('kernel32.dll'));
  Library_ := LoadLibrary('user32.dll');
  Write('library ', Library_ <> 0, ' ', GetProcAddress(Library_, 'MessageBoxW') <> nil, ' ', GetProcAddress(Library_, 'NoSuchRoutine') = nil, ' ',
    GetLastError = ERROR_PROC_NOT_FOUND, ' ', FreeLibrary(Library_));
  WriteLn(' ', LoadLibraryW('no-such-library-npas.dll') = 0, ' ', GetLastError = ERROR_MOD_NOT_FOUND);

  { The console, on an invalid handle. }
  WriteLn('console ', GetStdHandle(STD_OUTPUT_HANDLE) <> INVALID_HANDLE_VALUE, ' ',
    GetConsoleScreenBufferInfo(INVALID_HANDLE_VALUE, Info), ' ', GetLastError = ERROR_INVALID_HANDLE, ' ',
    SetConsoleTextAttribute(INVALID_HANDLE_VALUE, FOREGROUND_GREEN), ' ', GetLastError = ERROR_INVALID_HANDLE);
  Where.X := 1;
  Where.Y := 2;
  WriteLn('console ', SetConsoleCursorPosition(INVALID_HANDLE_VALUE, Where), ' ', GetConsoleMode(INVALID_HANDLE_VALUE, Mode), ' ',
    SetConsoleMode(INVALID_HANDLE_VALUE, ENABLE_PROCESSED_OUTPUT), ' ', GetLastError = ERROR_INVALID_HANDLE, ' ',
    GetConsoleOutputCP = GetConsoleOutputCP, ' ', GetConsoleCP = GetConsoleCP);
  N := GetConsoleTitle(@Buffer[0], MAX_PATH);
  WriteLn('title ', (N = 0) or SetConsoleTitle(@Buffer[0]), ' ', (N = 0) or SetConsoleTitleW(@Buffer[0]));
  OutputDebugString('Winapi.Windows test');
  OutputDebugStringW('Winapi.Windows test');

  { The computer and the environment. }
  N := MAX_PATH;
  Write('computer ', GetComputerName(@Buffer[0], N), ' ', SameText(Text0, GetEnvironmentVariable('COMPUTERNAME')), ' ', N = DWORD(Length(Text0)));
  N := MAX_PATH;
  WriteLn(' ', GetUserName(@Buffer[0], N), ' ', SameText(Text0, GetEnvironmentVariable('USERNAME')), ' ', N = DWORD(Length(Text0)) + 1);
  WriteLn('environment ', SetEnvironmentVariable('NPAS_WINAPI', 'value'), ' ', Windows.GetEnvironmentVariable('NPAS_WINAPI', @Buffer[0], MAX_PATH),
    ' ', Text0, ' ', GetEnvironmentVariableW('NPAS_NO_SUCH_VARIABLE', @Buffer[0], MAX_PATH), ' ', GetLastError = ERROR_ENVVAR_NOT_FOUND, ' ',
    GetEnvironmentVariable('NPAS_WINAPI'));
  N := ExpandEnvironmentStrings('<%NPAS_WINAPI%>', @Buffer[0], MAX_PATH);
  WriteLn('expanded ', N, ' ', Text0, ' ', SetEnvironmentVariableW('NPAS_WINAPI', nil), ' ', GetEnvironmentVariable('NPAS_WINAPI') = '');
  N := GetWindowsDirectory(@Buffer[0], MAX_PATH);
  Write('directories ', N = DWORD(Length(Text0)), ' ', DirectoryExists(Text0), ' ', GetWindowsDirectoryW(@Buffer[0], MAX_PATH) = N);
  GetSystemDirectoryW(@Buffer[0], MAX_PATH);
  WriteLn(' ', SameText(Text0, IncludeTrailingPathDelimiter(GetEnvironmentVariable('SystemRoot')) + 'system32'), ' ',
    GetSystemDirectory(@Buffer[0], MAX_PATH) = DWORD(Length(Text0)));

  { Files and folders. }
  GetTempPath(MAX_PATH, @Buffer[0]);
  Folder := Text0 + 'npas-winapi-' + IntToStr(GetCurrentProcessId) + '-' + IntToStr(GetTickCount64);
  Write('folder ', CreateDirectory(PChar(Folder), nil), ' ', GetFileAttributes(PChar(Folder)) and FILE_ATTRIBUTE_DIRECTORY <> 0, ' ',
    CreateDirectoryW(PChar(Folder), nil), ' ', GetLastError = ERROR_ALREADY_EXISTS);
  GetCurrentDirectory(MAX_PATH, @Buffer[0]);
  Path := Text0;
  Write(' ', SetCurrentDirectory(PChar(Folder)), ' ', GetCurrentDirectoryW(MAX_PATH, @Buffer[0]) = DWORD(Length(Folder)), ' ', SameText(Text0, Folder));
  WriteLn(' ', SetCurrentDirectoryW(PChar(Path)));
  Name := Folder + '\data.bin';
  for I := 0 to 9 do
    Data[I] := I * 11;
  F := CreateFile(PChar(Name), GENERIC_READ or GENERIC_WRITE, 0, nil, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, 0);
  Write('file ', F <> INVALID_HANDLE_VALUE, ' ', WriteFile(F, Data, 10, Done, nil), ' ', Done, ' ', FlushFileBuffers(F), ' ', GetFileSize(F, nil), ' ',
    SetFilePointer(F, 2, nil, FILE_BEGIN), ' ', ReadFile(F, Back, 4, Done, nil), ' ', Done, ' ', Back[0], ' ', Back[3]);
  WriteLn(' ', SetFilePointer(F, -1, nil, FILE_END), ' ', ReadFile(F, Back, 4, Done, nil), ' ', Done, ' ', Back[0], ' ', CloseHandle(F));
  F := CreateFileW(PChar(Folder + '\missing.bin'), GENERIC_READ, FILE_SHARE_READ, nil, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, 0);
  Write('missing ', F = INVALID_HANDLE_VALUE, ' ', GetLastError = ERROR_FILE_NOT_FOUND, ' ', GetFileAttributesW(PChar(Folder + '\missing.bin')) = INVALID_FILE_ATTRIBUTES);
  WriteLn(' ', RemoveDirectory(PChar(Folder)), ' ', GetLastError = ERROR_DIR_NOT_EMPTY);
  WriteLn('removed ', Windows.DeleteFile(PChar(Name)), ' ', DeleteFileW(PChar(Name)), ' ', GetLastError = ERROR_FILE_NOT_FOUND, ' ',
    RemoveDirectoryW(PChar(Folder)), ' ', GetFileAttributes(PChar(Folder)) = INVALID_FILE_ATTRIBUTES, ' ', DeleteFile(Name));

  { Waits and events. }
  Event := CreateEvent(nil, True, False, nil);
  Write('event ', Event <> 0, ' ', WaitForSingleObject(Event, 0) = WAIT_TIMEOUT, ' ', SetEvent(Event), ' ', WaitForSingleObject(Event, INFINITE) = WAIT_OBJECT_0);
  WriteLn(' ', ResetEvent(Event), ' ', WaitForSingleObject(Event, 10) = WAIT_TIMEOUT, ' ', CloseHandle(Event), ' ',
    WaitForSingleObject(CreateEventW(nil, False, True, nil), 0) = WAIT_OBJECT_0);

  { A message box whose owner is not a window fails at once, shown to no one; MessageBeep and Beep, which would sound,
    are linked (the program would not load without them) and not called. }
  WriteLn('message box ', MessageBox(HWND($DEAD0), 'never shown', 'Winapi.Windows', MB_OK or MB_ICONINFORMATION), ' ',
    GetLastError = ERROR_INVALID_WINDOW_HANDLE, ' ', MessageBoxW(HWND($DEAD0), 'never shown', nil, MB_YESNO));
  if ParamCount = 99 then
  begin
    MessageBeep(MB_ICONASTERISK);
    Windows.Beep(440, 100);
  end;

  { The registry. }
  KeyPath := 'Software\NativePascal-Winapi-' + IntToStr(GetCurrentProcessId) + '-' + IntToStr(GetTickCount64);
  Write('key ', RegCreateKeyEx(HKEY_CURRENT_USER, PChar(KeyPath), 0, nil, REG_OPTION_NON_VOLATILE, KEY_ALL_ACCESS, nil, Key, @Disposition), ' ',
    Disposition = REG_CREATED_NEW_KEY);
  Number := 1234;
  Text := 'text';
  Write(' ', RegSetValueEx(Key, 'Number', 0, REG_DWORD, @Number, SizeOf(Number)), ' ',
    RegSetValueExW(Key, 'Text', 0, REG_SZ, PChar(Text), (Length(Text) + 1) * SizeOf(Char)));
  WriteLn(' ', RegCreateKeyExW(Key, 'Child', 0, nil, REG_OPTION_NON_VOLATILE, KEY_ALL_ACCESS, nil, Child, @Disposition), ' ', RegCloseKey(Child));
  Number := 0;
  Size := SizeOf(Number);
  Write('values ', RegQueryValueEx(Key, 'Number', nil, @Kind, @Number, @Size), ' ', Kind = REG_DWORD, ' ', Number, ' ', Size);
  Size := SizeOf(Buffer);
  Write(' ', RegQueryValueExW(Key, 'Text', nil, @Kind, @Buffer[0], @Size), ' ', Kind = REG_SZ, ' ', Text0, ' ', Size);
  WriteLn(' ', RegQueryValueEx(Key, 'Missing', nil, nil, nil, nil) = ERROR_FILE_NOT_FOUND);
  WriteLn('info ', RegQueryInfoKey(Key, nil, nil, nil, @SubKeys, nil, nil, @Values, nil, nil, nil, nil), ' ', SubKeys, ' ', Values, ' ',
    RegQueryInfoKeyW(Key, nil, nil, nil, nil, nil, nil, nil, nil, nil, nil, @FT), ' ', FT.dwHighDateTime > 0);
  N := MAX_PATH;
  Write('enumerated ', RegEnumKeyEx(Key, 0, @Buffer[0], N, nil, nil, nil, nil), ' ', Text0, ' ', N);
  N := MAX_PATH;
  Write(' ', RegEnumKeyExW(Key, 1, @Buffer[0], N, nil, nil, nil, nil) = ERROR_NO_MORE_ITEMS);
  N := MAX_PATH;
  Size := 0;
  Write(' ', RegEnumValue(Key, 0, @Buffer[0], N, nil, @Kind, nil, @Size), ' ', Text0, ' ', N, ' ', Kind, ' ', Size);
  N := MAX_PATH;
  WriteLn(' ', RegEnumValueW(Key, 2, @Buffer[0], N, nil, nil, nil, nil) = ERROR_NO_MORE_ITEMS);
  WriteLn('deleted ', RegDeleteValue(Key, 'Text'), ' ', RegDeleteValueW(Key, 'Text') = ERROR_FILE_NOT_FOUND, ' ', RegFlushKey(Key), ' ',
    RegCopyTree(Key, nil, Child) <> ERROR_SUCCESS, ' ', RegCloseKey(Key));
  Write('opened ', RegOpenKeyEx(HKEY_CURRENT_USER, PChar(KeyPath), 0, KEY_READ, Key), ' ', RegCloseKey(Key), ' ',
    RegDeleteKey(HKEY_CURRENT_USER, PChar(KeyPath + '\Child')), ' ', RegDeleteKeyW(HKEY_CURRENT_USER, PChar(KeyPath + '\Child')) = ERROR_FILE_NOT_FOUND);
  WriteLn(' ', RegDeleteTree(HKEY_CURRENT_USER, PChar(KeyPath)), ' ', RegOpenKeyExW(HKEY_CURRENT_USER, PChar(KeyPath), 0, KEY_READ, Key) = ERROR_FILE_NOT_FOUND);
end.

(* Output:
sizes 4 4 4 8 8 8 8 8 8 16 4 8 22 24 32
geometry 1,2 10x20 TRUE
constants 260 FFFFFFFF TRUE FFFFFFF5 FFFFFFFF80000001 00020019 C0000000 36 6 2 12 00010000
System's Delete aef
ticks TRUE TRUE
performance TRUE TRUE TRUE TRUE
local time TRUE TRUE TRUE TRUE TRUE TRUE TRUE
errors 80 0
process TRUE TRUE TRUE TRUE TRUE TRUE
MulDiv 8 -8 -1 lstrlen 5 0
module TRUE TRUE TRUE TRUE TRUE
library TRUE TRUE TRUE TRUE TRUE TRUE TRUE
console TRUE FALSE TRUE FALSE TRUE
console FALSE FALSE FALSE TRUE TRUE TRUE
title TRUE TRUE
computer TRUE TRUE TRUE TRUE TRUE TRUE
environment TRUE 5 value 0 TRUE value
expanded 8 <value> TRUE TRUE
directories TRUE TRUE TRUE TRUE TRUE
folder TRUE TRUE FALSE TRUE TRUE TRUE TRUE TRUE
file TRUE TRUE 10 TRUE 10 2 TRUE 4 22 55 9 TRUE 1 99 TRUE
missing TRUE TRUE TRUE FALSE TRUE
removed TRUE FALSE TRUE TRUE TRUE FALSE
event TRUE TRUE TRUE TRUE TRUE TRUE TRUE TRUE
message box 0 TRUE 0
key 0 TRUE 0 0 0 0
values 0 TRUE 1234 4 0 TRUE text 10 TRUE
info 0 1 2 0 TRUE
enumerated 0 Child 5 TRUE 0 Number 6 4 4 TRUE
deleted 0 TRUE 0 TRUE 0
opened 0 0 0 TRUE 0 TRUE
*)
