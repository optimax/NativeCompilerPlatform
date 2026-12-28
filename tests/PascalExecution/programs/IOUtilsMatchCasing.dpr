program IOUtilsMatchCasing;
{ System.IOUtils' TMatchCasing (TO-DO-PAS "Native Pascal: System.IOUtils' TMatchCasing"), in a folder of its own under
  the temporary folder, removed at the end: TDirectory's GetFiles, GetDirectories and GetFileSystemEntries with each of
  mcPlatformDefault, mcCaseSensitive and mcCaseInsensitive and without one, over names whose letters' case differs
  from the patterns', in the folder and in all its folders; their predicates, given the folder's path and asked only
  about the names the pattern takes; the overloads with a pattern and a predicate; TPath.MatchesPattern with each
  casing, without one and with a Boolean. As Delphi 13's: Windows' default is without the case, only ASCII's letters
  have a case, a pattern takes a name by the name itself (*.* any name, *. none on Windows), and MatchesPattern refuses
  a name with a wildcard or a separator. Names are written relative to the test's folder and sorted, characters beyond
  ASCII as their codes, so that the output is the same on any machine. }
uses
  System.SysUtils, System.Types, System.IOUtils;

const
  CasingNames: array[TMatchCasing] of string = ('platform', 'sensitive', 'insensitive');

var
  Root: string;
  Seen: TStringDynArray;

