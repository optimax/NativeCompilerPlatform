program IOUtilsNames;
{ System.IOUtils' names as Delphi 13's TPath splits them (TO-DO-PAS "Native Pascal: System.IOUtils' Results as Delphi
  13's"): for each name, empty, relative, with points, both separators, a share's, a drive's, with an extended prefix
  (\\?\, \\?\UNC\, \\.\), with a colon past a drive's and blanks around it: its file name, without its extension, its
  extension, whether it has one, the extension changed, its folder, its root, its full name and its parent folder, and
  whether it is rooted, a share's, a drive's or relative, its prefix and its characters' validity; an exception's class
  where Delphi's raises one; and names combined. A name relative to a drive's current folder (\a, C:a) is not made
  full, so that the output is the same on any machine; the current folder, the temporary one, is printed as <cur>. }
{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.IOUtils;

const
  Names: array[0..30] of string = ('', ' ', 'a', 'a.', '.a', 'a.b', 'a.b.c', 'a\b', 'a/b', '\a', '/a', '\\srv\share',
    '\\srv\share\x', '\\srv\share\x\y.z', '//srv/share/x', 'C:', 'C:a', 'C:\', 'C:\a', 'C:\a\', 'C:\a.b\c', 'C:/a/b.c',
    '\\?\C:\x', '\\?\C:\', '\\?\UNC\srv\share\x', '\\.\C:\x', 'a.b:c', ' C:\a\b ', 'a\b.', 'C:\a\b\..\c.txt', 'x:y');
  { The names whose full name does not depend on a drive's current folder. }
  Full: array[0..30] of Boolean = (True, True, True, True, True, True, True, True, True, False, False, True, True, True,
    True, False, False, True, True, True, True, True, True, True, True, True, True, True, True, True, False);

var
  Cur, Saved: string;

function Safe(const F: TFunc<string>): string;
begin
  try
    Result := '[' + StringReplace(F(), Cur, '<cur>', [rfIgnoreCase]) + ']';
  except
    on E: Exception do
      Result := '!' + E.ClassName;
  end;
end;

function B(Value: Boolean): string;
begin
  Result := BoolToStr(Value, True);
end;

var
  I: Integer;
  N: string;
begin
  Saved := GetCurrentDir;
  Cur := ExcludeTrailingPathDelimiter(TPath.GetTempPath);
  SetCurrentDir(Cur);
  for I := Low(Names) to High(Names) do
  begin
    N := Names[I];
    Writeln('<', N, '>');
    Writeln('  name ', Safe(function: string begin Result := TPath.GetFileName(N) end), ' ',
      Safe(function: string begin Result := TPath.GetFileNameWithoutExtension(N) end), ' ',
      Safe(function: string begin Result := TPath.GetExtension(N) end), ' ',
      Safe(function: string begin Result := B(TPath.HasExtension(N)) end), ' ',
      Safe(function: string begin Result := TPath.ChangeExtension(N, '.x') end), ' ',
      Safe(function: string begin Result := TPath.ChangeExtension(N, 'y') end), ' ',
      Safe(function: string begin Result := TPath.ChangeExtension(N, '') end));
    if Full[I] then
      Writeln('  dir ', Safe(function: string begin Result := TPath.GetDirectoryName(N) end), ' ',
        Safe(function: string begin Result := TPath.GetPathRoot(N) end), ' ',
        Safe(function: string begin Result := TPath.GetFullPath(N) end), ' ',
        Safe(function: string begin Result := TDirectory.GetParent(N) end))
    else
      Writeln('  dir ', Safe(function: string begin Result := TPath.GetDirectoryName(N) end), ' ',
        Safe(function: string begin Result := TPath.GetPathRoot(N) end));
    Writeln('  is ', Safe(function: string begin Result := B(TPath.IsPathRooted(N)) end), ' ',
      Safe(function: string begin Result := B(TPath.IsUNCPath(N)) end), ' ',
      Safe(function: string begin Result := B(TPath.IsUNCRooted(N)) end), ' ',
      Safe(function: string begin Result := B(TPath.IsDriveRooted(N)) end), ' ',
      Safe(function: string begin Result := B(TPath.IsRelativePath(N)) end), ' ',
      Safe(function: string begin Result := IntToStr(Ord(TPath.GetExtendedPrefix(N))) end), ' ',
      Safe(function: string begin Result := B(TPath.HasValidPathChars(N, False)) end), ' ',
      Safe(function: string begin Result := B(TPath.HasValidFileNameChars(N, False)) end));
  end;
  Writeln('combine ', Safe(function: string begin Result := TPath.Combine(['a']) end), ' ',
    Safe(function: string begin Result := TPath.Combine([]) end), ' ',
    Safe(function: string begin Result := TPath.Combine('a', '\b') end), ' ',
    Safe(function: string begin Result := TPath.Combine('a', '/b') end), ' ',
    Safe(function: string begin Result := TPath.Combine('C:', 'b') end), ' ',
    Safe(function: string begin Result := TPath.Combine('a/', 'b') end), ' ',
    Safe(function: string begin Result := TPath.Combine('a', '\\?\C:\b') end), ' ',
    Safe(function: string begin Result := TPath.Combine('a', 'C:b') end), ' ',
    Safe(function: string begin Result := TPath.Combine('a', 'b', 'c') end));
  SetCurrentDir(Saved);
end.

(* Output:
<>
  name [] [] [] [False] [] [] []
  dir !EInOutArgumentException !EInOutArgumentException !EInOutArgumentException !EInOutArgumentException
  is [False] [False] [False] [False] [True] [0] [True] [True]
< >
  name [ ] [ ] [] [False] [ .x] [ .y] [ .]
  dir !EInOutArgumentException !EInOutArgumentException !EInOutArgumentException !EInOutArgumentException
  is [False] [False] [False] [False] [True] [0] [True] [True]
<a>
  name [a] [a] [] [False] [a.x] [a.y] [a.]
  dir [] [] [<cur>\a] [<cur>]
  is [False] [False] [False] [False] [True] [0] [True] [True]
<a.>
  name [a.] [a] [.] [True] [a.x] [a.y] [a.]
  dir [] [] [<cur>\a] [<cur>]
  is [False] [False] [False] [False] [True] [0] [True] [True]
<.a>
  name [.a] [] [.a] [True] [.x] [.y] [.]
  dir [] [] [<cur>\.a] [<cur>]
  is [False] [False] [False] [False] [True] [0] [True] [True]
<a.b>
  name [a.b] [a] [.b] [True] [a.x] [a.y] [a.]
  dir [] [] [<cur>\a.b] [<cur>]
  is [False] [False] [False] [False] [True] [0] [True] [True]
<a.b.c>
  name [a.b.c] [a.b] [.c] [True] [a.b.x] [a.b.y] [a.b.]
  dir [] [] [<cur>\a.b.c] [<cur>]
  is [False] [False] [False] [False] [True] [0] [True] [True]
<a\b>
  name [b] [b] [] [False] [a\b.x] [a\b.y] [a\b.]
  dir [a] [a] [<cur>\a\b] [<cur>\a]
  is [False] [False] [False] [False] [True] [0] [True] [False]
<a/b>
  name [b] [b] [] [False] [a/b.x] [a/b.y] [a/b.]
  dir [a] [a] [<cur>\a\b] [<cur>\a]
  is [False] [False] [False] [False] [True] [0] [True] [False]
<\a>
  name [a] [a] [] [False] [\a.x] [\a.y] [\a.]
  dir [\] [\]
  is [True] [False] [False] [False] [False] [0] [True] [False]
</a>
  name [a] [a] [] [False] [/a.x] [/a.y] [/a.]
  dir [/] [/]
  is [True] [False] [False] [False] [True] [0] [True] [False]
<\\srv\share>
  name [share] [share] [] [False] [\\srv\share.x] [\\srv\share.y] [\\srv\share.]
  dir [] [\\srv\share] [\\srv\share] []
  is [True] [True] [True] [False] [False] [0] [True] [False]
<\\srv\share\x>
  name [x] [x] [] [False] [\\srv\share\x.x] [\\srv\share\x.y] [\\srv\share\x.]
  dir [\\srv\share] [\\srv\share] [\\srv\share\x] [\\srv\share]
  is [True] [True] [True] [False] [False] [0] [True] [False]
<\\srv\share\x\y.z>
  name [y.z] [y] [.z] [True] [\\srv\share\x\y.x] [\\srv\share\x\y.y] [\\srv\share\x\y.]
  dir [\\srv\share\x] [\\srv\share] [\\srv\share\x\y.z] [\\srv\share\x]
  is [True] [True] [True] [False] [False] [0] [True] [False]
<//srv/share/x>
  name [x] [x] [] [False] [//srv/share/x.x] [//srv/share/x.y] [//srv/share/x.]
  dir [//srv/share] [//] [\\srv\share\x] [\\srv\share]
  is [True] [False] [False] [False] [True] [0] [True] [False]
<C:>
  name [] [] [] [False] [C:.x] [C:.y] [C:.]
  dir [] [C:]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<C:a>
  name [a] [a] [] [False] [C:a.x] [C:a.y] [C:a.]
  dir [C:] [C:]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<C:\>
  name [] [] [] [False] [C:\.x] [C:\.y] [C:\.]
  dir [] [C:\] [C:\] []
  is [True] [False] [False] [True] [False] [0] [True] [False]
<C:\a>
  name [a] [a] [] [False] [C:\a.x] [C:\a.y] [C:\a.]
  dir [C:\] [C:\] [C:\a] [C:\]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<C:\a\>
  name [] [] [] [False] [C:\a\.x] [C:\a\.y] [C:\a\.]
  dir [C:\a] [C:\] [C:\a\] [C:\a]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<C:\a.b\c>
  name [c] [c] [] [False] [C:\a.b\c.x] [C:\a.b\c.y] [C:\a.b\c.]
  dir [C:\a.b] [C:\] [C:\a.b\c] [C:\a.b]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<C:/a/b.c>
  name [b.c] [b] [.c] [True] [C:/a/b.x] [C:/a/b.y] [C:/a/b.]
  dir [C:/a] [C:\] [C:\a\b.c] [C:\a]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<\\?\C:\x>
  name [x] [x] [] [False] [\\?\C:\x.x] [\\?\C:\x.y] [\\?\C:\x.]
  dir [\\?\C:\] [\\?\C:\] [\\?\C:\x] [\\?\C:\]
  is [True] [False] [False] [True] [False] [1] [True] [False]
<\\?\C:\>
  name [] [] [] [False] [\\?\C:\.x] [\\?\C:\.y] [\\?\C:\.]
  dir [\\?\C:\] [\\?\C:\] [\\?\C:\] [\\?\C:\]
  is [True] [False] [False] [True] [False] [1] [True] [False]
<\\?\UNC\srv\share\x>
  name [x] [x] [] [False] [\\?\UNC\srv\share\x.x] [\\?\UNC\srv\share\x.y] [\\?\UNC\srv\share\x.]
  dir [\\?\UNC\srv\share] [\\?\UNC\srv\share] [\\?\UNC\srv\share\x] [\\?\UNC\srv\share]
  is [True] [True] [True] [False] [False] [2] [True] [False]
<\\.\C:\x>
  name [x] [x] [] [False] [\\.\C:\x.x] [\\.\C:\x.y] [\\.\C:\x.]
  dir [\\.\C:\] [\\.\C:\] [\\.\C:\x] [\\.\C:\]
  is [True] [False] [False] [True] [False] [1] [True] [False]
<a.b:c>
  name [c] [c] [.b:c] [True] [a.x] [a.y] [a.]
  dir [] [] [<cur>\a.b:c] !ENotSupportedException
  is [False] [False] [False] [False] [True] [0] [True] [False]
< C:\a\b >
  name [b ] [b ] [] [False] [ C:\a\b .x] [ C:\a\b .y] [ C:\a\b .]
  dir [C:\a] [] [<cur>\ C:\a\b] !ENotSupportedException
  is [False] [False] [False] [False] [True] [0] [True] [False]
<a\b.>
  name [b.] [b] [.] [True] [a\b.x] [a\b.y] [a\b.]
  dir [a] [a] [<cur>\a\b] [<cur>\a]
  is [False] [False] [False] [False] [True] [0] [True] [False]
<C:\a\b\..\c.txt>
  name [c.txt] [c] [.txt] [True] [C:\a\b\..\c.x] [C:\a\b\..\c.y] [C:\a\b\..\c.]
  dir [C:\a\b\..] [C:\] [C:\a\c.txt] [C:\a]
  is [True] [False] [False] [True] [False] [0] [True] [False]
<x:y>
  name [y] [y] [] [False] [x:y.x] [x:y.y] [x:y.]
  dir [x:] [x:]
  is [True] [False] [False] [True] [False] [0] [True] [False]
combine [a] [] [\b] [/b] [C:b] [a/b] [\\?\C:\b] [C:b] [a\b\c]
*)
