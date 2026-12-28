program SysUtilsForVcl;
{ What the VCL uses of System.SysUtils (TO-DO-PAS "Native Pascal: System.SysUtils for the VCL"): TOSVersion, Win32Platform,
  Win32MajorVersion and CheckWin32Version, SysLocale, GetFileVersion and SafeLoadLibrary; Exception's CreateRes and
  CreateResFmt, from a resource string, and GetBaseException; SameText and CompareText with TLocaleOptions; ByteType,
  IsLeadChar, ByteLength; the PChar routines AnsiStrScan, AnsiStrRScan, AnsiStrLIComp, StrNextChar and StrFmt; FmtStr,
  AdjustLineBreaks, AnsiLastChar, WideUpperCase, WideLowerCase; DateTimeToSystemTime and SystemTimeToDateTime; ListIndexError
  and RangeIndexError; WordRec, DelegatesEqual, HexDisplayPrefix, LoadStr, AddExitProc, AddTerminateProc and
  CallTerminateProcs. What depends on the machine is compared, not written. dcc64 prints the same. }
{$APPTYPE CONSOLE}
uses
  Winapi.Windows, System.SysUtils;
resourcestring
  SPlain = 'From a resource string';
  SFormatted = 'Formatted %d and %s';
var
  E: Exception;
  ST: TSystemTime;
  D: TDateTime;
  W: WordRec;
  Text: string;
  Buffer: array[0..63] of Char;
  P: PChar;
  Module: HMODULE;
  Calls: Integer;
procedure AtExit;
begin
  WriteLn('exit proc');
end;
function Terminating: Boolean;
begin
  Inc(Calls);
  Result := Calls > 1;
