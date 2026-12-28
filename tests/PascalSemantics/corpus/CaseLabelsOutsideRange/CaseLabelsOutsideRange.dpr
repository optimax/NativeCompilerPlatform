program CaseLabelsOutsideRange;

{ Case labels outside the range of a selector of an enumeration, a Boolean or a subrange of one or of a character type, as
  dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: W1018 for an Enumeration's Case Label Outside Its Selector's Range"):
  W1018 for each such label, a range's low bound and, where it is not above it, its high bound; before it E1012 for a
  constant of another type beyond a subrange's bounds; E2011 for a range whose low bound is above its high bound, but not
  after its high bound's E1012. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSub = Red..Green;
  THigh = Green..Blue;
  TL = 'a'..'z';
  TE = (A = 1, B = 5);

var
  E: TColor;
  S: TSub;
  H: THigh;
  L: TL;
  X: TE;
begin
  E := Red; S := Red; H := Green; L := 'a'; X := A;
  case E of
    TColor(5): Writeln('5');
    TColor(3)..TColor(5): Writeln('3..5');
    Blue..TColor(7): Writeln('Blue..7');
    TColor(9)..TColor(8): Writeln('9..8');
    TColor(300): Writeln('300');
    TColor(44): Writeln('44');
    Low(TColor)..High(TColor): Writeln('Red..Blue');
  end;
  case S of
    Blue: Writeln('Blue');
    Green..Blue: Writeln('Green..Blue');
    TColor(5): Writeln('5');
    TSub(7): Writeln('7');
    TSub(9)..Red: Writeln('9..Red');
  end;
  case S of
    Blue..Red: Writeln('Blue..Red');
  end;
  case S of
    TColor(6)..TColor(4): Writeln('6..4');
  end;
  case H of
    Red: Writeln('Red');
    Red..Green: Writeln('Red..Green');
  end;
  case L of
    'A': Writeln('A');
    '0'..'9': Writeln('0..9');
    TL('Z'): Writeln('Z');
    #300: Writeln('300');
  end;
  case X of
    TE(3): Writeln('3');
    TE(7): Writeln('7');
    TE(0): Writeln('0');
  end;
end.
