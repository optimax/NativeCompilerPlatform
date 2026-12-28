program StringsAndPChars;
{ A string compared with and joined to a PChar, a PAnsiChar or an array of characters, as dcc64 37.0 takes them (TO-DO-PAS
  "Native Pascal: Strings Compared With PChars and Character Arrays"): a PChar's characters up to their #0 ('' for nil), a
  PAnsiChar's bytes, an array's characters up to its first #0 where its index starts at 0 and all of them where it starts
  elsewhere; each comparison operator on either side, + on either side and the type it gives, string literals and
  characters beside a PChar, AnsiString beside a PAnsiChar and an array of AnsiChar, a short string beside them, a record's
  fields as the VCL compares them (Item.szID = '', Message.Section = ''), a PAnsiChar assigned to a string; two PChars
  compare as pointers. }

{$APPTYPE CONSOLE}

type
  TName = array[0..7] of Char;
  TAnsiName = array[0..7] of AnsiChar;
  TFive = array[1..5] of Char;
  TItem = record
    ID: array[0..15] of Char;
    Section: PChar;
  end;

var
  Buffer, Twin: TName;
  Bytes: TAnsiName;
  Five: TFive;
  Full: array[0..2] of Char;
  P, Q: PChar;
  A: PAnsiChar;
  S: string;
  T: AnsiString;
  W: WideString;
  Short: ShortString;
  C: Char;
  Item: TItem;

procedure Put(var Target: array of Char; const Text: string);
var
  I: Integer;
begin
  for I := 0 to High(Target) do
    if I < Length(Text) then
      Target[I] := Text[I + 1]
    else
      Target[I] := #0;
end;

procedure PutAnsi(var Target: array of AnsiChar; const Text: AnsiString);
var
  I: Integer;
begin
  for I := 0 to High(Target) do
    if I < Length(Text) then
      Target[I] := Text[I + 1]
    else
      Target[I] := #0;
end;

procedure Kind(const Text: string); overload;
begin
  WriteLn('string: ', Text);
end;

procedure Kind(const Text: AnsiString); overload;
begin
  WriteLn('AnsiString: ', Text);
end;

procedure Compare(const Name, S: string; P: PChar);
begin
  WriteLn(Name, ': ', S = P, ' ', S <> P, ' ', S < P, ' ', S > P, ' ', S <= P, ' ', S >= P, ' | ',
    P = S, ' ', P <> S, ' ', P < S, ' ', P > S, ' ', P <= S, ' ', P >= S);
end;

procedure CompareArray(const S: string);
begin
  WriteLn('[', S, ']: ', S = Buffer, ' ', S <> Buffer, ' ', S < Buffer, ' ', S > Buffer, ' ', S <= Buffer, ' ', S >= Buffer, ' | ',
    Buffer = S, ' ', Buffer <> S, ' ', Buffer < S, ' ', Buffer > S, ' ', Buffer <= S, ' ', Buffer >= S);
end;

procedure CompareAnsi(const Name: string; const T: AnsiString; A: PAnsiChar);
begin
  WriteLn(Name, ': ', T = A, ' ', T <> A, ' ', T < A, ' ', T > A, ' ', T <= A, ' ', T >= A, ' | ',
    A = T, ' ', A <> T, ' ', A < T, ' ', A > T, ' ', A <= T, ' ', A >= T);
end;

function Found: PChar;
begin
  Result := 'found';
end;

function Named: TName;
begin
  Put(Result, 'named');
end;