end;
begin
  WriteLn('version ', TOSVersion.Major >= 10, ' ', TOSVersion.Platform = TOSVersion.TPlatform.pfWindows, ' ',
    TOSVersion.Architecture = TOSVersion.TArchitecture.arIntelX64, ' ', TOSVersion.Check(6), ' ', TOSVersion.Check(6, 1), ' ',
    TOSVersion.Check(99), ' ', Copy(TOSVersion.Name, 1, 7), ' ', Pos(TOSVersion.Name, TOSVersion.ToString) = 1);
  WriteLn('win32 ', Win32Platform, ' ', Win32MajorVersion = TOSVersion.Major, ' ', Win32MinorVersion = TOSVersion.Minor, ' ',
    CheckWin32Version(6, 1), ' ', CheckWin32Version(99), ' ', CheckWin32Version(Win32MajorVersion, Win32MinorVersion));
  WriteLn('locale ', SysLocale.DefaultLCID <> 0, ' ', SysLocale.PriLangID = SysLocale.DefaultLCID and $3FF, ' ',
    SysLocale.SubLangID = (SysLocale.DefaultLCID shr 10) and $3F);
  WriteLn('file version ', GetFileVersion('kernel32.dll') shr 16 >= 6, ' ', GetFileVersion('no such file.dll') = Cardinal(-1));
  Module := SafeLoadLibrary('kernel32.dll');
  WriteLn('library ', Module <> 0, ' ', SafeLoadLibrary('no such library.dll') = 0);
  E := Exception.CreateRes(@SPlain);
  WriteLn('res ', E.Message, ' ', E.GetBaseException = E);
  E.Free;
  E := Exception.CreateResFmt(@SFormatted, [42, 'text']);
  WriteLn('resfmt ', E.Message);
  E.Free;
  WriteLn('load ', LoadStr(65000) = '');
  WriteLn('text ', SameText('Abc', 'aBC', loUserLocale), ' ', SameText('Abc', 'aBd', loInvariantLocale), ' ',
    CompareText('a', 'B', loUserLocale) < 0, ' ', CompareText('b', 'A', loInvariantLocale) > 0);
  Text := 'a' + #$D83D + #$DE00 + 'b';
  WriteLn('bytes ', Ord(ByteType(Text, 1)), ' ', Ord(ByteType(Text, 2)), ' ', Ord(ByteType(Text, 3)), ' ',
    IsLeadChar(Text[2]), ' ', IsLeadChar(Text[3]), ' ', IsLeadChar('a'), ' ', ByteLength(Text));
  Text := 'Hello, World';
  WriteLn('scan ', AnsiStrScan(PChar(Text), 'o') - PChar(Text), ' ', AnsiStrRScan(PChar(Text), 'o') - PChar(Text), ' ',
    AnsiStrScan(PChar(Text), 'z') = nil, ' ', AnsiStrLIComp('HELLO there', 'hello world', 5), ' ',
    AnsiStrLIComp('abc', 'abd', 3) < 0, ' ', StrNextChar(PChar(Text)) - PChar(Text));
  P := StrFmt(Buffer, 'N=%d S=%s', [7, 'x']);
  WriteLn('strfmt ', P, ' ', P = @Buffer[0]);
  FmtStr(Text, '%.3d|%5s|', [9, 'ab']);
  WriteLn('fmtstr ', Text);
  Text := AdjustLineBreaks('a'#10'b'#13'c'#13#10'd');
  WriteLn('lines ', Length(Text), ' ', Length(AdjustLineBreaks('a'#13#10'b'#10, tlbsLF)));
  WriteLn('last ', AnsiLastChar('xyz')^, ' ', AnsiLastChar('') = nil);
  WriteLn('wide ', WideUpperCase('MixEd'), ' ', WideLowerCase('MixEd'));
  D := EncodeDate(2026, 11, 12) + EncodeTime(13, 14, 15, 16);
  DateTimeToSystemTime(D, ST);
  WriteLn('system time ', ST.wYear, ' ', ST.wMonth, ' ', ST.wDay, ' ', ST.wDayOfWeek, ' ', ST.wHour, ' ', ST.wMinute, ' ',
    ST.wSecond, ' ', ST.wMilliseconds, ' ', SystemTimeToDateTime(ST) = D);
  try
    ListIndexError(5, 3, nil);
  except
    on X: Exception do WriteLn('list ', X.ClassName, ': ', X.Message);
  end;
  try
    RangeIndexError(-1, 3, nil);
  except
    on X: Exception do WriteLn('range ', X.ClassName, ': ', X.Message);
  end;
  W.Lo := 1; W.Hi := 2;
  WriteLn('wordrec ', W.Bytes[0], ' ', W.Bytes[1], ' ', SizeOf(WordRec));
  WriteLn('misc ', DelegatesEqual(@AtExit, @AtExit), ' ', DelegatesEqual(@AtExit, nil), ' ', HexDisplayPrefix);
  AddTerminateProc(Terminating);
  WriteLn('terminate ', CallTerminateProcs, ' ', CallTerminateProcs, ' ', Calls);
  AddExitProc(AtExit);
  WriteLn('end');
end.

(* Output:
version TRUE TRUE TRUE TRUE TRUE FALSE Windows TRUE
win32 2 TRUE TRUE TRUE FALSE TRUE
locale TRUE TRUE TRUE
file version TRUE TRUE
library TRUE TRUE
res From a resource string TRUE
resfmt Formatted 42 and text
load TRUE
text TRUE FALSE TRUE TRUE
bytes 0 1 2 TRUE TRUE FALSE 8
scan 4 8 TRUE 0 TRUE 1
strfmt N=7 S=x TRUE
fmtstr 009|   ab|
lines 10 4
last z TRUE
wide MIXED mixed
system time 2026 11 12 4 13 14 15 16 TRUE
list EListError: List index out of bounds (5).  <nil> range is 0..3
range ERangeError: List index out of bounds (-1).  <nil> range is 0..3
wordrec 1 2 2
misc TRUE FALSE $
terminate FALSE TRUE 2
end
exit proc
*)
