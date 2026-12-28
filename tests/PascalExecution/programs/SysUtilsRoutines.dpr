program SysUtilsRoutines;
{ The routines of Delphi's SysUtils that TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps" adds: CharInSet,
  AnsiPos, CompareMem, the routines of strings of characters that end with #0 (StrLen to StrDispose), ForceDirectories,
  IncludeTrailingBackslash and ExcludeTrailingBackslash, FindFirst, FindNext and FindClose, GetEnvironmentVariable and
  Sleep. The files and directories it makes, it removes. }
uses
  System.SysUtils;

const
  Dir = 'FindFirstFiles';

var
  Buffer, Small: array[0..63] of Char;
  P, Q: PChar;
  A, B: array[0..3] of Byte;
  C: Char;
  Count: Integer;
  R: TSearchRec;
  Names: array of string;
  Started: TDateTime;

function Sgn(Value: Integer): Integer;
begin
  if Value < 0 then
    Result := -1
  else if Value > 0 then
    Result := 1
  else
    Result := 0;
end;

procedure MakeFile(const Name: string; Size: Integer);
var
  Handle: THandle;
  Bytes: array[0..15] of Byte;
  I: Integer;
begin
  for I := 0 to High(Bytes) do
    Bytes[I] := Ord('a') + I;
  Handle := FileCreate(Name);
  FileWrite(Handle, Bytes[0], Size);
  FileClose(Handle);
end;

{ The names a search finds, in order. }
procedure Search(const Path: string; Attr: Integer);
var
  Found: TSearchRec;
  Name: string;
  I, J: Integer;
begin
  SetLength(Names, 0);
  if FindFirst(Path, Attr, Found) = 0 then
  try
    repeat
      SetLength(Names, Length(Names) + 1);
      Names[High(Names)] := Found.Name;
    until FindNext(Found) <> 0;
  finally
    FindClose(Found);
  end;
  for I := 1 to High(Names) do
  begin
    Name := Names[I];
    J := I - 1;
    while (J >= 0) and (CompareStr(Names[J], Name) > 0) do
    begin
      Names[J + 1] := Names[J];
      Dec(J);
    end;
    Names[J + 1] := Name;
  end;
  Write(Path, ':');
  for Name in Names do
    Write(' ', Name);
  WriteLn;
end;