{ A text's characters beyond ASCII as their codes. }
function Shown(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    if Ord(S[I]) < 128 then
      Result := Result + S[I]
    else
      Result := Result + '<' + IntToHex(Ord(S[I]), 4) + '>';
end;

{ A name relative to the test's folder. }
function R(const Name: string): string;
begin
  Result := Shown(Copy(Name, Length(Root) + 2, MaxInt));
end;

{ A folder relative to the test's folder, . for the folder itself. }
function Folder(const Path: string): string;
begin
  if Path = Root then
    Result := '.'
  else
    Result := R(Path);
end;

procedure SortNames(var List: TStringDynArray);
var
  I, J: Integer;
  Name: string;
begin
  for I := 1 to High(List) do
  begin
    Name := List[I];
    J := I - 1;
    while (J >= 0) and (CompareStr(List[J], Name) > 0) do
    begin
      List[J + 1] := List[J];
      Dec(J);
    end;
    List[J + 1] := Name;
  end;
end;

{ Texts sorted, joined. }
function Joined(const List: TStringDynArray): string;
var
  Sorted: TStringDynArray;
  I: Integer;
begin
  Sorted := Copy(List);
  SortNames(Sorted);
  Result := '';
  for I := 0 to High(Sorted) do
  begin
    if I > 0 then
      Result := Result + ' ';
    Result := Result + Sorted[I];
  end;
  Result := '[' + Result + ']';
end;

{ Names relative to the test's folder, sorted, joined. }
function Names(const List: TStringDynArray): string;
var
  Relative: TStringDynArray;
  I: Integer;
begin
  SetLength(Relative, Length(List));
  for I := 0 to High(List) do
    Relative[I] := R(List[I]);
  Result := Joined(Relative);
end;

procedure MakeFile(const Name: string);
begin
  TFile.WriteAllText(TPath.Combine(Root, Name), 'x');
end;

{ What a predicate is asked about: the folder's path and the name. }
procedure Asked(const Path: string; const SearchRec: TSearchRec);
begin
  SetLength(Seen, Length(Seen) + 1);
  Seen[High(Seen)] := Folder(Path) + '|' + Shown(SearchRec.Name);
end;

{ A pattern's listings, in the folder and in all its folders: files, folders, both. }
procedure Listings(const Pattern: string);
var
  C: TMatchCasing;
begin
  WriteLn('-- ', Shown(Pattern));
  WriteLn('default ', Names(TDirectory.GetFiles(Root, Pattern)), ' ',
    Names(TDirectory.GetFiles(Root, Pattern, TSearchOption.soAllDirectories, nil)), ' ',
    Names(TDirectory.GetDirectories(Root, Pattern)), ' ',
    Names(TDirectory.GetDirectories(Root, Pattern, TSearchOption.soAllDirectories)), ' ',
    Names(TDirectory.GetFileSystemEntries(Root, Pattern)), ' ',
    Names(TDirectory.GetFileSystemEntries(Root, Pattern, TSearchOption.soAllDirectories, nil)));
  for C := Low(TMatchCasing) to High(TMatchCasing) do
    WriteLn(CasingNames[C], ' ', Names(TDirectory.GetFiles(Root, Pattern, TSearchOption.soTopDirectoryOnly, nil, C)), ' ',
      Names(TDirectory.GetFiles(Root, Pattern, TSearchOption.soAllDirectories, nil, C)), ' ',
      Names(TDirectory.GetDirectories(Root, Pattern, TSearchOption.soTopDirectoryOnly, nil, C)), ' ',
      Names(TDirectory.GetDirectories(Root, Pattern, TSearchOption.soAllDirectories, nil, C)), ' ',
      Names(TDirectory.GetFileSystemEntries(Root, Pattern, TSearchOption.soTopDirectoryOnly, nil, C)), ' ',
      Names(TDirectory.GetFileSystemEntries(Root, Pattern, TSearchOption.soAllDirectories, nil, C)));
end;

procedure Predicates;
var
  C: TMatchCasing;
  Found: TStringDynArray;
begin
  WriteLn('-- predicates');
  for C := Low(TMatchCasing) to High(TMatchCasing) do
  begin
    Seen := nil;
    Found := TDirectory.GetFiles(Root, '*.txt', TSearchOption.soAllDirectories,
      function(const Path: string; const SearchRec: TSearchRec): Boolean
      begin
        Asked(Path, SearchRec);
        Result := SearchRec.Name <> 'beta.txt';
      end, C);
    WriteLn(CasingNames[C], ' files ', Names(Found), ' asked ', Joined(Seen));
    Seen := nil;
    Found := TDirectory.GetDirectories(Root, 's*', TSearchOption.soAllDirectories,
      function(const Path: string; const SearchRec: TSearchRec): Boolean
      begin
        Asked(Path, SearchRec);
        Result := True;
      end, C);
    WriteLn(CasingNames[C], ' folders ', Names(Found), ' asked ', Joined(Seen));
    Seen := nil;
    Found := TDirectory.GetFileSystemEntries(Root, 'g*', TSearchOption.soAllDirectories,
      function(const Path: string; const SearchRec: TSearchRec): Boolean
      begin
        Asked(Path, SearchRec);
        Result := True;
      end, C);
    WriteLn(CasingNames[C], ' entries ', Names(Found), ' asked ', Joined(Seen));
  end;
  Seen := nil;
  Found := TDirectory.GetFiles(Root, '*.TXT',
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      Asked(Path, SearchRec);
      Result := SearchRec.Name <> 'Gamma.Txt';
    end);
  WriteLn('pattern and predicate: files ', Names(Found), ' asked ', Joined(Seen));
  Found := TDirectory.GetDirectories(Root, 'SUB*',
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      Result := True;
    end);
  WriteLn('pattern and predicate: folders ', Names(Found));
  Found := TDirectory.GetFileSystemEntries(Root, 'S*',
    function(const Path: string; const SearchRec: TSearchRec): Boolean
    begin
      Result := SearchRec.Attr and faDirectory = 0;
    end);
  WriteLn('pattern and predicate: entries ', Names(Found));
end;

function Outcome(const FileName, Pattern: string; C: TMatchCasing): string;
begin
  if TPath.MatchesPattern(FileName, Pattern, C) then
    Result := 'TRUE'
  else
    Result := 'FALSE';
end;

procedure Matches(const FileName, Pattern: string);
var
  C: TMatchCasing;
begin
  Write('[', Shown(FileName), '] [', Shown(Pattern), '] default ', TPath.MatchesPattern(FileName, Pattern));
  for C := Low(TMatchCasing) to High(TMatchCasing) do
    Write(' ', CasingNames[C], ' ', Outcome(FileName, Pattern, C));
  WriteLn(' True ', TPath.MatchesPattern(FileName, Pattern, True), ' False ', TPath.MatchesPattern(FileName, Pattern, False));
end;

procedure Refused(const FileName: string);
begin
  try
    WriteLn(TPath.MatchesPattern(FileName, '*', TMatchCasing.mcCaseInsensitive));
  except
    on E: Exception do
      WriteLn('[', FileName, '] ', E.ClassName, ': ', StringReplace(E.Message, sLineBreak, ' / ', [rfReplaceAll]));
  end;
end;

procedure Patterns;
begin
  WriteLn('-- MatchesPattern');
  Matches('Alpha.TXT', '*.txt');
  Matches('Alpha.TXT', '*.TXT');
  Matches('beta.txt', 'B?TA.*');
  Matches('ABC', 'abc');
  Matches('Z', 'z');
  Matches('@', '`');
  Matches('abc', '*.*');
  Matches('', '*.*');
  Matches('abc', 'a*.*');
  Matches('abc', '*.');
  Matches('abc.', '*.');
  Matches('ab', 'a**b');
  Matches('', '*');
  Matches('abc', '');
  Matches('ab', 'a|b');
  Matches(#$00DC'ber', #$00DC'BER');
  Matches(#$00FC'ber', #$00DC'BER');
  Matches(#$03B1, #$0391);
  Matches('x'#$00E9, 'X'#$00E9);
  Refused('a\b');
  Refused('a/b');
  Refused('a:b');
  Refused('a*c');
  Refused('a?c');
end;

const
  ListedPatterns: array[0..8] of string = ('*.txt', '*.TXT', 'S*', 'sub', '?ETA.*', '*.*', '*.', #$00FC'BER.TXT',
    #$00DC'BER.txt');

var
  I: Integer;
begin
  Root := TPath.Combine(TPath.GetTempPath, 'npas-matchcasing-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(TPath.Combine(Root, 'Sub\Deep'));
  TDirectory.CreateDirectory(TPath.Combine(Root, 'subway'));
  try
    MakeFile('Alpha.TXT');
    MakeFile('beta.txt');
    MakeFile('Gamma.Txt');
    MakeFile('delta.dat');
    MakeFile('noext');
    MakeFile(#$00DC'ber.txt');
    MakeFile('Sub\Inner.TXT');
    MakeFile('Sub\inner2.txt');
    MakeFile('Sub\Deep\DEEP.TXT');
    MakeFile('subway\stop.txt');
    WriteLn(Ord(TMatchCasing.mcPlatformDefault), ' ', Ord(TMatchCasing.mcCaseSensitive), ' ',
      Ord(TMatchCasing.mcCaseInsensitive));
    for I := Low(ListedPatterns) to High(ListedPatterns) do
      Listings(ListedPatterns[I]);
    Predicates;
    Patterns;
  finally
    TDirectory.Delete(Root, True);
  end;
  WriteLn('removed: ', not TDirectory.Exists(Root));
end.

(* Output:
0 1 2
-- *.txt
default [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt]
platform [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt]
sensitive [<00DC>ber.txt beta.txt] [<00DC>ber.txt Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt beta.txt] [<00DC>ber.txt Sub\inner2.txt beta.txt subway\stop.txt]
insensitive [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt]
-- *.TXT
default [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt]
platform [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt]
sensitive [Alpha.TXT] [Alpha.TXT Sub\Deep\DEEP.TXT Sub\Inner.TXT] [] [] [Alpha.TXT] [Alpha.TXT Sub\Deep\DEEP.TXT Sub\Inner.TXT]
insensitive [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt] [] [] [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt subway\stop.txt]
-- S*
default [] [subway\stop.txt] [Sub subway] [Sub subway] [Sub subway] [Sub subway subway\stop.txt]
platform [] [subway\stop.txt] [Sub subway] [Sub subway] [Sub subway] [Sub subway subway\stop.txt]
sensitive [] [] [Sub] [Sub] [Sub] [Sub]
insensitive [] [subway\stop.txt] [Sub subway] [Sub subway] [Sub subway] [Sub subway subway\stop.txt]
-- sub
default [] [] [Sub] [Sub] [Sub] [Sub]
platform [] [] [Sub] [Sub] [Sub] [Sub]
sensitive [] [] [] [] [] []
insensitive [] [] [Sub] [Sub] [Sub] [Sub]
-- ?ETA.*
default [beta.txt] [beta.txt] [] [] [beta.txt] [beta.txt]
platform [beta.txt] [beta.txt] [] [] [beta.txt] [beta.txt]
sensitive [] [] [] [] [] []
insensitive [beta.txt] [beta.txt] [] [] [beta.txt] [beta.txt]
-- *.*
default [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt delta.dat noext] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway\stop.txt] [Sub subway] [Sub Sub\Deep subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub beta.txt delta.dat noext subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub Sub\Deep Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway subway\stop.txt]
platform [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt delta.dat noext] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway\stop.txt] [Sub subway] [Sub Sub\Deep subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub beta.txt delta.dat noext subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub Sub\Deep Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway subway\stop.txt]
sensitive [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt delta.dat noext] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway\stop.txt] [Sub subway] [Sub Sub\Deep subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub beta.txt delta.dat noext subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub Sub\Deep Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway subway\stop.txt]
insensitive [<00DC>ber.txt Alpha.TXT Gamma.Txt beta.txt delta.dat noext] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway\stop.txt] [Sub subway] [Sub Sub\Deep subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub beta.txt delta.dat noext subway] [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub Sub\Deep Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt beta.txt delta.dat noext subway subway\stop.txt]
-- *.
default [] [] [] [] [] []
platform [] [] [] [] [] []
sensitive [] [] [] [] [] []
insensitive [] [] [] [] [] []
-- <00FC>BER.TXT
default [] [] [] [] [] []
platform [] [] [] [] [] []
sensitive [] [] [] [] [] []
insensitive [] [] [] [] [] []
-- <00DC>BER.txt
default [<00DC>ber.txt] [<00DC>ber.txt] [] [] [<00DC>ber.txt] [<00DC>ber.txt]
platform [<00DC>ber.txt] [<00DC>ber.txt] [] [] [<00DC>ber.txt] [<00DC>ber.txt]
sensitive [] [] [] [] [] []
insensitive [<00DC>ber.txt] [<00DC>ber.txt] [] [] [<00DC>ber.txt] [<00DC>ber.txt]
-- predicates
platform files [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt subway\stop.txt] asked [.|<00DC>ber.txt .|Alpha.TXT .|Gamma.Txt .|beta.txt Sub\Deep|DEEP.TXT Sub|Inner.TXT Sub|inner2.txt subway|stop.txt]
platform folders [Sub subway] asked [.|Sub .|subway]
platform entries [Gamma.Txt] asked [.|Gamma.Txt]
sensitive files [<00DC>ber.txt Sub\inner2.txt subway\stop.txt] asked [.|<00DC>ber.txt .|beta.txt Sub|inner2.txt subway|stop.txt]
sensitive folders [subway] asked [.|subway]
sensitive entries [] asked []
insensitive files [<00DC>ber.txt Alpha.TXT Gamma.Txt Sub\Deep\DEEP.TXT Sub\Inner.TXT Sub\inner2.txt subway\stop.txt] asked [.|<00DC>ber.txt .|Alpha.TXT .|Gamma.Txt .|beta.txt Sub\Deep|DEEP.TXT Sub|Inner.TXT Sub|inner2.txt subway|stop.txt]
insensitive folders [Sub subway] asked [.|Sub .|subway]
insensitive entries [Gamma.Txt] asked [.|Gamma.Txt]
pattern and predicate: files [<00DC>ber.txt Alpha.TXT beta.txt] asked [.|<00DC>ber.txt .|Alpha.TXT .|Gamma.Txt .|beta.txt]
pattern and predicate: folders [Sub subway]
pattern and predicate: entries []
-- MatchesPattern
[Alpha.TXT] [*.txt] default TRUE platform TRUE sensitive FALSE insensitive TRUE True FALSE False TRUE
[Alpha.TXT] [*.TXT] default TRUE platform TRUE sensitive TRUE insensitive TRUE True TRUE False TRUE
[beta.txt] [B?TA.*] default TRUE platform TRUE sensitive FALSE insensitive TRUE True FALSE False TRUE
[ABC] [abc] default TRUE platform TRUE sensitive FALSE insensitive TRUE True FALSE False TRUE
[Z] [z] default TRUE platform TRUE sensitive FALSE insensitive TRUE True FALSE False TRUE
[@] [`] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[abc] [*.*] default TRUE platform TRUE sensitive TRUE insensitive TRUE True TRUE False TRUE
[] [*.*] default TRUE platform TRUE sensitive TRUE insensitive TRUE True TRUE False TRUE
[abc] [a*.*] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[abc] [*.] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[abc.] [*.] default TRUE platform TRUE sensitive TRUE insensitive TRUE True TRUE False TRUE
[ab] [a**b] default TRUE platform TRUE sensitive TRUE insensitive TRUE True TRUE False TRUE
[] [*] default TRUE platform TRUE sensitive TRUE insensitive TRUE True TRUE False TRUE
[abc] [] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[ab] [a|b] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[<00DC>ber] [<00DC>BER] default TRUE platform TRUE sensitive FALSE insensitive TRUE True FALSE False TRUE
[<00FC>ber] [<00DC>BER] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[<03B1>] [<0391>] default FALSE platform FALSE sensitive FALSE insensitive FALSE True FALSE False FALSE
[x<00E9>] [X<00E9>] default TRUE platform TRUE sensitive FALSE insensitive TRUE True FALSE False TRUE
[a\b] EInOutArgumentException: Invalid characters in path / [a\b]
[a/b] EInOutArgumentException: Invalid characters in path / [a/b]
[a:b] EInOutArgumentException: Invalid characters in path / [a:b]
[a*c] EInOutArgumentException: Invalid characters in path / [a*c]
[a?c] EInOutArgumentException: Invalid characters in path / [a?c]
removed: TRUE
*)
