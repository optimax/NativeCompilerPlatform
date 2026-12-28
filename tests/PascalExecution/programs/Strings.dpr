program Strings;
{ Strings: joined with strings and characters, compared (nil as ''), a character changed in one copy and not the other,
  Copy, Pos, Delete, Insert, SetLength, StringOfChar, UpCase, Concat, PChar, string(P), SetString and case over strings. }
var
  S, T, E, U, Nothing: string;
  C: Char;
  I: Integer;
  P: PChar;

function Kind(const Word: string): string;
begin
  case Word of
    'apple', 'pear': Result := 'fruit';
    'carrot': Result := 'vegetable';
    '': Result := 'empty';
  else
    Result := 'other';
  end;
end;

begin
  S := 'Hello';
  T := S + ', ' + 'World' + '!';
  WriteLn(T, ' ', Length(T));
  WriteLn(Length(E), ' ', E = '', ' ', E = S, ' ', S = 'Hello', ' ', '' = E, ' ', E + E = '');
  C := 'x';
  S := S + C;
  U := S;
  S[1] := 'J';
  WriteLn(S, ' ', U, ' ', T);
  WriteLn(Copy(T, 8, 5), '|', Copy(T, 0, 2), '|', Copy(T, 20, 3), '|', Copy(T, 12), '|');
  WriteLn(Pos('World', T), ' ', Pos('xyz', T), ' ', Pos('l', T, 5), ' ', Pos('', T));
  Delete(T, 1, 7);
  WriteLn(T);
  Insert('Big ', T, 1);
  WriteLn(T);
  SetLength(T, 3);
  WriteLn(T, ' ', Length(T));
  SetLength(T, 5);
  WriteLn(Length(T), ' ', Ord(T[5]));
  WriteLn(StringOfChar('*', 5), ' ', UpCase('q'), UpCase('Q'), UpCase('1'));
  WriteLn('abc' < 'abd', ' ', 'abc' < 'ab', ' ', S > T, ' ', 'a' <= 'a', ' ', 'B' < 'a');
  E := '';
  for I := 1 to 5 do
    E := E + Chr(Ord('0') + I);
  WriteLn(E, ' ', Concat('a', 'b', 'c'), ' ', Concat(E, '!'));
  S := 'Pascal';
  P := PChar(S);
  WriteLn(P[0], P[5], ' ', string(P), ' ', Length(string(P)));
  SetString(T, P + 1, 3);
  WriteLn(T);
  U := '';
  WriteLn(U = Nothing, ' ', Nothing = U, ' ', U <> Nothing);
  WriteLn(Kind('apple'), ' ', Kind('carrot'), ' ', Kind('nut'), ' ', Kind(''), ' ', Kind('zebra'));
end.

(* Output:
Hello, World! 13
0 TRUE FALSE TRUE TRUE TRUE
Jellox Hellox Hello, World!
World|He||d!|
8 0 11 0
World!
Big World!
Big 3
5 0
***** QQ1
TRUE FALSE TRUE TRUE TRUE
12345 abc 12345!
Pl Pascal 6
asc
TRUE TRUE FALSE
fruit vegetable other empty other
*)
