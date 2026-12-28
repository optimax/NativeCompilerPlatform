program CaseLabelsBeyondSelector;

{ Case labels beyond an integer selector's type, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: W1012 for Case Labels
  Beyond the Selector's Type"): W1012 for each, the label taken cut to the selector's type, and E2011 for a range whose low
  bound is above its high bound, cut or not. }

{$APPTYPE CONSOLE}

type
  TR = 1..10;

var
  B: Byte;
  S: ShortInt;
  W: Word;
  I: Integer;
  C: Cardinal;
  R: TR;
begin
  B := 5; S := 5; W := 5; I := 5; C := 5; R := 5;
  case B of
    300: Writeln('B300');
    -1: Writeln('B-1');
    1..2: Writeln('B1');
    250..260: Writeln('B250');
  end;
  case S of
    200: Writeln('S200');
    -129: Writeln('S-129');
    0..100: Writeln('S');
  end;
  case W of
    70000: Writeln('W');
    -5..5: Writeln('Wneg');
  end;
  case I of
    3000000000: Writeln('I');
    7..6: Writeln('I7');
  end;
  case C of
    -1: Writeln('C');
    5000000000: Writeln('C5G');
  end;
  case R of
    0: Writeln('R0');
    11: Writeln('R11');
    12..20: Writeln('R12');
    1..10: Writeln('R');
  end;
end.