begin
  { Characters in sets of byte characters. }
  Count := 0;
  for C in 'a1Z_q' do
    if CharInSet(C, ['a'..'z', '_']) then
      Inc(Count);
  WriteLn('CharInSet: ', Count, ' ', CharInSet(AnsiChar('x'), ['x']), ' ', CharInSet(Char($E9), [#$E9]), ' ', CharInSet(Char($0161), ['a'..'z']));
  WriteLn('AnsiPos: ', AnsiPos('world', 'hello world'), ' ', AnsiPos('z', 'abc'));
  A[0] := 1; A[1] := 2; A[2] := 3; A[3] := 4;
  B[0] := 1; B[1] := 2; B[2] := 3; B[3] := 5;
  WriteLn('CompareMem: ', CompareMem(@A[0], @B[0], 3), ' ', CompareMem(@A[0], @B[0], 4));

  { Strings of characters that end with #0. }
  P := @Buffer[0];
  StrPCopy(P, 'Native');
  WriteLn(StrLen(P), ' ', StrPas(P));
  StrCat(P, ' Pascal');
  WriteLn(P, ' ', StrEnd(P) - P);
  StrLCat(P, '!!!!', 14);
  WriteLn(P);
  StrLCopy(@Small[0], P, 3);
  WriteLn(PChar(@Small[0]));
  StrECopy(StrECopy(@Small[0], 'ab'), 'cd');
  WriteLn(PChar(@Small[0]));
  StrPLCopy(@Small[0], 'truncated', 5);
  WriteLn(PChar(@Small[0]));
  StrCopy(@Small[0], P);
  WriteLn(PChar(@Small[0]));
  StrPCopy(P, 'abcdef');
  StrMove(@Buffer[2], @Buffer[0], 4);
  Write(P, ' ');
  StrMove(@Buffer[0], @Buffer[2], 4);
  WriteLn(P);
  WriteLn('StrComp: ', Sgn(StrComp('abc', 'abd')), ' ', StrComp('abc', 'abc'), ' ', Sgn(StrComp('b', 'a')), ' ', Sgn(StrComp('ab', 'abc')));
  WriteLn('StrIComp: ', StrIComp('HeLLo', 'hello'), ' ', Sgn(StrIComp('a', 'B')));
  WriteLn('StrLComp: ', StrLComp('abcX', 'abcY', 3), ' ', Sgn(StrLComp('abcX', 'abcY', 4)), ' ', StrLIComp('ABCx', 'abcy', 3));
  StrPCopy(P, 'banana bread');
  WriteLn('StrScan: ', StrScan(P, 'a') - P, ' ', StrRScan(P, 'a') - P, ' ', StrScan(P, 'z') = nil, ' ', StrScan(P, #0) - P);
  WriteLn('StrPos: ', StrPos(P, 'bread') - P, ' ', StrPos(P, 'nan') - P, ' ', StrPos(P, 'xyz') = nil, ' ', StrPos(P, '') = nil);
  StrUpper(P);
  Write(P, ' ');
  StrLower(P);
  WriteLn(P);
  Q := StrAlloc(10);
  StrCopy(Q, 'nine');
  WriteLn('StrAlloc: ', StrBufSize(Q), ' ', Q);
  StrDispose(Q);
  Q := StrNew('copied');
  WriteLn('StrNew: ', StrBufSize(Q), ' ', Q, ' ', StrNew(nil) = nil);
  StrDispose(Q);
  StrDispose(nil);

  { Directories and searches. }
  WriteLn(IncludeTrailingBackslash('C:\Dir'), ' ', ExcludeTrailingBackslash('C:\Dir\'), ' ', IncludeTrailingBackslash('C:\'));
  WriteLn('ForceDirectories: ', ForceDirectories('Forced\One\Two\'), ' ', DirectoryExists('Forced\One\Two'), ' ', ForceDirectories('Forced\One'));
  WriteLn(RemoveDir('Forced\One\Two'), RemoveDir('Forced\One'), RemoveDir('Forced'));
  try
    ForceDirectories('');
  except
    on E: EInOutError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  CreateDir(Dir);
  CreateDir(Dir + '\Sub');
  MakeFile(Dir + '\b.txt', 3);
  MakeFile(Dir + '\a.txt', 5);
  MakeFile(Dir + '\c.dat', 16);
  Search(Dir + '\*.txt', faAnyFile);
  Search(Dir + '\*', 0);
  Search(Dir + '\*', faDirectory);
  WriteLn(FindFirst(Dir + '\*.none', faAnyFile, R));
  FindClose(R);
  if FindFirst(Dir + '\a.txt', faAnyFile, R) = 0 then
  begin
    WriteLn(R.Name, ' ', R.Size, ' ', R.Attr and faDirectory = 0, ' ', R.Time <> 0, ' ', Abs(R.TimeStamp - Now) < 1);
    WriteLn(FindNext(R));
    FindClose(R);
  end;
  if FindFirst(Dir + '\Sub', faDirectory, R) = 0 then
  begin
    WriteLn(R.Name, ' ', R.Attr and faDirectory <> 0);
    FindClose(R);
  end;
  WriteLn(DeleteFile(Dir + '\a.txt'), DeleteFile(Dir + '\b.txt'), DeleteFile(Dir + '\c.dat'), RemoveDir(Dir + '\Sub'), RemoveDir(Dir));

  { The environment and the time. }
  WriteLn('GetEnvironmentVariable: ', GetEnvironmentVariable('SystemRoot') <> '', ' [', GetEnvironmentVariable('NoSuchVariableOfNativePascal'), ']');
  Started := Now;
  Sleep(50);
  WriteLn('Sleep: ', (Now - Started) * 24 * 60 * 60 * 1000 >= 30);
end.
(* Output:
CharInSet: 3 TRUE TRUE FALSE
AnsiPos: 7 0
CompareMem: TRUE FALSE
6 Native
Native Pascal 13
Native Pascal!
Nat
abcd
trunc
Native Pascal!
ababcd abcdcd
StrComp: -1 0 1 -1
StrIComp: 0 -1
StrLComp: 0 -1 0
StrScan: 1 10 TRUE 12
StrPos: 7 2 TRUE TRUE
BANANA BREAD banana bread
StrAlloc: 10 nine
StrNew: 7 copied TRUE
C:\Dir\ C:\Dir C:\
ForceDirectories: TRUE TRUE TRUE
TRUETRUETRUE
EInOutError: Unable to create directory
FindFirstFiles\*.txt: a.txt b.txt
FindFirstFiles\*: a.txt b.txt c.dat
FindFirstFiles\*: . .. Sub a.txt b.txt c.dat
2
a.txt 5 TRUE TRUE TRUE
18
Sub TRUE
TRUETRUETRUETRUETRUE
GetEnvironmentVariable: TRUE []
Sleep: TRUE
*)
