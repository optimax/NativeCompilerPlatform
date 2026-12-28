program Masks;
{ System.Masks as Delphi 13's (TO-DO-PAS "Native Pascal: System.Masks as Delphi 13's"; first written for TO-DO-PAS
  "Native Pascal: System.Diagnostics, System.Messaging and System.Masks"): MatchesMask without and with CaseSensitive,
  each line's two results (a refused mask's EMaskException once); characters, ? and * (several, at either end,
  backtracking), *? taken as *; only ASCII's letters without their case, in the mask, its sets and ranges and the name;
  sets of characters and ranges, negated by !, a - or a ] first refused at its place, a set left open at the place past
  its end, a range's end whatever follows the - (] and a #0 too), a range ending below its start, a range after a range
  from the greater end, ! and ^ in a set, a set keeping its characters' low bytes and taking no name's character beyond
  #$FF; a #0 ending the mask, a negated set taking the name's #0; at most 30 states after a *, the 31st refused at its
  last character after the sets are read; TMask.Create with and without CaseSensitive, refusing a mask, a TMask matched
  many times; InitMaskStates' numbers of states, DoneMaskStates and InitMaskStates again; then three thousand masks of
  random characters, each with names of random characters and names made from it, their results hashed. Each name and
  mask that a set may read past the end of has #0s after it, which Delphi 13's reads there. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Masks;

type
  TCountingMask = class(TMask)
  public
    function Count(const Mask: string): Integer;
    procedure Clear;
  end;

function TCountingMask.Count(const Mask: string): Integer;
begin
  DoneMaskStates;
  Result := InitMaskStates(Mask);
end;

procedure TCountingMask.Clear;
begin
  DoneMaskStates;
end;

