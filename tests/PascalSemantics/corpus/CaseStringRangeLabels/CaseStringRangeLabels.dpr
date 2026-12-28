program CaseStringRangeLabels;

{ A case label that is a range of strings or characters, which is no label of Native Pascal's case over strings (the
  Language Reference's section 13, item 6), and a string label of an ordinal selector, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: A case Label That Is a Range of Strings Refused, as dcc64"): a string selector's case
  statement with a range among its labels is E2001 at the selector, its labels then checked as an Integer selector's
  (E2010 'Integer' and 'string' or 'Char', one for a range, two for a range of parenthesized bounds), whatever the
  string type; a Char selector's, or a Char subrange's, string label or range with a string bound is E2010 'Char' and
  'string' (one for a range), the label taken as 0 (W1018 outside a subrange, E2030 beside #0). }

{$APPTYPE CONSOLE}

const
  KLow = 'apple';
  KHigh = 'grape';

type
  TLower = 'a'..'z';

var
  S: string;
  A: AnsiString;
  H: ShortString;
  W: WideString;
  C: Char;
  L: TLower;

begin
  case S of
    'apple'..'grape': Writeln('range');
    'kiwi': Writeln('kiwi');
  end;
  case S of
    'a'..'c': Writeln('characters');
  end;
  case S of
    'apple'..'grape', 'kiwi': Writeln('range and one');
  end;
  case S of
    'kiwi': Writeln('kiwi');
    KLow..KHigh: Writeln('named range');
  else
    Writeln('else');
  end;
  case S of
    ('apple')..('grape'): Writeln('parenthesized');
  end;
  case A of
    'apple'..'grape': Writeln('AnsiString');
  end;
  case H of
    'apple'..'grape': Writeln('ShortString');
  end;
  case W of
    'apple'..'grape': Writeln('WideString');
  end;
  case C of
    'apple'..'grape': Writeln('Char');
  end;
  case C of
    'a'..'grape': Writeln('Char high');
  end;
  case C of
    'apple'..'z': Writeln('Char low');
  end;
  case C of
    KLow..KHigh: Writeln('Char named');
  end;
  case C of
    'apple': Writeln('apple');
    'grape': Writeln('grape');
    #0: Writeln('zero');
  end;
  case L of
    'apple': Writeln('subrange');
  end;
end.