begin
  Put(Buffer, 'abc');
  P := Buffer;
  Compare('abc', 'abc', P);
  Compare('abd', 'abd', P);
  Compare('ab', 'ab', P);
  Compare('empty', '', P);
  Compare('nil', '', nil);
  Compare('nil abc', 'abc', nil);
  S := 'xy';
  WriteLn(S + P, ' ', P + S, ' ', Length(S + P));
  P := nil;
  WriteLn('[', S + P, '] [', P + S, '] ', P = '', ' ', P <> '', ' ', '' = P, ' ', P < 'a', ' ', P = #0);
  P := Buffer;
  WriteLn(P = '', ' ', P = 'abc', ' ', 'abc' = P, ' ', P < 'abd', ' ', P + 'd', ' ', 'z' + P, ' ', P + 'de');
  C := 'a';
  P := 'a';
  WriteLn(C = P, ' ', P = C, ' ', P < C, ' ', P = 'a', ' ', P = #0, ' ', C + P, ' ', P + C, ' ', P + #33);
  Kind(P + C);
  Kind(C + P);

  // Two PChars compare as pointers.
  Put(Twin, 'abc');
  P := Buffer;
  Q := Twin;
  WriteLn(P = Q, ' ', P <> Q);
  Q := Buffer;
  WriteLn(P = Q);

  // A PChar a function returns.
  WriteLn(Found = 'found', ' ', 'found' <> Found, ' ', Found + '!', ' ', S + Found);

  // An array from 0: its characters up to its first #0.
  Put(Buffer, 'ab'#0'cd');
  CompareArray('ab');
  CompareArray('abc');
  CompareArray('a');
  CompareArray('');
  WriteLn(Buffer = '', ' ', Buffer = 'ab', ' ', 'ab' = Buffer, ' ', Buffer <> 'ab'#0'cd', ' ', Buffer = 'abcdefghij');
  S := '<';
  WriteLn(S + Buffer + '>', ' ', Buffer + S, ' ', Length(S + Buffer), ' ', Buffer + 'xy', ' ', 'xy' + Buffer);
  Kind(S + Buffer);
  Kind(Buffer + S);

  // An array from 0 without #0: all its characters.
  Put(Full, 'pqr');
  WriteLn(Full = 'pqr', ' ', S + Full, ' ', Length(Full + S), ' ', Full < 'pqrs');

  // An array from 1: all its characters, a #0 among them.
  Put(Five, 'ab'#0'cd');
  WriteLn(Five = 'ab', ' ', Five = 'ab'#0'cd', ' ', Length(S + Five), ' ', Five > 'ab', ' ', Length(Five + S));
  Put(Five, 'hello');
  WriteLn(Five = 'hello', ' ', S + Five, ' ', Five + S);

  // An array a function returns.
  WriteLn(Named = 'named', ' ', Named + '!!', ' ', 'un' + Named, ' ', Named <> S);

  // As the VCL compares them: Item.szID = '', Message.Section = '', Key + LayoutName.
  Put(Item.ID, '');
  Item.Section := nil;
  WriteLn(Item.ID = '', ' ', Item.Section = '');
  Put(Item.ID, 'link');
  Item.Section := 'intl';
  WriteLn(Item.ID = '', ' ', Item.ID = 'link', ' ', Item.Section = '', ' ', Item.Section = 'intl', ' ', 'Key\' + Item.ID);

  // A PAnsiChar, an AnsiString and an array of AnsiChar.
  PutAnsi(Bytes, 'abc');
  A := Bytes;
  CompareAnsi('abc', 'abc', A);
  CompareAnsi('abd', 'abd', A);
  CompareAnsi('ab', 'ab', A);
  CompareAnsi('empty', '', A);
  CompareAnsi('nil', '', nil);
  T := 'xy';
  S := 'uv';
  Kind(T + A);
  Kind(A + T);
  Kind(S + A);
  Kind(A + S);
  Kind(T + Bytes);
  Kind(Bytes + T);
  Kind(S + Bytes);
  Kind(Bytes + 'zz');
  Kind(A + 'z');
  Kind(A + 'zz');
  Kind(A + C);
  Kind(C + A);
  WriteLn(T = A, ' ', T < Bytes, ' ', Bytes = 'abc', ' ', 'abd' > Bytes, ' ', S = A, ' ', A = S, ' ', S < Bytes, ' ', A = 'abc', ' ', A = 'a');

  // Strings of the other kind beside them.
  P := Buffer;
  Kind(T + P);
  Kind(P + T);
  Kind(T + Buffer);
  Kind(Buffer + T);
  WriteLn(T = P, ' ', T < Buffer, ' ', Length(T + Five));
  W := 'ab';
  WriteLn(W = P, ' ', W + P, ' ', W = Buffer, ' ', W + Buffer);

  // A short string.
  Short := 'abc';
  WriteLn(Short = A, ' ', Short = Bytes, ' ', Short < Bytes, ' ', Short = P, ' ', Short + P);
  Kind(Short + A);
  Kind(A + Short);
  Kind(Short + P);

  // A PAnsiChar assigned and converted to a string.
  S := A;
  WriteLn(S, ' ', Length(S), ' ', string(A));
  A := nil;
  T := '';
  WriteLn(T = A, ' ', A <> T, ' [', T + A, ']');
end.

(* Output:
abc: TRUE FALSE FALSE FALSE TRUE TRUE | TRUE FALSE FALSE FALSE TRUE TRUE
abd: FALSE TRUE FALSE TRUE FALSE TRUE | FALSE TRUE TRUE FALSE TRUE FALSE
ab: FALSE TRUE TRUE FALSE TRUE FALSE | FALSE TRUE FALSE TRUE FALSE TRUE
empty: FALSE TRUE TRUE FALSE TRUE FALSE | FALSE TRUE FALSE TRUE FALSE TRUE
nil: TRUE FALSE FALSE FALSE TRUE TRUE | TRUE FALSE FALSE FALSE TRUE TRUE
nil abc: FALSE TRUE FALSE TRUE FALSE TRUE | FALSE TRUE TRUE FALSE TRUE FALSE
xyabc abcxy 5
[xy] [xy] TRUE FALSE TRUE TRUE FALSE
FALSE TRUE TRUE TRUE abcd zabc abcde
TRUE TRUE FALSE TRUE FALSE aa aa a!
string: aa
string: aa
FALSE TRUE
TRUE
TRUE FALSE found! xyfound
[ab]: TRUE FALSE FALSE FALSE TRUE TRUE | TRUE FALSE FALSE FALSE TRUE TRUE
[abc]: FALSE TRUE FALSE TRUE FALSE TRUE | FALSE TRUE TRUE FALSE TRUE FALSE
[a]: FALSE TRUE TRUE FALSE TRUE FALSE | FALSE TRUE FALSE TRUE FALSE TRUE
[]: FALSE TRUE TRUE FALSE TRUE FALSE | FALSE TRUE FALSE TRUE FALSE TRUE
FALSE TRUE TRUE TRUE FALSE
<ab> ab< 3 abxy xyab
string: <ab
string: ab<
TRUE <pqr 4 TRUE
FALSE TRUE 6 TRUE 6
TRUE <hello hello<
TRUE named!! unnamed TRUE
TRUE TRUE
FALSE TRUE FALSE TRUE Key\link
abc: TRUE FALSE FALSE FALSE TRUE TRUE | TRUE FALSE FALSE FALSE TRUE TRUE
abd: FALSE TRUE FALSE TRUE FALSE TRUE | FALSE TRUE TRUE FALSE TRUE FALSE
ab: FALSE TRUE TRUE FALSE TRUE FALSE | FALSE TRUE FALSE TRUE FALSE TRUE
empty: FALSE TRUE TRUE FALSE TRUE FALSE | FALSE TRUE FALSE TRUE FALSE TRUE
nil: TRUE FALSE FALSE FALSE TRUE TRUE | TRUE FALSE FALSE FALSE TRUE TRUE
AnsiString: xyabc
AnsiString: abcxy
string: uvabc
string: abcuv
AnsiString: xyabc
AnsiString: abcxy
string: uvabc
string: abczz
AnsiString: abcz
string: abczz
AnsiString: abca
AnsiString: aabc
FALSE FALSE TRUE TRUE FALSE FALSE FALSE TRUE FALSE
string: xyab
string: abxy
AnsiString: xyab
AnsiString: abxy
FALSE FALSE 7
TRUE abab TRUE abab
TRUE TRUE FALSE FALSE abcab
AnsiString: abcabc
AnsiString: abcabc
string: abcab
abc 3 abc
TRUE FALSE []
*)
