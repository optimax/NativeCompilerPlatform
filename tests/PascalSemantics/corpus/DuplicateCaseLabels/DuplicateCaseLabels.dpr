program DuplicateCaseLabels;

{ Duplicate case labels, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: E2030 for Duplicate Case Labels"): E2030 for
  a label holding a value an earlier label of its statement holds, a range's too, the labels cut to an integer selector's
  type first; the label is kept whole, and an earlier one it meets keeps only its values below it (after 1..10 and 3, 8 is
  no duplicate); a range whose low bound is above its high bound is E2011 and holds nothing. }

{$APPTYPE CONSOLE}

type
  TR = 1..10;
  TColor = (Red, Green, Blue);

var
  B: Byte;
  S: ShortInt;
  I: Integer;
  R: TR;
  C: Char;
  A: AnsiChar;
  E: TColor;
  L: Boolean;
begin
  B := 5; S := 5; I := 5; R := 5; C := 'a'; A := 'a'; E := Red; L := True;
  case I of
    1: Writeln('1');
    2: Writeln('2');
    1: Writeln('1b');
  end;
  case I of
    1..5: Writeln('1..5');
    3..7: Writeln('3..7');
    9, 10: Writeln('9');
    9: Writeln('9b');
  end;
  case I of
    1..10: Writeln('1..10');
    3: Writeln('3');
    8: Writeln('8');
    2: Writeln('2');
  end;
  case I of
    5: Writeln('5');
    1..10: Writeln('1..10');
    5: Writeln('5b');
  end;
  case S of
    -128..127: Writeln('S');
    -129: Writeln('S-129');
  end;
  case S of
    -128..127: Writeln('S');
    200: Writeln('S200');
    -129: Writeln('S-129');
  end;
  case R of
    5..20: Writeln('R');
    11: Writeln('R11');
  end;
  case R of
    0: Writeln('R0');
    256: Writeln('R256');
  end;
  case B of
    250..260: Writeln('B250');
    3: Writeln('B3');
    251: Writeln('B251');
  end;
  case C of
    'a': Writeln('a');
    'a': Writeln('a2');
  end;
  case A of
    'a'..'z': Writeln('a..z');
    'q': Writeln('q');
  end;
  case E of
    Red: Writeln('Red');
    Green, Red: Writeln('Green');
    Blue..Green: Writeln('Blue');
  end;
  case L of
    True: Writeln('True');
    False: Writeln('False');
    True: Writeln('True2');
  end;
end.
