program BooleanConstantOperations;
{ A Boolean typecast's constant (Boolean(5), Boolean(256)) in conditions, not, and, or, xor, Succ, Pred and typecasts
  (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant in Conditions, not, and, Succ and Integer Casts, as dcc64"),
  as dcc64 37.0 folds it, by the ordinal it keeps: not gives 1 of 0 and 0 of others; and the second's where the first's
  is not 0, else the first's; or the first's where it is not 0, else the second's; xor their bits'; Succ and Pred one
  more and one less in 32 bits. A condition (if, while, repeat) holds where that ordinal is not 0 (if Boolean(256) runs
  its statement); the comparisons compare it as an Integer's 32 bits; a typecast to an integer, a character or an
  enumeration gives it as an Integer's 32 bits wrapped to the type (Byte(Boolean(5)) 5), to a ByteBool, WordBool or
  LongBool True where it is not 0; Ord cuts it to a ShortInt; and as a value, written, assigned or passed, it is False or
  True as its low byte is 0 or not. In a program's main block, a routine, a method and a unit (BooleanConstantOperationsUnit).
  The expected output is dcc64's. }

{$APPTYPE CONSOLE}

uses
  BooleanConstantOperationsUnit;

type
  TColor = (Red, Green, Blue);

  TTester = class
    procedure Loops;
  end;

const
  KNot5 = not Boolean(5);
  KOr = Boolean(256) or False;
  KAnd = Boolean(5) and Boolean(2);
  KSucc = Succ(Boolean(5));
  KWide = ByteBool(Boolean(256));

var
  B: Boolean;
  N: Integer;

procedure Show(const What: string; X: Boolean);
begin
  Write(What, ' ', X, ' ');
  if X then Write('T') else Write('F');
  WriteLn;
end;

procedure Labels(X: Boolean);
begin
  Write(X, ':');
  case X of
    Boolean(5) or False: Write(' or5');
    Succ(Boolean(6)): Write(' succ6');
    Boolean(256) and True: Write(' and256');
  else
    Write(' else');
  end;
  case X of
    not Boolean(5): Write(' not5');
    Boolean(3) xor Boolean(2): Write(' xor32');
  else
    Write(' else');
  end;
  WriteLn;
end;

procedure InRoutine;
begin
  if Boolean(256) then WriteLn('routine if256 yes') else WriteLn('routine if256 no');
  WriteLn('routine or256F ', Ord(Boolean(256) or False), ' ', Byte(Boolean(5) and Boolean(2)));
  N := 0;
  while Boolean(256) or False do
  begin
    Inc(N);
    if N > 1 then Break;
  end;
  WriteLn('routine while ', N);
end;

procedure TTester.Loops;
var
  Count: Integer;
begin
  Count := 0;
  while Succ(Boolean(255)) do
  begin
    Inc(Count);
    if Count > 2 then Break;
  end;
  WriteLn('method while ', Count);
  if not Boolean(256) then WriteLn('method ifnot256 yes') else WriteLn('method ifnot256 no');
  WriteLn('method Int64 ', Int64(Boolean(4000000000) xor Boolean(5)), ' ', Ord(Pred(Boolean(0))));
end;

begin
  WriteLn('not5 ', Ord(not Boolean(5)), ' ', not Boolean(5));
  WriteLn('not256 ', Ord(not Boolean(256)), ' ', not Boolean(256));
  WriteLn('not255 ', Ord(not Boolean(255)), ' ', not Boolean(255));
  WriteLn('not1 ', Ord(not Boolean(1)), ' ', not Boolean(1));
  WriteLn('not0 ', Ord(not Boolean(0)), ' ', not Boolean(0));
  WriteLn('notnot5 ', Ord(not not Boolean(5)), ' ', not not Boolean(5));
  WriteLn('and52 ', Ord(Boolean(5) and Boolean(2)), ' ', Boolean(5) and Boolean(2));
  WriteLn('and5T ', Ord(Boolean(5) and True), ' ', Boolean(5) and True);
  WriteLn('andT5 ', Ord(True and Boolean(5)), ' ', True and Boolean(5));
  WriteLn('and5F ', Ord(Boolean(5) and False), ' ', Boolean(5) and False);
  WriteLn('and256T ', Ord(Boolean(256) and True), ' ', Boolean(256) and True);
  WriteLn('or256F ', Ord(Boolean(256) or False), ' ', Boolean(256) or False);
  WriteLn('or5F ', Ord(Boolean(5) or False), ' ', Boolean(5) or False);
  WriteLn('or52 ', Ord(Boolean(5) or Boolean(2)), ' ', Boolean(5) or Boolean(2));
  WriteLn('or256T ', Ord(Boolean(256) or True), ' ', Boolean(256) or True);
  WriteLn('xor5T ', Ord(Boolean(5) xor True), ' ', Boolean(5) xor True);
  WriteLn('xor52 ', Ord(Boolean(5) xor Boolean(2)), ' ', Boolean(5) xor Boolean(2));
  WriteLn('xor256F ', Ord(Boolean(256) xor False), ' ', Boolean(256) xor False);
  WriteLn('succ5 ', Ord(Succ(Boolean(5))), ' ', Succ(Boolean(5)));
  WriteLn('pred5 ', Ord(Pred(Boolean(5))), ' ', Pred(Boolean(5)));
  WriteLn('succ255 ', Ord(Succ(Boolean(255))), ' ', Succ(Boolean(255)));
  WriteLn('pred256 ', Ord(Pred(Boolean(256))), ' ', Pred(Boolean(256)));
  WriteLn('succ1 ', Ord(Succ(Boolean(1))), ' succsucc5 ', Ord(Succ(Succ(Boolean(5)))), ' pred5 ', Byte(Pred(Boolean(5))));
  WriteLn('succmax ', Integer(Succ(Boolean(4294967295))), ' predbig ', Cardinal(Pred(Boolean(4294967295))));
  WriteLn('pred0 ', Ord(Pred(Boolean(0))), ' ', Int64(Pred(Boolean(0))), ' ', Cardinal(Pred(Boolean(0))), ' ',
    Pred(Boolean(0)) < False, ' ', Pred(Boolean(0)) > True);
  WriteLn('Byte5 ', Byte(Boolean(5)), ' Byte256 ', Byte(Boolean(256)), ' Int300 ', Integer(Boolean(300)), ' Short200 ',
    ShortInt(Boolean(200)));
  WriteLn('Word70000 ', Word(Boolean(70000)), ' Int70000 ', Integer(Boolean(70000)), ' Card ', Cardinal(Boolean(4000000000)),
    ' Int64 ', Int64(Boolean(4000000000)));
  WriteLn('Int5000000000 ', Int64(Boolean(5000000000)), ' Intneg ', Integer(Boolean(-5)), ' Char ', Ord(Char(Boolean(65))),
    ' AnsiChar ', Ord(AnsiChar(Boolean(321))));
  WriteLn('ByteNot ', Byte(not Boolean(5)), ' ByteOr ', Byte(Boolean(5) or False), ' ByteSucc ', Byte(Succ(Boolean(5))));
  WriteLn('Byteand ', Byte(Boolean(5) and Boolean(2)), ' Bytexor ', Byte(Boolean(5) xor Boolean(5)), ' Wordor ',
    Word(Boolean(300) or False));
  WriteLn('enum ', Ord(TColor(Boolean(2))), ' ', Ord(TColor(Boolean(256))));
  WriteLn('wide ', ByteBool(Boolean(256)), ' ', WordBool(Boolean(256)), ' ', LongBool(Boolean(256)), ' ', KWide, ' ',
    WordBool(Boolean(5) and False), ' ', LongBool(not Boolean(5)));
  WriteLn('Booleanof ', Ord(Boolean(Boolean(5) or False)), ' ', Ord(Boolean(Succ(Boolean(5)))));
  if Boolean(256) then WriteLn('if256 yes') else WriteLn('if256 no');
  if Boolean(5) then WriteLn('if5 yes') else WriteLn('if5 no');
  if not Boolean(5) then WriteLn('ifnot5 yes') else WriteLn('ifnot5 no');
  if not Boolean(256) then WriteLn('ifnot256 yes') else WriteLn('ifnot256 no');
  if Boolean(5) and Boolean(2) then WriteLn('ifand52 yes') else WriteLn('ifand52 no');
  if Boolean(256) and True then WriteLn('ifand256T yes') else WriteLn('ifand256T no');
  if Boolean(256) or False then WriteLn('ifor256F yes') else WriteLn('ifor256F no');
  if Boolean(5) xor True then WriteLn('ifxor5T yes') else WriteLn('ifxor5T no');
  if Succ(Boolean(255)) then WriteLn('ifsucc255 yes') else WriteLn('ifsucc255 no');
  if Pred(Boolean(0)) then WriteLn('ifpred0 yes') else WriteLn('ifpred0 no');
  N := 0;
  while Boolean(256) do
  begin
    Inc(N);
    if N > 2 then Break;
  end;
  WriteLn('while256 ', N);
  N := 0;
  repeat
    Inc(N);
    if N > 2 then Break;
  until Boolean(256);
  WriteLn('repeat256 ', N);
  N := 0;
  repeat
    Inc(N);
    if N > 2 then Break;
  until not Boolean(256);
  WriteLn('repeatnot256 ', N);
  WriteLn('K ', Ord(KNot5), ' ', Ord(KOr), ' ', Ord(KAnd), ' ', Ord(KSucc), ' ', KNot5, ' ', KOr, ' ', KAnd, ' ', KSucc);
  if KOr then WriteLn('ifKOr yes') else WriteLn('ifKOr no');
  B := not Boolean(5); Show('Bnot5', B);
  B := Boolean(256) or False; Show('Bor256', B);
  B := Boolean(5) and Boolean(2); Show('Band52', B);
  B := Succ(Boolean(5)); Show('Bsucc5', B);
  B := Boolean(256); Show('B256', B);
  Show('arg not5', not Boolean(5));
  Show('arg and52', Boolean(5) and Boolean(2));
  Show('arg or256', Boolean(256) or False);
  WriteLn('cmp ', not Boolean(5) = True, ' ', Boolean(5) and True = True, ' ', (Boolean(5) or False) = Boolean(5), ' ',
    Succ(Boolean(5)) > True);
  WriteLn('cmp2 ', (Boolean(256) or False) = False, ' ', Boolean(256) or False < True, ' ', not Boolean(256) = True);
  WriteLn('big ', Boolean(4000000000) > True, ' ', Boolean(4000000000) < False, ' ', Boolean(2147483648) < False, ' ',
    Boolean(2147483647) > True);
  WriteLn('pred ', Pred(Boolean(0)) = Boolean(4294967295), ' ', Succ(Boolean(4294967295)) = False, ' ',
    Pred(Boolean(0)) < Boolean(5));
  N := Ord(Boolean(5) or False) + 0;
  WriteLn('arith ', N);
  Labels(False);
  Labels(True);
  InRoutine;
  with TTester.Create do
  begin
    Loops;
    Free;
  end;
  UnitTests;
  if KUnitOr then WriteLn('program if KUnitOr: yes') else WriteLn('program if KUnitOr: no');
  WriteLn('program Ord(KUnitAnd): ', Ord(KUnitAnd));
end.
(* Output:
not5 0 FALSE
not256 0 FALSE
not255 0 FALSE
not1 0 FALSE
not0 1 TRUE
notnot5 1 TRUE
and52 2 TRUE
and5T 1 TRUE
andT5 5 TRUE
and5F 0 FALSE
and256T 1 TRUE
or256F 0 FALSE
or5F 5 TRUE
or52 5 TRUE
or256T 0 FALSE
xor5T 4 TRUE
xor52 7 TRUE
xor256F 0 FALSE
succ5 6 TRUE
pred5 4 TRUE
succ255 0 FALSE
pred256 -1 TRUE
succ1 2 succsucc5 7 pred5 4
succmax 0 predbig 4294967294
pred0 -1 -1 4294967295 TRUE FALSE
Byte5 5 Byte256 0 Int300 300 Short200 -56
Word70000 4464 Int70000 70000 Card 4000000000 Int64 -294967296
Int5000000000 1 Intneg 1 Char 65 AnsiChar 65
ByteNot 0 ByteOr 5 ByteSucc 6
Byteand 2 Bytexor 0 Wordor 300
enum 2 0
wide TRUE TRUE TRUE TRUE FALSE FALSE
Booleanof 5 6
if256 yes
if5 yes
ifnot5 no
ifnot256 no
ifand52 yes
ifand256T yes
ifor256F yes
ifxor5T yes
ifsucc255 yes
ifpred0 yes
while256 3
repeat256 1
repeatnot256 3
K 0 0 2 6 FALSE FALSE TRUE TRUE
ifKOr yes
Bnot5 FALSE F
Bor256 FALSE F
Band52 TRUE T
Bsucc5 TRUE T
B256 FALSE F
arg not5 FALSE F
arg and52 TRUE T
arg or256 FALSE F
cmp FALSE TRUE TRUE TRUE
cmp2 FALSE FALSE FALSE
big FALSE TRUE TRUE TRUE
pred TRUE TRUE TRUE
arith 5
FALSE: else not5
TRUE: and256 xor32
routine if256 yes
routine or256F 0 2
routine while 2
method while 3
method ifnot256 no
method Int64 -294967291 -1
unit if KUnitOr: yes
unit if KUnitNot: no
unit Ord: 0 2 0 2 FALSE TRUE
unit repeat until not KUnitOr: 3
program if KUnitOr: yes
program Ord(KUnitAnd): 2
*)
