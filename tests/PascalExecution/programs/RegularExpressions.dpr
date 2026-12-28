program RegularExpressions;
{ System.RegularExpressions (TO-DO-PAS "Native Pascal: System.RegularExpressions"): patterns of each kind matched
  (classes, escapes, POSIX's classes, quantifiers greedy, lazy and possessive, anchors with CR, LF and CR LF, groups
  numbered and named, back-references, alternation, look-ahead and look-behind, atomic groups, each option and the
  inline ones, Unicode's properties and surrogate pairs), TRegEx's Match, IsMatch and Matches, NextMatch after empty
  matches, TGroupCollection by number and name, Replace with each kind of reference, a count and an evaluator, Split,
  Escape, malformed patterns refused with their offsets, and the match limit and a long text. }
uses
  System.SysUtils, System.RegularExpressions;

type
  TEvaluator = class
    Count: Integer;
    function Upper(const Match: TMatch): string;
  end;

function TEvaluator.Upper(const Match: TMatch): string;
begin
  Inc(Count);
  Result := UpperCase(Match.Value) + IntToStr(Count);
end;

{ Control characters as escapes, and characters above 126 as \x with their code. }
function Visible(const S: string): string;
var
  I, Code: Integer;
begin
  Result := '';
  I := 1;
  while I <= Length(S) do
  begin
    Code := Ord(S[I]);
    if (Code >= $D800) and (Code <= $DBFF) and (I < Length(S)) then
    begin
      Code := $10000 + (Code - $D800) shl 10 + (Ord(S[I + 1]) - $DC00);
      Inc(I);
    end;
    case Code of
      9: Result := Result + '\t';
      10: Result := Result + '\n';
      13: Result := Result + '\r';
      32..126: Result := Result + Chr(Code);
    else
      Result := Result + '\x{' + IntToHex(Code, 1) + '}';
    end;
    Inc(I);
  end;
end;

{ Each match: its index, its value, and its groups' values (- for those that did not take part); or the error. }
function AllMatches(const Pattern, Input: string; Options: TRegExOptions): string;
var
  M: TMatch;
  I: Integer;
begin
  Result := '';
  try
    for M in TRegEx.Matches(Input, Pattern, Options) do
    begin
      if Result <> '' then
        Result := Result + ' ';
      Result := Result + IntToStr(M.Index) + ':' + Visible(M.Value);
      if M.Groups.Count > 1 then
      begin
        Result := Result + '(';
        for I := 1 to M.Groups.Count - 1 do
        begin
          if I > 1 then
            Result := Result + ',';
          if M.Groups[I].Success then
            Result := Result + Visible(M.Groups[I].Value)
          else
            Result := Result + '-';
        end;
        Result := Result + ')';
      end;
    end;
    if Result = '' then
      Result := 'no match';
  except
    on E: ERegularExpressionError do
      Result := E.ClassName + ': ' + E.Message;
  end;
end;

function Joined(const Pieces: TArray<string>): string;
var
  Piece: string;
begin
  Result := '';
  for Piece in Pieces do
    Result := Result + '[' + Piece + ']';
end;

procedure CheckWith(const Pattern, Input: string; Options: TRegExOptions);
begin
  WriteLn(Visible(Pattern), ' | ', AllMatches(Pattern, Input, Options));
end;

procedure Check(const Pattern, Input: string);
begin
  CheckWith(Pattern, Input, [roNotEmpty]);
end;

procedure Syntax;
begin
  WriteLn('-- classes and escapes');
  Check('\d+', 'a12b345');
  Check('\w+', 'hi_there, you!');
  Check('\s', 'a b'#9'c');
  Check('[^\d\s]+', 'ab 12 c3');
  Check('[a-c-e]', 'b-de');
  Check('[\d-z]+', '5-z');
  Check('[%-\d]+', '%-5x');
  Check('[]a]+', ']a]');
  Check('[[:alpha:][:digit:]]+', 'ab12-cd');
  Check('[[:^digit:]]+', 'ab12cd');
  Check('\x41\x{263A}\101\t', 'A' + #$263A + 'A'#9);
  Check('\Q.*+\E+', '.*++');
  Check('a\.b|c\\d', 'a.b c\d axb');
  Check('\h+\v', 'a '#9#10'b');
  Check('[\W\S]', ' x');
  Check('\N+', 'ab'#10'c');
  WriteLn('-- quantifiers');
  Check('a{2}', 'aaaaa');
  Check('a{2,}', 'aaaaa a aa');
  Check('a{1,3}', 'aaaa');
  Check('a{1,2}?b', 'aab');
  Check('a+?', 'aaa');
  Check('<.+>', '<a><b>');
  Check('<.+?>', '<a><b>');
  Check('a*+a', 'aaa');
  Check('a++b|a', 'aab');
  Check('(?>a+)b|a+', 'aaa');
  Check('(?>a+)a', 'aaa');
  Check('x{y}|a{,2}', 'x{y} a{,2}');
  Check('a{1,b}|c{2', 'a{1,b} c{2');
  Check('ab{0}c', 'ac abc');
  Check('(a|)+b', 'aab');
  Check('(a?)*b', 'aab');
  WriteLn('-- anchors');
  Check('^\w+', 'one two');
  Check('\w+$', 'one two');
  CheckWith('^\w+$', 'line1'#13#10'line2'#13'line3'#10, [roNotEmpty, roMultiLine]);
  Check('\w+$', 'end'#10);
  Check('\w+\z', 'end'#10);
  Check('\w+\Z', 'end'#13#10);
  Check('\bcat\b', 'cat concat cat.');
  Check('\Bcat', 'cat concat');
  Check('\Ga', 'aaba');
  Check('x|\Ga', 'aaxba');
  CheckWith('^', 'ab'#13#10'cd'#10, [roMultiLine]);
  CheckWith('$', 'ab'#13#10'cd', [roMultiLine]);
  WriteLn('-- groups and back-references');
  Check('(a)(b)?(c)', 'ac abc');
  Check('(?<x>\w)\k<x>', 'hello moon');
  Check('(?P<q>[''"]).*?(?P=q)', '"a" ''b''');
  Check('(\w)\1', 'aabbc');
  Check('(\w)(\w)\g{-1}', 'abb xyy');
  Check('(?i)(a)\1', 'aA Aa');
  Check('(?:ab)+', 'ababx');
  Check('(a|ab)(c|bcd)(d?)', 'abcd');
  Check('(?''n''x)(?<m>y)\g{n}\k{m}', 'xyxy');
  Check('(a)|b', 'b');
  Check('(a)?ab', 'ab');
  Check('(a)?\1b', 'b ab aab');
  WriteLn('-- look-around');
  Check('\w+(?=!)', 'hi! no yes!');
  Check('\d+(?!px)', '10px 20em');
  Check('(?<=\$)\d+', 'cost $45 and 7');
  Check('(?<!\$)\b\d+', 'cost $45 and 7');
  Check('(?<=ab|c)x', 'abx cx bx');
  Check('(?<=a|bc)d', 'acd bcd');
  Check('(?<=(a))b', 'ab');
  Check('(?=(\w+))\w', 'ab');
  Check('(?!a)\w', 'ab');
  WriteLn('-- alternation and options');
  Check('cat|category', 'category');
  CheckWith(#$E9 + '+', #$C9#$E9#$C8, [roIgnoreCase, roNotEmpty]);
  CheckWith('[a-z]+', 'ABC def', [roIgnoreCase, roNotEmpty]);
  CheckWith('a.c', 'a'#10'c abc', [roSingleLine, roNotEmpty]);
  Check('a.c', 'a'#10'c abc');
  Check('a.c', 'a'#13'c axc');
  Check('(?s:a.c)|x', 'a'#10'c');
  CheckWith('(a)(?<n>b)', 'ab', [roExplicitCapture, roNotEmpty]);
  CheckWith('a b # comment'#10'c [ ]d', 'abc d', [roIgnorePatternSpace, roNotEmpty]);
  Check('(?x) a \  b', 'a b');
  Check('(?i)ab(?-i)c', 'ABc ABC');
  Check('(?U)a+', 'aaa');
  Check('a*', 'baaa');
  CheckWith('a*', 'baaa', []);
  CheckWith('', 'abc', []);
  WriteLn('-- Unicode');
  Check('\p{Lu}+', 'abcDEFghi');
  Check('\p{L}+', 'h' + #$E9 + 'llo w' + #$F6 + 'rld');
  Check('\P{L}+', 'ab12cd');
  Check('\p{Nd}\pL', '1a');
  Check('[\p{^L}]', 'a1');
  Check('^.$', #$D83D#$DE00);
  Check('[\x{1F600}-\x{1F64F}]', 'a'#$D83D#$DE03'b');
  Check('\R', 'a'#13#10'b'#10'c');
end;

procedure Api;
var
  R: TRegEx;
  M: TMatch;
  G: TGroup;
  C: TMatchCollection;
  Line: string;
begin
  WriteLn('-- Match, IsMatch, Matches, groups');
  R := TRegEx.Create('b+');
  M := R.Match('abbcbbb', 4);
  WriteLn(M.Success, ' ', M.Index, ' ', M.Length, ' ', M.Value);
  M := R.Match('abbcbbb', 1, 2);
  WriteLn(M.Success, ' ', M.Index, ' ', M.Length, ' ', M.Value, ' ', M.NextMatch.Success);
  M := R.Match('xyz');
  WriteLn(M.Success, ' ', M.Index, ' ', M.Length, ' [', M.Value, '] ', M.NextMatch.Success, ' ', M.Groups.Count);
  WriteLn(R.IsMatch('abc', 3), ' ', R.IsMatch('abc', 2), ' ', R.IsMatch('xyz'), ' ', TRegEx.IsMatch('ABC', 'b'), ' ', TRegEx.IsMatch('ABC', 'b', [roIgnoreCase]));
  C := TRegEx.Matches('a1b22c333', '\d+');
  WriteLn(C.Count, ' ', C[1].Value, ' ', C.Item[2].Index);
  try
    M := C[3];
  except
    on E: ERegularExpressionError do
      WriteLn(E.Message);
  end;
  M := TRegEx.Match('key=value', '(?<key>\w+)=(?<value>\w*)(x)?');
  Line := '';
  for G in M.Groups do
    Line := Line + BoolToStr(G.Success, True) + ':' + IntToStr(G.Index) + ':' + IntToStr(G.Length) + ':' + G.Value + ' ';
  WriteLn(Trim(Line));
  WriteLn(M.Groups['key'].Value, ' ', M.Groups['value'].Index, ' ', M.Groups[3].Success, ' ', M.Groups.Count);
  try
    G := M.Groups['nope'];
  except
    on E: ERegularExpressionError do
      WriteLn(E.Message);
  end;
  try
    G := M.Groups[4];
  except
    on E: ERegularExpressionError do
      WriteLn(E.Message);
  end;
  try
    G := M.Groups[1.5];
  except
    on E: ERegularExpressionError do
      WriteLn(E.Message);
  end;
end;

procedure ReplaceAndSplit;
var
  R: TRegEx;
  Evaluator: TEvaluator;
  Upper: TMatchEvaluator;
begin
  WriteLn('-- Replace');
  WriteLn(TRegEx.Replace('John Smith', '(\w+) (\w+)', '$2, $1'));
  WriteLn(TRegEx.Replace('2026-11-09', '(?<y>\d+)-(?<m>\d+)-(?<d>\d+)', '${d}/${m}/${y}'));
  WriteLn(TRegEx.Replace('abc', 'b', '[$`|$&|$'']'));
  WriteLn(TRegEx.Replace('abc', '(b)', '$$1 \1 \\ \g<0> \g<1> $_ ${1} $x \q'));
  WriteLn(TRegEx.Replace('a1b2', '(?<d>\d)', '<\g<d>>'));
  WriteLn(TRegEx.Replace('AbC', 'b', '-', [roIgnoreCase]), ' ', TRegEx.Replace('abc', 'x', '-'));
  R := TRegEx.Create('\d');
  WriteLn(R.Replace('a1b2c3', 'X', 2), ' ', R.Replace('a1b2c3', 'X'), ' ', R.Replace('a1b2c3', 'X', 0));
  Evaluator := TEvaluator.Create;
  try
    R := TRegEx.Create('[a-z]');
    Upper := Evaluator.Upper;
    WriteLn(R.Replace('a1b2c3', Upper), ' ', R.Replace('xyz', Upper, 1), ' ', TRegEx.Replace('q', 'Q', Upper, [roIgnoreCase]), ' ', TRegEx.Replace('k', 'k', Upper));
  finally
    Evaluator.Free;
  end;
  WriteLn(TRegEx.Match('x=1', '(\w)=(\d)').Result('$2=$1'));
  WriteLn('-- Split');
  WriteLn(Joined(TRegEx.Split('a1b22c', '\d+')), ' ', Joined(TRegEx.Split('a-b_c', '([-_])')), ' ', Joined(TRegEx.Split('abc', 'x')), ' ', Joined(TRegEx.Split(',a,', ',')));
  R := TRegEx.Create(',');
  WriteLn(Joined(R.Split('a,b,c,d', 2)), ' ', Joined(R.Split('a,b,c', 0, 3)), ' ', Joined(R.Split('a,b', 1)), ' ', Joined(TRegEx.Split('A1b', '[a-z]', [roIgnoreCase])));
  WriteLn(Joined(TRegEx.Split('ab', 'x*', [])));
end;

procedure EscapeAndErrors;
var
  Pattern: string;
begin
  WriteLn('-- Escape');
  WriteLn(TRegEx.Escape('a.b*c?(d) e#[x]{y}|^$\+'));
  WriteLn(TRegEx.Escape('*.txt?', True), ' ', TRegEx.IsMatch('report.txt', '^' + TRegEx.Escape('*.txt', True) + '$'), ' ', TRegEx.IsMatch('a.b', TRegEx.Escape('a.b')), ' ', TRegEx.IsMatch('axb', TRegEx.Escape('a.b')));
  WriteLn(Visible(TRegEx.Escape('a'#9'b'#10)));
  WriteLn('-- errors');
  for Pattern in ['(', ')', 'a)', 'a**', '*a', 'a|?', '{2}', '[a', '[z-a]', '\', 'a{3,2}', 'a{99999}', '(?<n>a)(?<n>b)', '\2(a)', '(?<=a+)b', '\p{Foo}', '(?Q)', '(?<1a>x)', '(?#x', '\k<zz>(?<z>x)', '[[:foo:]]', '(?P>n)', '(*FAIL)', '\K'] do
    try
      TRegEx.Create(Pattern);
      WriteLn(Pattern, ' | compiled');
    except
      on E: ERegularExpressionError do
        WriteLn(Pattern, ' | ', E.Message);
    end;
  try
    TRegEx.Create('');
  except
    on E: ERegularExpressionError do
      WriteLn(E.ClassName, ': ', E.Message);
  end;
  WriteLn('-- limits');
  try
    WriteLn(TRegEx.IsMatch(StringOfChar('a', 28), '(a+)+b'));
  except
    on E: ERegularExpressionError do
      WriteLn(E.Message);
  end;
  WriteLn(TRegEx.IsMatch(StringOfChar('a', 300000), '^(a|b)*$'), ' ', TRegEx.Matches(StringOfChar('x', 100000) + 'y', 'x*y').Count, ' ', TRegEx.Match(StringOfChar('a', 50000) + 'b', '(?<=a{3})b').Index);
end;

begin
  Syntax;
  Api;
  ReplaceAndSplit;
  EscapeAndErrors;
end.

(* Output:
-- classes and escapes
\d+ | 2:12 5:345
\w+ | 1:hi_there 11:you
\s | 2:  4:\t
[^\d\s]+ | 1:ab 7:c
[a-c-e] | 1:b 2:- 4:e
[\d-z]+ | 1:5-z
[%-\d]+ | 1:%-5
[]a]+ | 1:]a]
[[:alpha:][:digit:]]+ | 1:ab12 6:cd
[[:^digit:]]+ | 1:ab 5:cd
\x41\x{263A}\101\t | 1:A\x{263A}A\t
\Q.*+\E+ | 1:.*++
a\.b|c\\d | 1:a.b 5:c\d
\h+\v | 2: \t\n
[\W\S] | 1:  2:x
\N+ | 1:ab 4:c
-- quantifiers
a{2} | 1:aa 3:aa
a{2,} | 1:aaaaa 9:aa
a{1,3} | 1:aaa 4:a
a{1,2}?b | 1:aab
a+? | 1:a 2:a 3:a
<.+> | 1:<a><b>
<.+?> | 1:<a> 4:<b>
a*+a | no match
a++b|a | 1:aab
(?>a+)b|a+ | 1:aaa
(?>a+)a | no match
x{y}|a{,2} | 1:x{y} 6:a{,2}
a{1,b}|c{2 | 1:a{1,b} 8:c{2
ab{0}c | 1:ac
(a|)+b | 1:aab()
(a?)*b | 1:aab()
-- anchors
^\w+ | 1:one
\w+$ | 5:two
^\w+$ | 1:line1 8:line2 14:line3
\w+$ | 1:end
\w+\z | no match
\w+\Z | 1:end
\bcat\b | 1:cat 12:cat
\Bcat | 8:cat
\Ga | 1:a 2:a
x|\Ga | 1:a 2:a 3:x
^ | 1: 5:
$ | 3: 7:
-- groups and back-references
(a)(b)?(c) | 1:ac(a,-,c) 4:abc(a,b,c)
(?<x>\w)\k<x> | 3:ll(l) 8:oo(o)
(?P<q>['"]).*?(?P=q) | 1:"a"(") 5:'b'(')
(\w)\1 | 1:aa(a) 3:bb(b)
(\w)(\w)\g{-1} | 1:abb(a,b) 5:xyy(x,y)
(?i)(a)\1 | 1:aA(a) 4:Aa(A)
(?:ab)+ | 1:abab
(a|ab)(c|bcd)(d?) | 1:abcd(a,bcd,)
(?'n'x)(?<m>y)\g{n}\k{m} | 1:xyxy(x,y)
(a)|b | 1:b(-)
(a)?ab | 1:ab(-)
(a)?\1b | 6:aab(a)
-- look-around
\w+(?=!) | 1:hi 8:yes
\d+(?!px) | 1:1 6:20
(?<=\$)\d+ | 7:45
(?<!\$)\b\d+ | 14:7
(?<=ab|c)x | 3:x 6:x
(?<=a|bc)d | 7:d
(?<=(a))b | 2:b(a)
(?=(\w+))\w | 1:a(ab) 2:b(b)
(?!a)\w | 2:b
-- alternation and options
cat|category | 1:cat
\x{E9}+ | 1:\x{C9}\x{E9}
[a-z]+ | 1:ABC 5:def
a.c | 1:a\nc 5:abc
a.c | 5:abc
a.c | 5:axc
(?s:a.c)|x | 1:a\nc
(a)(?<n>b) | 1:ab(b)
a b # comment\nc [ ]d | 1:abc d
(?x) a \  b | 1:a b
(?i)ab(?-i)c | 1:ABc
(?U)a+ | 1:a 2:a 3:a
a* | 2:aaa
a* | 1: 2:aaa 5:
 | ERegularExpressionError: A regular expression specified in RegEx is required
-- Unicode
\p{Lu}+ | 4:DEF
\p{L}+ | 1:h\x{E9}llo 7:w\x{F6}rld
\P{L}+ | 3:12
\p{Nd}\pL | 1:1a
[\p{^L}] | 2:1
^.$ | 1:\x{1F600}
[\x{1F600}-\x{1F64F}] | 2:\x{1F603}
\R | 2:\r\n 5:\n
-- Match, IsMatch, Matches, groups
TRUE 5 3 bbb
TRUE 2 1 b FALSE
FALSE 0 0 [] FALSE 1
FALSE TRUE FALSE FALSE TRUE
3 22 7
Index out of bounds (3)
True:1:9:key=value True:1:3:key True:5:5:value False:0:0:
key 5 FALSE 4
Invalid group name (nope)
Index out of bounds (4)
Invalid index type
-- Replace
Smith, John
09/11/2026
a[a|b|c]c
a$1 b \ b b abc b $x \qc
a<1>b<2>
A-C abc
aXbXc3 aXbXcX a1b2c3
A11B22C33 X4yz Q5 K6
1=x
-- Split
[a][b][c] [a][-][b][_][c] [abc] [][a][]
[a][b,c,d] [a,b][c] [a,b] [][1][]
[][a][b][]
-- Escape
a\.b\*c\?\(d\)\ e\#\[x\]\{y\}\|\^\$\\\+
.*\.txt. TRUE TRUE FALSE
a\tb\n
-- errors
( | Error in regular expression at offset 1: missing )
) | Error in regular expression at offset 0: unmatched parentheses
a) | Error in regular expression at offset 1: unmatched parentheses
a** | Error in regular expression at offset 3: nothing to repeat
*a | Error in regular expression at offset 0: nothing to repeat
a|? | Error in regular expression at offset 2: nothing to repeat
{2} | Error in regular expression at offset 3: nothing to repeat
[a | Error in regular expression at offset 2: missing terminating ] for character class
[z-a] | Error in regular expression at offset 4: range out of order in character class
\ | Error in regular expression at offset 1: \ at end of pattern
a{3,2} | Error in regular expression at offset 6: numbers out of order in {} quantifier
a{99999} | Error in regular expression at offset 8: number too big in {} quantifier
(?<n>a)(?<n>b) | Error in regular expression at offset 12: two named subpatterns have the same name
\2(a) | Error in regular expression at offset 0: reference to non-existent subpattern
(?<=a+)b | Error in regular expression at offset 3: lookbehind assertion is not fixed length
\p{Foo} | Error in regular expression at offset 7: unknown property name after \P or \p
(?Q) | Error in regular expression at offset 2: unrecognized character after (? or (?-
(?<1a>x) | Error in regular expression at offset 5: syntax error in subpattern name (missing terminator)
(?#x | Error in regular expression at offset 4: missing ) after comment
\k<zz>(?<z>x) | Error in regular expression at offset 1: reference to non-existent subpattern
[[:foo:]] | Error in regular expression at offset 1: unknown POSIX class name
(?P>n) | Error in regular expression at offset 3: this construct is not supported
(*FAIL) | Error in regular expression at offset 1: this construct is not supported
\K | Error in regular expression at offset 1: this construct is not supported
ERegularExpressionError: A regular expression specified in RegEx is required
-- limits
The match limit was exceeded
TRUE 1 50001
*)