{ A text with its control characters and those beyond ASCII written as #$ and their code. }
function Shown(const S: string): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Length(S) do
    if (S[I] < ' ') or (S[I] > '~') then
      Result := Result + '#$' + IntToHex(Ord(S[I]), 2)
    else
      Result := Result + S[I];
end;

function Outcome(const Filename, Mask: string; CaseSensitive: Boolean): string;
begin
  try
    if MatchesMask(Filename, Mask, CaseSensitive) then
      Result := 'TRUE'
    else
      Result := 'FALSE';
  except
    on E: EMaskException do
      Result := E.ClassName + ': ' + Shown(E.Message);
  end;
end;

procedure Check(const Filename, Mask: string);
var
  Insensitive, Sensitive: string;
begin
  Insensitive := Outcome(Filename, Mask, False);
  Sensitive := Outcome(Filename, Mask, True);
  if (Insensitive = Sensitive) and (Insensitive[1] = 'E') then
    WriteLn('''', Shown(Filename), ''' ''', Shown(Mask), ''' ', Insensitive)
  else
    WriteLn('''', Shown(Filename), ''' ''', Shown(Mask), ''' ', Insensitive, ' ', Sensitive);
end;

function Repeated(const S: string; Count: Integer): string;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Count do
    Result := Result + S;
end;

var
  Seed: Int64 = 20261113;
  Hash: Cardinal;

function Next(N: Integer): Integer;
begin
  Seed := (Seed * 1103515245 + 12345) and $7FFFFFFF;
  Result := (Seed shr 8) mod N;
end;

procedure HashText(const S: string);
var
  I: Integer;
begin
  for I := 1 to Length(S) do
    Hash := (Hash xor Ord(S[I])) * 16777619;
  Hash := (Hash xor 124) * 16777619;
end;

const
  MaskChars: array[0..27] of Char = ('a', 'b', 'A', 'B', 'z', 'Z', '_', '`', '[', ']', '!', '-', '*', '?', '^', #$E9,
    #$C9, #$141, #$161, #$100, #$FF, #$1FF, '[', ']', '*', '?', 'a', '-');
  NameChars: array[0..20] of Char = ('a', 'b', 'A', 'B', 'z', 'Z', '_', '`', '-', '!', '[', ']', '^', #$E9, #$C9,
    #$141, #$161, #$FF, #$1FF, #$100, 'a');
  Zeros = #0#0#0#0#0#0#0#0#0#0#0#0#0#0#0#0;

function RandomText(const Alphabet: array of Char; MaxLength, ZeroOdds: Integer): string;
var
  I: Integer;
begin
  SetLength(Result, Next(MaxLength + 1));
  for I := 1 to Length(Result) do
    if Next(ZeroOdds) = 0 then
      Result[I] := #0
    else
      Result[I] := Alphabet[Next(Length(Alphabet))];
end;

{ A name the mask may take: its characters in either case, ? and a set one character (a set's first, or another), *
  up to three. }
function NameOf(const Mask: string): string;
var
  I, K: Integer;
begin
  Result := '';
  I := 1;
  while I <= Length(Mask) do
  begin
    case Mask[I] of
      '*':
        for K := 1 to Next(4) do
          Result := Result + NameChars[Next(Length(NameChars))];
      '?':
        Result := Result + NameChars[Next(Length(NameChars))];
      '[':
        begin
          Inc(I);
          if (I <= Length(Mask)) and (Next(2) = 0) then
            Result := Result + Mask[I]
          else
            Result := Result + NameChars[Next(Length(NameChars))];
          while (I <= Length(Mask)) and (Mask[I] <> ']') do
            Inc(I);
        end;
    else
      case Next(3) of
        0: Result := Result + LowerCase(Mask[I]);
        1: Result := Result + UpperCase(Mask[I]);
      else
        Result := Result + Mask[I];
      end;
    end;
    Inc(I);
  end;
  if Next(10) = 0 then
    Result := Result + NameChars[Next(Length(NameChars))];
end;

procedure HashRandomMasks;
var
  K, J, Trues, Refused, Total: Integer;
  Mask, Name, Answer: string;
  CaseSensitive: Boolean;
begin
  Hash := 2166136261;
  Trues := 0;
  Refused := 0;
  Total := 0;
  for K := 1 to 3000 do
  begin
    Mask := RandomText(MaskChars, 10, 200);
    for J := 1 to 4 do
    begin
      if J <= 2 then
        Name := RandomText(NameChars, 8, 100)
      else
        Name := NameOf(Mask);
      for CaseSensitive := False to True do
      begin
        Answer := Outcome(Name + Zeros, Mask + #0#0#0#0, CaseSensitive);
        HashText(Answer);
        Inc(Total);
        if Answer = 'TRUE' then
          Inc(Trues)
        else if Answer <> 'FALSE' then
          Inc(Refused);
      end;
    end;
  end;
  WriteLn('random masks: ', IntToHex(Hash, 8), ', ', Trues, ' TRUE and ', Refused, ' refused of ', Total);
end;

var
  M: TMask;
  Counting: TCountingMask;
  Name, Mask: string;

begin
  Check('Readme.txt', '*.txt');
  Check('README.TXT', '*.txt');
  Check('readme.txt', 'README.*');
  Check('readme', '*.*');
  Check('a.b.c', '*.c');
  Check('a.b.c', '*.b');
  Check('abc', 'a?c');
  Check('ac', 'a?c');
  Check('abc', '???');
  Check('ab', '???');
  Check('abcd', '???');
  Check('abc', 'a*');
  Check('', '*');
  Check('', '');
  Check('a', '');
  Check('', '?*');
  Check('abc', '*?');
  Check('abc', '*b*');
  Check('abc', '*d*');
  Check('ab', 'a**b');
  Check('aXbXc', 'a*b*c');
  Check('aXbXd', 'a*b*c');
  Check('mississippi', '*sip*');
  Check('mississippi', 'm*iss*ppi');
  Check('mississippi', 'm*ss*sx*');
  Check('abab', '*ab');
  Check('abba', '*ab');
  Check('abcabd', '*abd');
  Check('xyxyz', '*x*z');
  Check('aa', '*a*a*a');
  Check('aaa', '*a*a*a');
  { *? is *: the ?s right after a * are dropped }
  Check('', '*?');
  Check('ab', '*???');
  Check('ad', 'a*?d');
  Check('a', '?*?');
  Check('a', '*?*?');
  Check('file1.txt', 'file[0-9].txt');
  Check('fileA.txt', 'file[0-9].txt');
  Check('fileA.txt', 'file[!0-9].txt');
  Check('file5.txt', 'file[!0-9].txt');
  Check('b', '[abc]');
  Check('B', '[abc]');
  Check('d', '[abc]');
  Check('Q', '[a-z]');
  Check('q', '[A-Z]');
  Check('5', '[a-z]');
  Check('B', '[!a-c]');
  Check('m', '[a-cx-z]');
  Check('y', '[a-cx-z]');
  Check('!', '[!a]');
  Check('a', '[!a]');
  Check('A', '[!a]');
  Check('!', '[!!]');
  Check('!', '[a!]');
  Check('^', '[^a]');
  Check('b', '[^a]');
  Check('a*b', 'a[*]b');
  Check('a?b', 'a[?]b');
  Check('aXb', 'a[?]b');
  Check('[', '[[]');
  Check('\', '[\]');
  Check('[a', '\[a');
  Check('a]', '[a]]');
  Check('x]', 'x]');
  Check('x', 'x]');
  Check('ab', '[a][b]');
  { a - first is refused; after a character, a range to what follows it }
  Check('-', '[-a]');
  Check('-', '[!-a]');
  Check('-', '[--]');
  Check('-', '[a-]');
  Check('b', '[a-]x');
  Check('a', '[a--]');
  Check('-', '[a--]');
  Check('a', '[a-]]');
  Check(']', '[a-]]');
  Check('b', '[a-]]');
  Check('c', '[c-a]');
  Check('b', '[c-a]');
  Check('d', '[a-c-e]');
  Check('-', '[a-c-e]');
  Check('b', '[c-a-e]');
  Check('d', '[c-a-e]');
  { ranges of the capitals without CaseSensitive }
  Check('z', '[Z-a]');
  Check('a', '[Z-a]');
  Check('_', '[Z-a]');
  Check('a', '[_-z]');
  Check('`', '[_-z]');
  Check('a', '[A-_]');
  Check('[', '[A-_]');
  { only ASCII's letters without their case }
  Check(#$E9, #$C9);
  Check(#$E9'T'#$E9, #$C9'?'#$C9);
  Check(#$3B1, #$391);
  Check(#$E9, '[A-'#$C9']');
  Check(#$E9, '['#$C0'-'#$FF']');
  Check(#$E9, '[!'#$C9']');
  { a set keeps its characters' low bytes and takes no name's character beyond #$FF }
  Check('A', '['#$141']');
  Check('a', '['#$141']');
  Check('a', '['#$161']');
  Check(#$141, '['#$141']');
  Check(#$141, '[A]');
  Check(#$141, '[!A]');
  Check('B', '[A-'#$141']');
  Check('0', '[A-'#$141']');
  Check('B', '[a-'#$141']');
  Check('B', '['#$141'-C]');
  Check(#$FF, '['#$1FF']');
  Check(#$100, '['#$C0'-'#$FF']');
  Check(#$D83D#$DE00, '?');
  Check(#$D83D#$DE00, '??');
  { sets refused }
  Check('a', '[abc');
  Check('a', '[');
  Check('a', 'x[a');
  Check('a', '*.[!');
  Check('a', '[]');
  Check('a', 'a[]');
  Check('a', '[!]');
  Check('a', 'a[!]');
  Check(']', '[]a]');
  Check('a', 'abc[-');
  Check('a', 'abc[a-b');
  Check('a', '[ab-]');
  Check('a', '[a-b-]');
  Check('a', 'abc[a-'#0#0);
  { a #0 ends the mask where a state would start, but is a range's end; a negated set takes the name's #0 }
  Check('a', 'a'#0'b');
  Check('a', 'a'#0'[');
  Check('a', '[a'#0']');
  Check('a', '[a-'#0'b]');
  Check('ax', '[a-'#0']x');
  Check('a'#0'b', 'a');
  Check('a'#0'b', 'a?b');
  Check('a'#0'b', 'a[!x]b');
  Check('a'#0'b', 'a*[!x]b');
  Check('x'#0#0, 'x[!a]');
  Check('x'#0#0, 'x[!a]?');
  Check('x'#0#0, 'x[!a]*');
  Check('x'#0#0, 'x[!'#$100']');
  Check(#0#0, '*[!a][!a]');
  { at most 30 states after a *, the 31st refused at its last character once the sets are read }
  Check(Repeated('a', 30), Repeated('*a', 30));
  Check(Repeated('a', 29), Repeated('*a', 30));
  Check(Repeated('a', 31), Repeated('*a', 31));
  Check('a', Repeated('a*', 31));
  Check('a', Repeated('*[a]', 31));
  Check('a', Repeated('*a', 30) + '*?');
  Check('a', Repeated('*a', 31) + '[');
  Check('a', Repeated('*a', 30) + '[]*a');
  Check('', Repeated('*?', 40));
  WriteLn(MatchesMask('README.TXT', '*.txt'), ' ', MatchesMask('README.TXT', '*.txt', False), ' ',
    MatchesMask('README.TXT', '*.txt', True));
  M := TMask.Create('*.pas');
  try
    for Name in ['unit1.pas', 'Unit2.PAS', 'unit3.pas.bak', 'pas', '.pas'] do
      WriteLn(Name, ' ', M.Matches(Name));
  finally
    M.Free;
  end;
  M := TMask.Create('*.PAS', True);
  try
    for Name in ['unit1.pas', 'Unit2.PAS', 'unit3.Pas'] do
      WriteLn(Name, ' ', M.Matches(Name));
  finally
    M.Free;
  end;
  M := TMask.Create('[A-C]*', False);
  try
    for Name in ['apple', 'Banana', 'date'] do
      WriteLn(Name, ' ', M.Matches(Name));
  finally
    M.Free;
  end;
  for Mask in ['[a', 'x[]', Repeated('*a', 31)] do
    try
      M := TMask.Create(Mask);
      WriteLn('''', Mask, ''' made');
      M.Free;
    except
      on E: EMaskException do
        WriteLn('TMask.Create: ', E.Message);
    end;
  Counting := TCountingMask.Create('x');
  try
    for Mask in ['', 'a', 'abc', '?', '*', '**', '*?', '*??a', 'a*b', '[a-c]x', 'a**b*', '*a*?', Repeated('*a', 31)] do
      WriteLn('''', Mask, ''' ', Counting.Count(Mask), ' states');
    Counting.Clear;
    WriteLn('no states: ', Counting.Matches(''), ' ', Counting.Matches('x'));
    Counting.Count('a*');
    WriteLn('a*: ', Counting.Matches('abc'), ' ', Counting.Matches('b'));
  finally
    Counting.Free;
  end;
  HashRandomMasks;
end.

(* Output:
'Readme.txt' '*.txt' TRUE TRUE
'README.TXT' '*.txt' TRUE FALSE
'readme.txt' 'README.*' TRUE FALSE
'readme' '*.*' FALSE FALSE
'a.b.c' '*.c' TRUE TRUE
'a.b.c' '*.b' FALSE FALSE
'abc' 'a?c' TRUE TRUE
'ac' 'a?c' FALSE FALSE
'abc' '???' TRUE TRUE
'ab' '???' FALSE FALSE
'abcd' '???' FALSE FALSE
'abc' 'a*' TRUE TRUE
'' '*' TRUE TRUE
'' '' TRUE TRUE
'a' '' FALSE FALSE
'' '?*' FALSE FALSE
'abc' '*?' TRUE TRUE
'abc' '*b*' TRUE TRUE
'abc' '*d*' FALSE FALSE
'ab' 'a**b' TRUE TRUE
'aXbXc' 'a*b*c' TRUE TRUE
'aXbXd' 'a*b*c' FALSE FALSE
'mississippi' '*sip*' TRUE TRUE
'mississippi' 'm*iss*ppi' TRUE TRUE
'mississippi' 'm*ss*sx*' FALSE FALSE
'abab' '*ab' TRUE TRUE
'abba' '*ab' FALSE FALSE
'abcabd' '*abd' TRUE TRUE
'xyxyz' '*x*z' TRUE TRUE
'aa' '*a*a*a' FALSE FALSE
'aaa' '*a*a*a' TRUE TRUE
'' '*?' TRUE TRUE
'ab' '*???' TRUE TRUE
'ad' 'a*?d' TRUE TRUE
'a' '?*?' TRUE TRUE
'a' '*?*?' TRUE TRUE
'file1.txt' 'file[0-9].txt' TRUE TRUE
'fileA.txt' 'file[0-9].txt' FALSE FALSE
'fileA.txt' 'file[!0-9].txt' TRUE TRUE
'file5.txt' 'file[!0-9].txt' FALSE FALSE
'b' '[abc]' TRUE TRUE
'B' '[abc]' TRUE FALSE
'd' '[abc]' FALSE FALSE
'Q' '[a-z]' TRUE FALSE
'q' '[A-Z]' TRUE FALSE
'5' '[a-z]' FALSE FALSE
'B' '[!a-c]' FALSE TRUE
'm' '[a-cx-z]' FALSE FALSE
'y' '[a-cx-z]' TRUE TRUE
'!' '[!a]' TRUE TRUE
'a' '[!a]' FALSE FALSE
'A' '[!a]' FALSE TRUE
'!' '[!!]' FALSE FALSE
'!' '[a!]' TRUE TRUE
'^' '[^a]' TRUE TRUE
'b' '[^a]' FALSE FALSE
'a*b' 'a[*]b' TRUE TRUE
'a?b' 'a[?]b' TRUE TRUE
'aXb' 'a[?]b' FALSE FALSE
'[' '[[]' TRUE TRUE
'\' '[\]' TRUE TRUE
'[a' '\[a' EMaskException: '\[a' is an invalid mask at (4)
'a]' '[a]]' TRUE TRUE
'x]' 'x]' TRUE TRUE
'x' 'x]' FALSE FALSE
'ab' '[a][b]' TRUE TRUE
'-' '[-a]' EMaskException: '[-a]' is an invalid mask at (2)
'-' '[!-a]' EMaskException: '[!-a]' is an invalid mask at (3)
'-' '[--]' EMaskException: '[--]' is an invalid mask at (2)
'-' '[a-]' EMaskException: '[a-]' is an invalid mask at (5)
'b' '[a-]x' EMaskException: '[a-]x' is an invalid mask at (6)
'a' '[a--]' TRUE TRUE
'-' '[a--]' FALSE FALSE
'a' '[a-]]' TRUE TRUE
']' '[a-]]' TRUE FALSE
'b' '[a-]]' TRUE FALSE
'c' '[c-a]' TRUE TRUE
'b' '[c-a]' FALSE FALSE
'd' '[a-c-e]' TRUE TRUE
'-' '[a-c-e]' FALSE FALSE
'b' '[c-a-e]' FALSE FALSE
'd' '[c-a-e]' TRUE TRUE
'z' '[Z-a]' TRUE FALSE
'a' '[Z-a]' FALSE TRUE
'_' '[Z-a]' FALSE TRUE
'a' '[_-z]' FALSE TRUE
'`' '[_-z]' FALSE TRUE
'a' '[A-_]' TRUE FALSE
'[' '[A-_]' TRUE TRUE
'#$E9' '#$C9' FALSE FALSE
'#$E9T#$E9' '#$C9?#$C9' FALSE FALSE
'#$3B1' '#$391' FALSE FALSE
'#$E9' '[A-#$C9]' FALSE FALSE
'#$E9' '[#$C0-#$FF]' TRUE TRUE
'#$E9' '[!#$C9]' TRUE TRUE
'A' '[#$141]' TRUE TRUE
'a' '[#$141]' TRUE FALSE
'a' '[#$161]' FALSE TRUE
'#$141' '[#$141]' FALSE FALSE
'#$141' '[A]' FALSE FALSE
'#$141' '[!A]' TRUE TRUE
'B' '[A-#$141]' TRUE TRUE
'0' '[A-#$141]' TRUE TRUE
'B' '[a-#$141]' TRUE FALSE
'B' '[#$141-C]' FALSE FALSE
'#$FF' '[#$1FF]' TRUE TRUE
'#$100' '[#$C0-#$FF]' FALSE FALSE
'#$D83D#$DE00' '?' FALSE FALSE
'#$D83D#$DE00' '??' TRUE TRUE
'a' '[abc' EMaskException: '[abc' is an invalid mask at (5)
'a' '[' EMaskException: '[' is an invalid mask at (2)
'a' 'x[a' EMaskException: 'x[a' is an invalid mask at (4)
'a' '*.[!' EMaskException: '*.[!' is an invalid mask at (5)
'a' '[]' EMaskException: '[]' is an invalid mask at (2)
'a' 'a[]' EMaskException: 'a[]' is an invalid mask at (3)
'a' '[!]' EMaskException: '[!]' is an invalid mask at (3)
'a' 'a[!]' EMaskException: 'a[!]' is an invalid mask at (4)
']' '[]a]' EMaskException: '[]a]' is an invalid mask at (2)
'a' 'abc[-' EMaskException: 'abc[-' is an invalid mask at (5)
'a' 'abc[a-b' EMaskException: 'abc[a-b' is an invalid mask at (8)
'a' '[ab-]' EMaskException: '[ab-]' is an invalid mask at (6)
'a' '[a-b-]' EMaskException: '[a-b-]' is an invalid mask at (7)
'a' 'abc[a-#$00#$00' EMaskException: 'abc[a-#$00#$00' is an invalid mask at (8)
'a' 'a#$00b' TRUE TRUE
'a' 'a#$00[' TRUE TRUE
'a' '[a#$00]' EMaskException: '[a#$00]' is an invalid mask at (3)
'a' '[a-#$00b]' TRUE TRUE
'ax' '[a-#$00]x' TRUE TRUE
'a#$00b' 'a' TRUE TRUE
'a#$00b' 'a?b' FALSE FALSE
'a#$00b' 'a[!x]b' TRUE TRUE
'a#$00b' 'a*[!x]b' TRUE TRUE
'x#$00#$00' 'x[!a]' TRUE TRUE
'x#$00#$00' 'x[!a]?' FALSE FALSE
'x#$00#$00' 'x[!a]*' TRUE TRUE
'x#$00#$00' 'x[!#$100]' FALSE FALSE
'#$00#$00' '*[!a][!a]' TRUE TRUE
'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaa' '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a' TRUE TRUE
'aaaaaaaaaaaaaaaaaaaaaaaaaaaaa' '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a' FALSE FALSE
'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa' '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a' EMaskException: '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a' is an invalid mask at (62)
'a' 'a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*' EMaskException: 'a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*' is an invalid mask at (63)
'a' '*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]' EMaskException: '*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]*[a]' is an invalid mask at (124)
'a' '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*?' EMaskException: '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*?' is an invalid mask at (63)
'a' '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a[' EMaskException: '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a[' is an invalid mask at (64)
'a' '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a[]*a' EMaskException: '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a[]*a' is an invalid mask at (62)
'' '*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?*?' TRUE TRUE
TRUE TRUE FALSE
unit1.pas TRUE
Unit2.PAS TRUE
unit3.pas.bak FALSE
pas FALSE
.pas TRUE
unit1.pas FALSE
Unit2.PAS TRUE
unit3.Pas FALSE
apple TRUE
Banana TRUE
date FALSE
TMask.Create: '[a' is an invalid mask at (3)
TMask.Create: 'x[]' is an invalid mask at (3)
TMask.Create: '*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a' is an invalid mask at (62)
'' 1 states
'a' 2 states
'abc' 4 states
'?' 2 states
'*' 1 states
'**' 1 states
'*?' 1 states
'*??a' 2 states
'a*b' 3 states
'[a-c]x' 3 states
'a**b*' 3 states
'*a*?' 2 states
'*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a*a' 32 states
no states: FALSE FALSE
a*: TRUE FALSE
random masks: 827F1CBC, 6953 TRUE and 6496 refused of 24000
*)
