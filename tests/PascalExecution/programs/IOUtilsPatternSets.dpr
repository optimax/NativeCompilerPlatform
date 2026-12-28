program IOUtilsPatternSets;

{ A listing's pattern and TPath.MatchesPattern with sets in brackets (TO-DO-PAS "Native Pascal: System.IOUtils' Patterns
  With Sets"), as Delphi 13's take them: as System.Masks' MatchesMask does (a set and its ranges, ! negating it,
  EMaskException with Masks' message for a set left open or a ] or - first, ASCII's letters in either case without
  CaseSensitive, a set keeping no character beyond #$FF), but for *.* itself, which takes any name; a name with a
  wildcard is EInOutArgumentException, as before. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.IOUtils, System.Types, System.Masks;

function Shown(const S: string): string;
var
  C: Char;
begin
  Result := '';
  for C in S do
    if Ord(C) > $7E then
      Result := Result + '#' + IntToStr(Ord(C))
    else
      Result := Result + C;
end;

procedure Try1(const Name, Pattern: string);
var
  R: string;
begin
  try
    R := BoolToStr(TPath.MatchesPattern(Name, Pattern, False), True);
  except
    on E: Exception do
      R := E.ClassName + ': ' + Shown(E.Message);
  end;
  WriteLn(Shown(Name), ' | ', Shown(Pattern), ' | ', R);
end;

procedure TryCase(const Name, Pattern: string);
begin
  WriteLn(Name, ' | ', Pattern, ' | cs ', BoolToStr(TPath.MatchesPattern(Name, Pattern, True), True),
    ' | ci ', BoolToStr(TPath.MatchesPattern(Name, Pattern, False), True));
end;

procedure List(const Folder, Pattern: string);
var
  Files: TStringDynArray;
  I: Integer;
  Line: string;
begin
  try
    Files := TDirectory.GetFiles(Folder, Pattern);
    Line := IntToStr(Length(Files));
    for I := 0 to High(Files) do
      Line := Line + ' ' + TPath.GetFileName(Files[I]);
  except
    on E: Exception do
      Line := E.ClassName + ': ' + E.Message;
  end;
  WriteLn('list ', Pattern, ' | ', Line);
end;

var
  Folder, Name: string;

begin
  Try1('abc.txt', '[a-c]*.txt');
  Try1('dbc.txt', '[a-c]*.txt');
  Try1('abc.txt', '[!a]*.txt');
  Try1('bbc.txt', '[!a]*.txt');
  Try1('abc.txt', '[a');
  Try1('abc.txt', '[]a]*');
  Try1('abc.txt', '[-a]*');
  Try1('ab', '*[');
  Try1('a', '[!]');
  Try1('abc', '*.*');
  Try1('', '*.*');
  Try1('abc', 'a*.*');
  Try1('abc', '*.');
  Try1('a.b.c', '*.c');
  Try1('[x].txt', '[x].txt');
  Try1('x.txt', '[x].txt');
  Try1('abc.txt', '');
  Try1('abc', 'a??c');
  Try1('abc.txt', '[abc][abc][abc].txt');
  Try1('abc', 'abc]');
  Try1(#$0101 + '.txt', '?.txt');
  Try1(#$0101 + '.txt', '[' + #$0101 + '].txt');
  Try1('a*b', 'a[*]b');
  TryCase('ABC.txt', '[a-c]*.txt');
  TryCase('abc.txt', '[A-C]*.txt');
  Folder := TPath.Combine(TPath.GetTempPath, 'npas-patternsets-' + TPath.GetFileNameWithoutExtension(TPath.GetRandomFileName));
  TDirectory.CreateDirectory(Folder);
  try
    for Name in ['a1.txt', 'b2.txt', 'd3.txt', 'c4.log'] do
      TFile.WriteAllText(TPath.Combine(Folder, Name), Name);
    List(Folder, '[a-c]*.txt');
    List(Folder, '[!a]*');
    List(Folder, '*.*');
    List(Folder, '[a');
  finally
    TDirectory.Delete(Folder, True);
  end;
end.

(* Output:
abc.txt | [a-c]*.txt | True
dbc.txt | [a-c]*.txt | False
abc.txt | [!a]*.txt | False
bbc.txt | [!a]*.txt | True
abc.txt | [a | EMaskException: '[a' is an invalid mask at (3)
abc.txt | []a]* | EMaskException: '[]a]*' is an invalid mask at (2)
abc.txt | [-a]* | EMaskException: '[-a]*' is an invalid mask at (2)
ab | *[ | EMaskException: '*[' is an invalid mask at (3)
a | [!] | EMaskException: '[!]' is an invalid mask at (3)
abc | *.* | True
 | *.* | True
abc | a*.* | False
abc | *. | False
a.b.c | *.c | True
[x].txt | [x].txt | False
x.txt | [x].txt | True
abc.txt |  | False
abc | a??c | False
abc.txt | [abc][abc][abc].txt | True
abc | abc] | False
#257.txt | ?.txt | True
#257.txt | [#257].txt | False
a*b | a[*]b | EInOutArgumentException: Invalid characters in path
[a*b]
ABC.txt | [a-c]*.txt | cs False | ci True
abc.txt | [A-C]*.txt | cs False | ci True
list [a-c]*.txt | 2 a1.txt b2.txt
list [!a]* | 3 b2.txt c4.log d3.txt
list *.* | 4 a1.txt b2.txt c4.log d3.txt
list [a | EMaskException: '[a' is an invalid mask at (3)
*)
