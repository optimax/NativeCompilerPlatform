program IOUtils;
{ System.IOUtils (TO-DO-PAS "Native Pascal: System.IOUtils"), in a folder of its own under the temporary folder, removed
  at the end: TPath's names (combined, split, their roots, extensions and patterns, their characters checked), TFile's
  files written and read whole in encodings with their preambles, appended to, opened in each mode, copied, moved,
  replaced and deleted, their attributes and times; TDirectory's folders made, listed with patterns, options and
  predicates, copied, moved and deleted with their contents; Delphi's exceptions where a name is none or is not there.
  Names are written relative to the test's folder, so that the output is the same on any machine. }
uses
  System.SysUtils, System.Classes, System.Types, System.DateUtils, System.Generics.Collections, System.IOUtils;

var
  Root: string;

{ A name relative to the test's folder. }
function R(const Name: string): string;
begin
  Result := Copy(Name, Length(Root) + 2, MaxInt);
end;

{ An exception's message, the names in it relative to the test's folder, its lines joined. }
function Message(E: Exception): string;
begin
  Result := StringReplace(StringReplace(E.Message, Root, '<root>', [rfReplaceAll, rfIgnoreCase]), sLineBreak, ' / ',
    [rfReplaceAll]);
end;

{ Names relative to the test's folder, sorted, joined. }
function Names(const List: TStringDynArray): string;
var
  Sorted: TStringDynArray;
  I: Integer;
begin
  Sorted := Copy(List);
  TArray.Sort<string>(Sorted);
  Result := '';
  for I := 0 to High(Sorted) do
  begin
    if I > 0 then
      Result := Result + ' ';
    Result := Result + R(Sorted[I]);
  end;
  Result := '[' + Result + ']';
end;

procedure Paths;
begin
  WriteLn('-- TPath');
  WriteLn(TPath.Combine('C:\a', 'b.txt'), ' ', TPath.Combine('C:\a\', 'b'), ' ', TPath.Combine('C:', 'b'), ' ',
    TPath.Combine('x', 'C:\y'), ' ', TPath.Combine(['a', 'b', 'c.txt']), ' [', TPath.Combine('', ''), ']');
  WriteLn(TPath.GetFileName('C:\a\b.txt'), ' ', TPath.GetExtension('C:\a\b.txt'), ' [', TPath.GetExtension('C:\a.b\c'), '] ',
    TPath.GetFileNameWithoutExtension('C:\a\b.tar.gz'), ' ', TPath.ChangeExtension('C:\a\b.txt', 'md'), ' ',
    TPath.ChangeExtension('b.txt', '.bak'), ' ', TPath.ChangeExtension('b.txt', ''));
  WriteLn(TPath.GetDirectoryName('C:\a\b.txt'), ' ', TPath.GetPathRoot('C:\a\b'), ' ', TPath.GetPathRoot('C:a'), ' ',
    TPath.GetPathRoot('\\srv\share\x'), ' ', TPath.GetPathRoot('\x'), ' [', TPath.GetPathRoot('a\b'), ']');
  WriteLn(TPath.HasExtension('a.'), ' ', TPath.HasExtension('a.b'), ' ', TPath.IsPathRooted('\x'), ' ', TPath.IsPathRooted('x'), ' ',
    TPath.IsRelativePath('C:x'), ' ', TPath.IsRelativePath('C:\x'), ' ', TPath.IsUNCPath('\\srv\share'), ' ',
    TPath.IsDriveRooted('d:'), ' ', Ord(TPath.GetExtendedPrefix('\\?\C:\x')));
  WriteLn(TPath.MatchesPattern('Report.TXT', '*.txt', False), ' ', TPath.MatchesPattern('Report.TXT', '*.txt', True), ' ',
    TPath.MatchesPattern('a1b', 'a?b', True), ' ', TPath.MatchesPattern('ab', 'a?b', True), ' ', TPath.MatchesPattern('x', '*', True));
  WriteLn(TPath.DirectorySeparatorChar, TPath.AltDirectorySeparatorChar, TPath.ExtensionSeparatorChar, TPath.PathSeparator,
    TPath.VolumeSeparatorChar, ' ', Length(TPath.GetInvalidPathChars), ' ', Length(TPath.GetInvalidFileNameChars), ' ',
    TPath.IsValidPathChar('|'), ' ', TPath.IsValidFileNameChar(':'), ' ', TPath.HasValidPathChars('a*', True), ' ',
    TPath.HasValidPathChars('a*', False), ' ', TPath.HasValidFileNameChars('a\b', False));
  WriteLn(Length(TPath.GetRandomFileName), ' ', TPath.GetRandomFileName[9], ' ', TPath.GetRandomFileName <> TPath.GetRandomFileName,
    ' ', TPath.GetTempPath = IncludeTrailingPathDelimiter(TPath.GetTempPath), ' ', TPath.GetHomePath <> '', ' ',
    TPath.GetDocumentsPath <> '', ' ', TPath.DriveExists(TPath.GetTempPath));
  WriteLn(SameText(TPath.GetFullPath('x\..\y.txt'), IncludeTrailingPathDelimiter(GetCurrentDir) + 'y.txt'));
  try
    TPath.GetFullPath('a|b');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;
end;

procedure Files;
var
  F, G: string;
  Bytes: TBytes;
  Lines: TStringDynArray;
  Stream: TFileStream;
  Time: TDateTime;
  Attributes: TFileAttributes;
begin
  WriteLn('-- TFile');
  F := TPath.Combine(Root, 'a.txt');
  TFile.WriteAllText(F, 'héllo' + sLineBreak + 'world');
  WriteLn(TFile.Exists(F), ' ', TFile.Exists(F + '.no'), ' ', TFile.Exists(''), ' ', TFile.GetSize(F), ' ',
    TFile.ReadAllText(F) = 'héllo' + sLineBreak + 'world');
  TFile.WriteAllText(F, 'été', TEncoding.Unicode);
  Bytes := TFile.ReadAllBytes(F);
  WriteLn(Length(Bytes), ' ', Bytes[0], ' ', Bytes[1], ' ', TFile.ReadAllText(F), ' ', TFile.ReadAllText(F, TEncoding.Unicode));
  TFile.AppendAllText(F, '!', TEncoding.Unicode);
  WriteLn(TFile.ReadAllText(F), ' ', TFile.GetSize(F));
  TFile.WriteAllText(F, 'ü', TEncoding.UTF8);
  Bytes := TFile.ReadAllBytes(F);
  WriteLn(Length(Bytes), ' ', Bytes[0], ' ', Bytes[1], ' ', Bytes[2], ' ', TFile.ReadAllText(F));
  TFile.WriteAllBytes(F, TBytes.Create(65, 66, 67));
  TFile.AppendAllText(F, 'é');
  WriteLn(TFile.ReadAllText(F), ' ', TFile.GetSize(F));
  G := TPath.Combine(Root, 'lines.txt');
  TFile.WriteAllLines(G, ['one', 'two', '']);
  Lines := TFile.ReadAllLines(G);
  WriteLn(Length(Lines), ' ', Lines[0], ' ', Lines[1], ' [', Lines[2], '] ', TFile.GetSize(G));
  TFile.WriteAllText(G, 'a' + #13 + 'b' + #10 + 'c' + #13#10);
  WriteLn(Length(TFile.ReadAllLines(G)), ' ', String.Join(',', TFile.ReadAllLines(G)));

  WriteLn('-- modes');
  G := TPath.Combine(Root, 'n.bin');
  Stream := TFile.Open(G, TFileMode.fmCreateNew);
  Stream.WriteBuffer(Bytes[0], 3);
  Stream.Free;
  try
    TFile.Open(G, TFileMode.fmCreateNew).Free;
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;
  Stream := TFile.Open(G, TFileMode.fmAppend);
  WriteLn(Stream.Position, ' ', Stream.Size);
  Stream.WriteBuffer(Bytes[0], 1);
  Stream.Free;
  Stream := TFile.OpenRead(G);
  WriteLn(Stream.Size);
  Stream.Free;
  Stream := TFile.Open(G, TFileMode.fmTruncate);
  WriteLn(Stream.Size);
  Stream.Free;
  Stream := TFile.Open(TPath.Combine(Root, 'm.bin'), TFileMode.fmOpenOrCreate, TFileAccess.faReadWrite, TFileShare.fsRead);
  WriteLn(Stream.Size, ' ', TFile.Exists(TPath.Combine(Root, 'm.bin')));
  Stream.Free;
  Stream := TFile.Create(G);
  Stream.WriteBuffer(Bytes[0], 2);
  Stream.Free;
  Stream := TFile.OpenWrite(G);
  WriteLn(Stream.Position, ' ', Stream.Size);
  Stream.Free;
  try
    TFile.Open(TPath.Combine(Root, 'none.bin'), TFileMode.fmOpen).Free;
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;

  WriteLn('-- copies');
  TFile.WriteAllText(F, 'first');
  TFile.Copy(F, TPath.Combine(Root, 'b.txt'));
  try
    TFile.Copy(F, TPath.Combine(Root, 'b.txt'));
  except
    on E: EInOutError do
      WriteLn(E.ClassName, ': ', E.ErrorCode <> 0);
  end;
  TFile.WriteAllText(F, 'second');
  TFile.Copy(F, TPath.Combine(Root, 'b.txt'), True);
  TFile.Move(TPath.Combine(Root, 'b.txt'), TPath.Combine(Root, 'c.txt'));
  WriteLn(TFile.Exists(TPath.Combine(Root, 'b.txt')), ' ', TFile.ReadAllText(TPath.Combine(Root, 'c.txt')));
  TFile.WriteAllText(F, 'third');
  TFile.Replace(F, TPath.Combine(Root, 'c.txt'), TPath.Combine(Root, 'c.bak'));
  WriteLn(TFile.Exists(F), ' ', TFile.ReadAllText(TPath.Combine(Root, 'c.txt')), ' ', TFile.ReadAllText(TPath.Combine(Root, 'c.bak')));
  TFile.Delete(TPath.Combine(Root, 'c.bak'));
  WriteLn(TFile.Exists(TPath.Combine(Root, 'c.bak')));
  try
    TFile.Delete(TPath.Combine(Root, 'c.bak'));
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;
  try
    TFile.ReadAllText(TPath.Combine(Root, 'a|b'));
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;
  try
    TFile.WriteAllText('', 'x');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;

  WriteLn('-- attributes and times');
  F := TPath.Combine(Root, 'c.txt');
  TFile.SetAttributes(F, [TFileAttribute.faReadOnly]);
  Attributes := TFile.GetAttributes(F);
  WriteLn(TFileAttribute.faReadOnly in Attributes, ' ', TFileAttribute.faHidden in Attributes, ' ', TFileAttribute.faDirectory in Attributes);
  { Windows' own bits, as FindFirst gives them. }
  WriteLn(Length(TDirectory.GetFiles(Root, 'c.txt', TSearchOption.soTopDirectoryOnly,
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      Result := SearchRec.Attr and (System.SysUtils.faReadOnly or System.SysUtils.faHidden) = System.SysUtils.faReadOnly;
    end)));
  TFile.SetAttributes(F, []);
  Attributes := TFile.GetAttributes(F);
  WriteLn(TFileAttribute.faReadOnly in Attributes, ' ', TFileAttribute.faNormal in Attributes);
  Time := EncodeDateTime(2020, 5, 17, 12, 34, 56, 789);
  TFile.SetLastWriteTimeUtc(F, Time);
  TFile.SetCreationTimeUtc(F, IncDay(Time, -1));
  TFile.SetLastAccessTimeUtc(F, IncDay(Time, 1));
  WriteLn(FormatDateTime('yyyy-mm-dd hh:nn:ss.zzz', TFile.GetLastWriteTimeUtc(F)), ' ',
    FormatDateTime('yyyy-mm-dd', TFile.GetCreationTimeUtc(F)), ' ', FormatDateTime('yyyy-mm-dd', TFile.GetLastAccessTimeUtc(F)));
  TFile.SetLastWriteTime(F, Time);
  WriteLn(SameDateTime(TFile.GetLastWriteTime(F), Time), ' ',
    SameDateTime(TFile.GetLastWriteTimeUtc(F), TTimeZone.Local.ToUniversalTime(Time)));
end;

procedure Directories;
var
  D, Saved: string;
begin
  WriteLn('-- TDirectory');
  D := TPath.Combine(Root, 'tree');
  TDirectory.CreateDirectory(TPath.Combine(D, 'sub\deep'));
  TDirectory.CreateDirectory(TPath.Combine(D, 'other'));
  TFile.WriteAllText(TPath.Combine(D, 'one.txt'), '1');
  TFile.WriteAllText(TPath.Combine(D, 'two.log'), '22');
  TFile.WriteAllText(TPath.Combine(D, 'sub\three.txt'), '333');
  TFile.WriteAllText(TPath.Combine(D, 'sub\deep\four.txt'), '4444');
  WriteLn(TDirectory.Exists(D), ' ', TDirectory.Exists(TPath.Combine(D, 'none')), ' ', TDirectory.IsEmpty(D), ' ',
    TDirectory.IsEmpty(TPath.Combine(D, 'other')));
  WriteLn(Names(TDirectory.GetFiles(D)));
  WriteLn(Names(TDirectory.GetFiles(D, '*.txt')));
  WriteLn(Names(TDirectory.GetFiles(D, '*.txt', TSearchOption.soAllDirectories)));
  WriteLn(Names(TDirectory.GetDirectories(D)));
  WriteLn(Names(TDirectory.GetDirectories(D, '*', TSearchOption.soAllDirectories)));
  WriteLn(Names(TDirectory.GetFileSystemEntries(D)));
  WriteLn(Names(TDirectory.GetFiles(D, TSearchOption.soAllDirectories,
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      Result := SearchRec.Size >= 3;
    end)));
  WriteLn(Names(TDirectory.GetFileSystemEntries(D, 't*', TSearchOption.soAllDirectories, nil)));
  WriteLn(R(TDirectory.GetParent(TPath.Combine(D, 'sub'))), ' ', R(TDirectory.GetParent(TPath.Combine(D, 'sub\'))), ' [',
    TDirectory.GetParent('C:\'), '] ', TDirectory.GetDirectoryRoot(D) = TPath.GetPathRoot(D));
  Saved := TDirectory.GetCurrentDirectory;
  TDirectory.SetCurrentDirectory(D);
  WriteLn(SameText(TDirectory.GetCurrentDirectory, D), ' ', TFile.Exists('one.txt'));
  TDirectory.SetCurrentDirectory(Saved);
  WriteLn(Length(TDirectory.GetLogicalDrives) > 0, ' ', TDirectory.GetLogicalDrives[0][2] = ':');
  TDirectory.SetLastWriteTime(TPath.Combine(D, 'other'), EncodeDateTime(2021, 3, 4, 5, 6, 7, 0));
  WriteLn(FormatDateTime('yyyy-mm-dd hh:nn:ss', TDirectory.GetLastWriteTime(TPath.Combine(D, 'other'))), ' ',
    TFileAttribute.faDirectory in TDirectory.GetAttributes(D));
  TDirectory.Copy(D, TPath.Combine(Root, 'copy'));
  WriteLn(Names(TDirectory.GetFileSystemEntries(TPath.Combine(Root, 'copy'), '*', TSearchOption.soAllDirectories, nil)));
  TDirectory.Move(TPath.Combine(Root, 'copy'), TPath.Combine(Root, 'moved'));
  WriteLn(TDirectory.Exists(TPath.Combine(Root, 'copy')), ' ', TFile.ReadAllText(TPath.Combine(Root, 'moved\sub\deep\four.txt')));
  try
    TDirectory.Delete(D);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;
  TDirectory.Delete(TPath.Combine(D, 'other'));
  TDirectory.Delete(D, True);
  WriteLn(TDirectory.Exists(D), ' ', Names(TDirectory.GetDirectories(Root)));
  try
    TDirectory.GetFiles(D);
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E), ' ', E is EInOutError);
  end;
  try
    TDirectory.GetFiles(Root, 'a|b');
  except
    on E: Exception do
      WriteLn(E.ClassName, ': ', Message(E));
  end;
end;

begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-ioutils-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Root);
  try
    Paths;
    Files;
    Directories;
  finally
    TDirectory.Delete(Root, True);
  end;
  WriteLn('removed: ', not TDirectory.Exists(Root));
end.

(* Output:
-- TPath
C:\a\b.txt C:\a\b C:b C:\y a\b\c.txt []
b.txt .txt [] b.tar C:\a\b.md b.bak b.
C:\a C:\ C: \\srv\share \ [a]
TRUE TRUE TRUE FALSE FALSE FALSE TRUE TRUE 1
TRUE FALSE TRUE FALSE TRUE
\/.;: 36 41 FALSE FALSE TRUE FALSE FALSE
12 . TRUE TRUE TRUE TRUE TRUE
TRUE
EInOutArgumentException: Invalid characters in path / [a|b]
-- TFile
TRUE FALSE FALSE 13 TRUE
8 255 254 été été
été! 10
5 239 187 191 ü
ABCé 5
3 one two [] 12
3 a,b,c
-- modes
EInOutError: The specified file already exists / [<root>\n.bin]
3 3
4
0
0 TRUE
0 2
EFileNotFoundException: The specified file was not found / [<root>\none.bin]
-- copies
EInOutError: FALSE
FALSE second
FALSE third second
FALSE
EInOutError: The system cannot find the file specified / [<root>\c.bak]
EInOutArgumentException: Invalid characters in path / [a|b]
EInOutArgumentException: Path is empty
-- attributes and times
TRUE FALSE FALSE
1
FALSE TRUE
2020-05-17 12:34:56.789 2020-05-16 2020-05-18
TRUE TRUE
-- TDirectory
TRUE FALSE FALSE TRUE
[tree\one.txt tree\two.log]
[tree\one.txt]
[tree\one.txt tree\sub\deep\four.txt tree\sub\three.txt]
[tree\other tree\sub]
[tree\other tree\sub tree\sub\deep]
[tree\one.txt tree\other tree\sub tree\two.log]
[tree\sub\deep\four.txt tree\sub\three.txt]
[tree\sub\three.txt tree\two.log]
tree tree\sub [] TRUE
TRUE TRUE
TRUE TRUE
2021-03-04 05:06:07 TRUE
[copy\one.txt copy\other copy\sub copy\sub\deep copy\sub\deep\four.txt copy\sub\three.txt copy\two.log]
FALSE 4444
EInOutError: The specified directory is not empty / [<root>\tree]
FALSE [moved]
EDirectoryNotFoundException: The specified path was not found / [<root>\tree] TRUE
EInOutArgumentException: Invalid characters in search pattern / [a|b]
removed: TRUE
*)
