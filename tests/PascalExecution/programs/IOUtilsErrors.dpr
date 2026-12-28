program IOUtilsErrors;
{ System.IOUtils' errors as Delphi 13 raises them (TO-DO-PAS "Native Pascal: System.IOUtils' Errors as Delphi 13 Raises
  Them"), in a folder of its own under the temporary folder, removed at the end: each exception's class, its message,
  whose last line names the file or folder, and its Path; TPath's names with characters no name has, empty ones and a
  colon past a drive's; TFile's files not there, there when they should not be, in folders not there, with a nil
  encoding; TDirectory's folders not there, not empty, moved and copied onto themselves, listed with patterns that are
  none, and a listing of a relative name, which names the folder in full for files and as given for folders. Names are
  written relative to the test's folder, so that the output is the same on any machine. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Classes, System.Types, System.IOUtils;

var
  Root: string;

procedure Show(const What: string; E: Exception);
var
  Text, Path: string;
begin
  Text := StringReplace(E.Message, Root, '<root>', [rfReplaceAll, rfIgnoreCase]);
  Text := StringReplace(Text, sLineBreak, ' / ', [rfReplaceAll]);
  Path := '';
  if E is EInOutError then
    Path := ' {' + StringReplace(EInOutError(E).Path, Root, '<root>', [rfReplaceAll, rfIgnoreCase]) + '}'
  else if E is EInOutArgumentException then
    Path := ' {' + StringReplace(EInOutArgumentException(E).Path, Root, '<root>', [rfReplaceAll, rfIgnoreCase]) + '}';
  Writeln(What, ': ', E.ClassName, ': ', Text, Path);
end;

var
  A, B, Sub, Missing, Saved: string;
  Files: TStringDynArray;
begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-ioerrors-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Root);
  A := TPath.Combine(Root, 'a.txt');
  B := TPath.Combine(Root, 'b.txt');
  Sub := TPath.Combine(Root, 'sub');
  Missing := TPath.Combine(Root, 'missing');
  TFile.WriteAllText(A, 'a');
  TFile.WriteAllText(B, 'b');
  TDirectory.CreateDirectory(Sub);
  TFile.WriteAllText(TPath.Combine(Sub, 'c.txt'), 'c');

  Writeln('-- TPath');
  try Writeln(TPath.GetFullPath('')); except on E: Exception do Show('GetFullPath empty', E); end;
  try Writeln(TPath.Combine('a<b', 'c')); except on E: Exception do Show('Combine invalid', E); end;
  try Writeln(TPath.Combine('a', 'c|d')); except on E: Exception do Show('Combine invalid 2', E); end;
  try Writeln('[', TPath.Combine('', 'a<b'), '] [', TPath.Combine('a', '*.txt'), ']'); except on E: Exception do Show('Combine empty', E); end;
  try Writeln(TPath.GetFileName('a<b')); except on E: Exception do Show('GetFileName invalid', E); end;
  try Writeln('[', TPath.GetFileName(''), '] [', TPath.GetFileName('a\*.txt'), ']'); except on E: Exception do Show('GetFileName empty', E); end;
  try Writeln(TPath.GetExtension('a|b.txt')); except on E: Exception do Show('GetExtension invalid', E); end;
  try Writeln(TPath.ChangeExtension('a|b.txt', '.x')); except on E: Exception do Show('ChangeExtension invalid', E); end;
  try Writeln(TPath.GetDirectoryName('a<b\c')); except on E: Exception do Show('GetDirectoryName invalid', E); end;
  try Writeln(TPath.GetDirectoryName('')); except on E: Exception do Show('GetDirectoryName empty', E); end;
  try Writeln(TPath.GetFullPath('a<b')); except on E: Exception do Show('GetFullPath invalid', E); end;
  try Writeln(TPath.GetPathRoot('')); except on E: Exception do Show('GetPathRoot empty', E); end;
  try Writeln(TPath.GetPathRoot('a|b')); except on E: Exception do Show('GetPathRoot invalid', E); end;
  try Writeln(TPath.HasExtension('a|b.txt')); except on E: Exception do Show('HasExtension invalid', E); end;
  try Writeln(TPath.IsPathRooted('a*')); except on E: Exception do Show('IsPathRooted wildcard', E); end;

  Writeln('-- TFile');
  try Writeln(TFile.ReadAllText(Missing)); except on E: Exception do Show('ReadAllText missing', E); end;
  try Writeln(TFile.ReadAllText(TPath.Combine(Root, 'a:b'))); except on E: Exception do Show('ReadAllText colon', E); end;
  try Writeln(TFile.ReadAllText(TPath.Combine(Root, 'a?'))); except on E: Exception do Show('ReadAllText wildcard', E); end;
  try TFile.Copy(A, B, False); except on E: Exception do Show('Copy over existing', E); end;
  try TFile.Copy(Missing, TPath.Combine(Root, 'x.txt'), False); except on E: Exception do Show('Copy missing', E); end;
  try TFile.Copy(A, A, True); except on E: Exception do Show('Copy onto itself', E); end;
  try TFile.Move(A, B); except on E: Exception do Show('Move over existing', E); end;
  try TFile.Move(Missing, TPath.Combine(Root, 'y.txt')); except on E: Exception do Show('Move missing', E); end;
  try TFile.Move('', B); except on E: Exception do Show('Move empty', E); end;
  try TFile.Delete(Missing); Writeln('Delete missing: no exception'); except on E: Exception do Show('Delete missing', E); end;
  try TFile.Delete(TPath.Combine(Missing, 'x.txt')); except on E: Exception do Show('Delete no folder', E); end;
  try Writeln(TFile.GetSize(Missing)); except on E: Exception do Show('GetSize missing', E); end;
  try Writeln(Integer(TFile.GetAttributes(Missing) = [])); except on E: Exception do Show('GetAttributes missing', E); end;
  try Writeln(TFile.GetLastWriteTime(Missing) > 0); except on E: Exception do Show('GetLastWriteTime missing', E); end;
  try TFile.SetLastWriteTime(Missing, Now); except on E: Exception do Show('SetLastWriteTime missing', E); end;
  try TFile.WriteAllText(TPath.Combine(Missing, 'z.txt'), 'z'); except on E: Exception do Show('WriteAllText no folder', E); end;
  try TFile.WriteAllText(A, 'x', nil); except on E: Exception do Show('WriteAllText nil encoding', E); end;
  try TFile.WriteAllText('', 'x', nil); except on E: Exception do Show('WriteAllText empty, nil encoding', E); end;
  try Writeln(TFile.ReadAllText(A, nil)); except on E: Exception do Show('ReadAllText nil encoding', E); end;
  try TFile.AppendAllText(A, 'x', nil); except on E: Exception do Show('AppendAllText nil encoding', E); end;
  try TFile.Create('').Free; except on E: Exception do Show('Create empty', E); end;
  try TFile.Create(TPath.Combine(Missing, 'w.txt')).Free; except on E: Exception do Show('Create no folder', E); end;
  try TFile.OpenRead(Missing).Free; except on E: Exception do Show('OpenRead missing', E); end;
  try TFile.OpenWrite(Missing).Free; except on E: Exception do Show('OpenWrite missing', E); end;
  try TFile.Open(A, TFileMode.fmCreateNew).Free; except on E: Exception do Show('Open fmCreateNew existing', E); end;
  try TFile.Open(Missing, TFileMode.fmTruncate).Free; except on E: Exception do Show('Open fmTruncate missing', E); end;
  try TFile.Replace(A, A, ''); except on E: Exception do Show('Replace onto itself', E); end;
  try TFile.Replace(A, Missing, ''); except on E: Exception do Show('Replace missing', E); end;
  try TFile.Replace(A, A, TPath.Combine(Root, 'a.bak')); except on E: Exception do Show('Replace onto itself, a backup', E); end;
  try TFile.Replace(A, Missing, TPath.Combine(Root, 'a.bak')); except on E: Exception do Show('Replace missing, a backup', E); end;
  try TFile.Replace(A, B, TPath.Combine(Missing, 'b.bak')); except on E: Exception do Show('Replace, a backup in no folder', E); end;

  Writeln('-- TDirectory');
  try TDirectory.Delete(Sub, False); except on E: Exception do Show('Delete not empty', E); end;
  try TDirectory.Delete(Missing); except on E: Exception do Show('Directory delete missing', E); end;
  try TDirectory.Delete(A); except on E: Exception do Show('Directory delete a file', E); end;
  try Files := TDirectory.GetFiles(Missing); Writeln(Length(Files)); except on E: Exception do Show('GetFiles missing', E); end;
  try Files := TDirectory.GetFiles(Root, ''); Writeln(Length(Files)); except on E: Exception do Show('GetFiles empty pattern', E); end;
  try Files := TDirectory.GetFiles(Root, 'a|b'); Writeln(Length(Files)); except on E: Exception do Show('GetFiles invalid pattern', E); end;
  try Files := TDirectory.GetFiles(Root, 'a\b'); Writeln(Length(Files)); except on E: Exception do Show('GetFiles pattern with a folder', E); end;
  try Files := TDirectory.GetFiles(''); Writeln(Length(Files)); except on E: Exception do Show('GetFiles empty', E); end;
  try Files := TDirectory.GetDirectories(Missing); Writeln(Length(Files)); except on E: Exception do Show('GetDirectories missing', E); end;
  Saved := TDirectory.GetCurrentDirectory;
  TDirectory.SetCurrentDirectory(Root);
  try Files := TDirectory.GetFiles('none'); Writeln(Length(Files)); except on E: Exception do Show('GetFiles relative', E); end;
  try Files := TDirectory.GetDirectories('none'); Writeln(Length(Files)); except on E: Exception do Show('GetDirectories relative', E); end;
  try Files := TDirectory.GetFileSystemEntries('none'); Writeln(Length(Files)); except on E: Exception do Show('GetFileSystemEntries relative', E); end;
  try TDirectory.Move('none', 'other'); except on E: Exception do Show('Directory move relative', E); end;
  TDirectory.SetCurrentDirectory(Saved);
  try TDirectory.Move(Sub, Sub); except on E: Exception do Show('Directory move onto itself', E); end;
  try TDirectory.Move(Sub, Root); except on E: Exception do Show('Directory move onto existing', E); end;
  try TDirectory.Move(Missing, TPath.Combine(Root, 'v')); except on E: Exception do Show('Directory move missing', E); end;
  try TDirectory.Copy(Sub, Sub); except on E: Exception do Show('Directory copy onto itself', E); end;
  try TDirectory.Copy(Missing, TPath.Combine(Root, 'u')); except on E: Exception do Show('Directory copy missing', E); end;
  try TDirectory.CreateDirectory(''); except on E: Exception do Show('CreateDirectory empty', E); end;
  try TDirectory.CreateDirectory(A); except on E: Exception do Show('CreateDirectory over a file', E); end;
  try TDirectory.CreateDirectory(TPath.Combine(Root, 'x|y')); except on E: Exception do Show('CreateDirectory invalid', E); end;
  try TDirectory.SetCurrentDirectory(Missing); except on E: Exception do Show('SetCurrentDirectory missing', E); end;
  try Writeln(TDirectory.IsEmpty(Missing)); except on E: Exception do Show('IsEmpty missing', E); end;
  try Writeln(TDirectory.GetParent('')); except on E: Exception do Show('GetParent empty', E); end;
  try Writeln(TDirectory.GetParent('a|b')); except on E: Exception do Show('GetParent invalid', E); end;
  try Writeln(TDirectory.GetLastWriteTime(Missing) > 0); except on E: Exception do Show('GetLastWriteTime missing', E); end;
  TDirectory.Delete(Root, True);
  Writeln('cleaned up: ', not TDirectory.Exists(Root));
