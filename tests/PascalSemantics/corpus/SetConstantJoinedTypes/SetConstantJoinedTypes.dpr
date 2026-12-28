program SetConstantJoinedTypes;

{ Set constants of different element types joined in a constant's value, as dcc64 37.0 takes them (TO-DO-PAS "Native
  Pascal: A Set Constant Without a Declared Type, as dcc64", its probes): E2010 naming the two element types, or the
  refused element's E2001, and a set all the same, of the left one's element type, holding what the operator gives,
  which its uses check: E2010 'string' and 'Set', a set of AnsiChar given one of characters, 1 in it E2010, 'a' in it
  W1050. Its SizeOf the bytes of the type dcc64 gives it, 32 where neither list's bytes hold the other's
  ([1] + ['a']), 26 where they do ([1, 200] + ['a']), shown by a division by zero. Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);

const
  SA = ['a'] + [1.5];
  SB = [1.5] + ['a'];
  SC = ['a'] + [1];
  SD = [1] + ['a'];
  SE = ['a'] - [1];
  SF = ['a'] * [1];
  SG = [Red] + [1];
  SH = [1, 200] + ['a'];
  KD = 1 div (SizeOf(SD) - 32);
  KH = 1 div (SizeOf(SH) - 26);

var
  S: string;
  V: set of AnsiChar;
  B: Boolean;

begin
  S := SA;
  S := SB;
  S := SC;
  S := SD;
  S := SE;
  S := SF;
  S := SG;
  V := SA;
  V := SC;
  B := 1 in SA;
  B := 'a' in SC;
end.
