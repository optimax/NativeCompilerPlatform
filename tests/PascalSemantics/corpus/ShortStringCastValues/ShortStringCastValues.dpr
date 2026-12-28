program ShortStringCastValues;
{ A string or a character cast to ShortString is a value of that type, no constant, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: An AnsiChar Constant From #128 Given to a Byte String of Another Code Page", its probes): E2026 where a
  constant must be, an untyped constant's or a typed constant's value; given to a string W1057 'ShortString' to 'string',
  and joined an AnsiString's (W1057 'AnsiString' to 'string'), as a short string variable's. Its Length is a constant, and
  a cast to a string[N] type one too; Length of that a constant of the type's greatest length, as dcc64 folds it. }

{$APPTYPE CONSOLE}

type
  TS5 = string[5];
  TA1251 = type AnsiString(1251);

const
  K1 = ShortString('x');
  K2 = ShortString('x') + #200;
  K3 = TS5('ab');
  K4: ShortString = ShortString('y');
  K5 = Length(ShortString('abc'));
  KS = ShortString(K3);
  K6 = Length(K3) + Length(TS5('abcdefg'));

var
  S: string; A51: TA1251; SS: ShortString;

begin
  S := ShortString('x');
  S := TS5('ab');
  S := ShortString('x') + #200;
  A51 := ShortString('x') + 'y';
  SS := ShortString('x') + 'y';
  if SS = ShortString('x') then S := SS;
  if K5 = 255 then S := K3;
  if (KS = K3) and (K6 = 10) then S := KS;
end.