end.

(* Output:
-- TPath
GetFullPath empty: EInOutArgumentException: Invalid characters in path / [] {}
Combine invalid: EInOutArgumentException: Invalid characters in path / [a<b] {a<b}
Combine invalid 2: EInOutArgumentException: Invalid characters in path / [c|d] {c|d}
[a<b] [a\*.txt]
GetFileName invalid: EInOutArgumentException: Invalid characters in path / [a<b] {a<b}
[] [*.txt]
GetExtension invalid: EInOutArgumentException: Invalid characters in file name / [a|b.txt] {a|b.txt}
ChangeExtension invalid: EInOutArgumentException: Invalid characters in path / [a|b.txt] {a|b.txt}
GetDirectoryName invalid: EInOutArgumentException: Invalid characters in file name / [a<b\c] {a<b\c}
GetDirectoryName empty: EInOutArgumentException: File name is empty {}
GetFullPath invalid: EInOutArgumentException: Invalid characters in path / [a<b] {a<b}
GetPathRoot empty: EInOutArgumentException: Path is empty {}
GetPathRoot invalid: EInOutArgumentException: Invalid characters in path / [a|b] {a|b}
HasExtension invalid: EInOutArgumentException: Invalid characters in path / [a|b.txt] {a|b.txt}
IsPathRooted wildcard: EInOutArgumentException: Invalid characters in path / [a*] {a*}
-- TFile
ReadAllText missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
ReadAllText colon: EDirectoryNotFoundException: The specified path was not found / [a:b] {a:b}
ReadAllText wildcard: EInOutArgumentException: Invalid characters in path / [<root>\a?] {<root>\a?}
Copy over existing: EInOutError: The specified file already exists / [<root>\b.txt] {<root>\b.txt}
Copy missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
Copy onto itself: EInOutError: The process cannot access the file because it is being used by another process / [<root>\a.txt] {<root>\a.txt}
Move over existing: EInOutError: The specified file already exists / [<root>\b.txt] {<root>\b.txt}
Move missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
Move empty: EInOutArgumentException: Path is empty {}
Delete missing: EInOutError: The system cannot find the file specified / [<root>\missing] {<root>\missing}
Delete no folder: EDirectoryNotFoundException: The specified path was not found / [<root>\missing\x.txt] {<root>\missing\x.txt}
-1
GetAttributes missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
GetLastWriteTime missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
SetLastWriteTime missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
WriteAllText no folder: EDirectoryNotFoundException: The specified path was not found / [<root>\missing\z.txt] {<root>\missing\z.txt}
WriteAllText nil encoding: EInOutArgumentException: Parameter Encoding cannot be nil {}
WriteAllText empty, nil encoding: EInOutArgumentException: Parameter Encoding cannot be nil {}
ReadAllText nil encoding: EInOutArgumentException: Parameter Encoding cannot be nil {}
AppendAllText nil encoding: EInOutArgumentException: Parameter Encoding cannot be nil {}
Create empty: EInOutArgumentException: Path is empty {}
Create no folder: EDirectoryNotFoundException: The specified path was not found / [<root>\missing\w.txt] {<root>\missing\w.txt}
OpenRead missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
OpenWrite missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
Open fmCreateNew existing: EInOutError: The specified file already exists / [<root>\a.txt] {<root>\a.txt}
Open fmTruncate missing: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
Replace onto itself: EInOutArgumentException: Path is empty {}
Replace missing: EInOutArgumentException: Path is empty {}
Replace onto itself, a backup: EInOutError: The source file is the same as the destination file / [<root>\a.txt] {<root>\a.txt}
Replace missing, a backup: EFileNotFoundException: The specified file was not found / [<root>\missing] {<root>\missing}
Replace, a backup in no folder: EDirectoryNotFoundException: The specified path was not found / [<root>\missing\b.bak] {<root>\missing\b.bak}
-- TDirectory
Delete not empty: EInOutError: The specified directory is not empty / [<root>\sub] {<root>\sub}
Directory delete missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
Directory delete a file: EInOutError: The specified directory name is invalid / [<root>\a.txt] {<root>\a.txt}
GetFiles missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
GetFiles empty pattern: EInOutArgumentException: Search pattern is empty {}
GetFiles invalid pattern: EInOutArgumentException: Invalid characters in search pattern / [a|b] {a|b}
GetFiles pattern with a folder: EInOutArgumentException: Invalid characters in search pattern / [a\b] {a\b}
GetFiles empty: EInOutArgumentException: Path is empty {}
GetDirectories missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
GetFiles relative: EDirectoryNotFoundException: The specified path was not found / [<root>\none] {<root>\none}
GetDirectories relative: EDirectoryNotFoundException: The specified path was not found / [none] {none}
GetFileSystemEntries relative: EDirectoryNotFoundException: The specified path was not found / [<root>\none] {<root>\none}
Directory move relative: EDirectoryNotFoundException: The specified path was not found / [<root>\none] {<root>\none}
Directory move onto itself: EInOutError: The specified directory already exists / [<root>\sub] {<root>\sub}
Directory move onto existing: EInOutError: The specified directory already exists / [<root>] {<root>}
Directory move missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
Directory copy onto itself: EInOutError: The source directory is the same as the destination directory / [<root>\sub] {<root>\sub}
Directory copy missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
CreateDirectory empty: EInOutArgumentException: Path is empty {}
CreateDirectory over a file: EInOutError: Cannot create a file when that file already exists / [<root>\a.txt] {<root>\a.txt}
CreateDirectory invalid: EInOutArgumentException: Invalid characters in path / [x|y] {x|y}
SetCurrentDirectory missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
IsEmpty missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
GetParent empty: EInOutArgumentException: Path is empty {}
GetParent invalid: EInOutArgumentException: Invalid characters in path / [a|b] {a|b}
GetLastWriteTime missing: EDirectoryNotFoundException: The specified path was not found / [<root>\missing] {<root>\missing}
cleaned up: TRUE
*)
