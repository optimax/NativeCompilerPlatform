program BooleanConstantTypecasts;
{ A typecast to Boolean of an integer or a character constant (TO-DO-PAS "Native Pascal: A Boolean Typecast of a Constant
  Keeping Its Value, as dcc64"), as dcc64 37.0 folds it: the value kept from 0 to 4294967295, a negative value and an
  8-byte integer's 1 where it is not 0; Ord gives the kept value cut to a ShortInt (Ord(Boolean(5)) 5, Ord(Boolean(255))
  -1), the comparisons compare it (Boolean(5) = True False, Boolean(256) = False False), a case label matches its low
  byte (Boolean(5) neither False nor True, Boolean(256) False), and as a value, written, assigned or passed, it is False
  or True as its low byte is 0 or not (Boolean(256) False, Boolean(4294967296) True). }

{$APPTYPE CONSOLE}

const
  K5 = Boolean(5);
  K256 = Boolean(256);
  KBig = Boolean(4294967296);

var
  B: Boolean;

procedure Show(const What: string; X: Boolean);
begin
  WriteLn(What, ': ', X, ' ', Ord(X), ' ', X = True);
end;

procedure Matches(X: Boolean);
begin
  Write(X, ':');
  case X of
    Boolean(256): Write(' 256');
  else
    Write(' else');
  end;
  case X of
    Boolean(-1): Write(' -1');
  else
    Write(' else');
  end;
  case X of
    Boolean(4294967296): Write(' 4294967296');
  else
    Write(' else');
  end;
  case X of
    Boolean(257): Write(' 257');
  else
    Write(' else');
  end;
  case X of
    Boolean(0): Write(' 0');
    Boolean(5): Write(' 5');
  else
    Write(' else');
  end;
  WriteLn;
end;

begin
  WriteLn('Ord: ', Ord(Boolean(0)), ' ', Ord(Boolean(1)), ' ', Ord(Boolean(2)), ' ', Ord(Boolean(5)), ' ',
    Ord(Boolean(255)), ' ', Ord(Boolean(256)), ' ', Ord(Boolean(-1)), ' ', Ord(Boolean(4294967296)));
  WriteLn('= True: ', Boolean(0) = True, ' ', Boolean(1) = True, ' ', Boolean(2) = True, ' ', Boolean(5) = True, ' ',
    Boolean(255) = True, ' ', Boolean(256) = True, ' ', Boolean(-1) = True, ' ', Boolean(4294967296) = True);
  WriteLn('= False: ', Boolean(0) = False, ' ', Boolean(1) = False, ' ', Boolean(2) = False, ' ', Boolean(5) = False, ' ',
    Boolean(255) = False, ' ', Boolean(256) = False, ' ', Boolean(-1) = False, ' ', Boolean(4294967296) = False);
  WriteLn('written: ', Boolean(0), ' ', Boolean(1), ' ', Boolean(2), ' ', Boolean(5), ' ', Boolean(255), ' ', Boolean(256),
    ' ', Boolean(-1), ' ', Boolean(4294967296));
  WriteLn('compared: ', Boolean(2) = Boolean(5), ' ', Boolean(5) > True, ' ', Boolean(2) < Boolean(5), ' ',
    Boolean(256) < True, ' ', Boolean(256) = Boolean(0), ' ', Boolean(256) <> False);
  WriteLn('K5 ', K5, ' ', Ord(K5), ' ', K5 = True, ', K256 ', K256, ' ', Ord(K256), ' ', K256 = False, ', KBig ', KBig, ' ',
    Ord(KBig), ' ', KBig = True);
  WriteLn('Boolean(''a''): ', Ord(Boolean('a')), ' ', Boolean('a') = True);
  Show('Boolean(256)', Boolean(256));
  Show('Boolean(4294967296)', Boolean(4294967296));
  Show('Boolean(-1)', Boolean(-1));
  Show('K256', K256);
  Show('KBig', KBig);
  B := Boolean(4294967296);
  WriteLn('B := Boolean(4294967296): ', B, ' ', Ord(B), ' ', B = True);
  B := K256;
  WriteLn('B := K256: ', B, ' ', Ord(B), ' ', B = False);
  if Boolean(4294967296) then
    WriteLn('if Boolean(4294967296): True')
  else
    WriteLn('if Boolean(4294967296): False');
  if KBig then
    WriteLn('if KBig: True')
  else
    WriteLn('if KBig: False');
  Matches(False);
  Matches(True);
end.
(* Output:
Ord: 0 1 2 5 -1 0 1 1
= True: FALSE TRUE FALSE FALSE FALSE FALSE TRUE TRUE
= False: TRUE FALSE FALSE FALSE FALSE FALSE FALSE FALSE
written: FALSE TRUE TRUE TRUE TRUE FALSE TRUE TRUE
compared: FALSE TRUE TRUE FALSE FALSE TRUE
K5 TRUE 5 FALSE, K256 FALSE 0 FALSE, KBig TRUE 1 TRUE
Boolean('a'): 97 FALSE
Boolean(256): FALSE 0 FALSE
Boolean(4294967296): TRUE 1 TRUE
Boolean(-1): TRUE 1 TRUE
K256: FALSE 0 FALSE
KBig: TRUE 1 TRUE
B := Boolean(4294967296): TRUE 1 TRUE
B := K256: FALSE 0 TRUE
if Boolean(4294967296): True
if KBig: True
FALSE: 256 else else else 0
TRUE: else -1 4294967296 257 else
*)
