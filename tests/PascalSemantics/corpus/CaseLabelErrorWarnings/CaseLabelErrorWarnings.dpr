program CaseLabelErrorWarnings;

{ A case label outside its selector's range, and one in error, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal:
  W1018 After a Case Label's E2010"): an integer label beyond an integer subrange is W1012 and, cut, W1018 (before any
  error, both bounds of a range); a label in error (E2010, E2003, E2026) is taken as 0, W1018 where 0 is outside the
  selector's range, a range's low bound and, where it is not above it, its high bound, and no E2011; it is held among
  the statement's labels, and checked against those before it (E2030) where 0 is outside the range. Variant parts'
  labels are E2010 alone. Each on dcc64's line. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSub = Red..Green;
  TG = Green..Blue;
  TSmall = 1..10;
  TBig = 100..200;
  TZ = 0..10;
  TN = -5..5;
  TLow = 'a'..'z';
  TCZ = #0..'z';

procedure Beyond;
var
  S: TSmall;
  T: TBig;
begin
  case S of
    0: ;
  end;
  case S of
    12..20: ;
  end;
  case S of
    0..5: ;
  end;
  case T of
    300: ;
  end;
  case T of
    -5..50: ;
  end;
  case S of
    300: ;
  end;
end;

type
  TR1 = record
    case T: TSmall of
      'a': (X: Integer);
  end;
  TR2 = record
    case TLow of
      1: (Y: Integer);
  end;

var
  S: TSmall;
  T: TBig;
  Z: TZ;
  N: TN;
  L: TLow;
  CZ: TCZ;
  E: TColor;
  ES: TSub;
  G: TG;
  BO: Boolean;
  I: Integer;
  C: Char;
  B8: Byte;
  V: Integer;
  R1: TR1;
  R2: TR2;

begin
  Beyond;
  case S of
    'a': ;
  end;
  case S of
    Red: ;
  end;
  case S of
    True: ;
  end;
  case S of
    1.5: ;
  end;
  case S of
    'a'..'c': ;
  end;
  case L of
    1: ;
  end;
  case L of
    Red: ;
  end;
  case L of
    100..101: ;
  end;
  case T of
    'a': ;
  end;
  case T of
    Green: ;
  end;
  case G of
    1: ;
  end;
  case Z of
    'a': ;
  end;
  case N of
    'a': ;
  end;
  case CZ of
    1: ;
  end;
  case Z of
    'a'..'b': ;
  end;
  case I of
    'a': ;
  end;
  case B8 of
    'a': ;
  end;
  case C of
    1: ;
  end;
  case E of
    1: ;
  end;
  case ES of
    1: ;
  end;
  case BO of
    2: ;
  end;
  case S of
    Missing: ;
  end;
  case S of
    V: ;
  end;
  case S of 'a': ; end;
  case L of 1: ; 'A': ; end;
  case S of
    5..'a': ;
  end;
  case S of
    'a'..5: ;
    3: ;
  end;
  case S of
    20..'a': ;
  end;
  case I of
    'a'..-5: ;
  end;
  case G of
    Missing..Red: ;
  end;
  case S of
    'a', 'b': ;
  end;
  case S of
    'a': ;
    0: ;
  end;
  case S of
    'a': ;
    Red: ;
  end;
  case S of
    1.5: ;
    'a': ;
  end;
  case S of
    'a'..'c': ;
    'd': ;
  end;
  case S of
    1..5: ;
    'a': ;
  end;
  case S of
    0: ;
    'a'..5: ;
  end;
  case L of
    1: ;
    #0: ;
  end;
  case G of
    1: ;
    2: ;
  end;
  case G of
    Green: ;
    1..Blue: ;
  end;
  case S of
    0: ;
    Missing: ;
  end;
  case I of
    'a': ;
    'b': ;
  end;
  case I of
    'a': ;
    0: ;
  end;
  case I of
    'a'..5: ;
    3: ;
  end;
  case I of
    -5..5: ;
    'a': ;
  end;
  case I of
    'a': ;
    'b'..'c': ;
    0: ;
  end;
  case E of
    1: ;
    2: ;
  end;
  case E of
    1: ;
    Red: ;
  end;
  case Z of
    'a': ;
    'b': ;
  end;
  case N of
    0: ;
    'a'..5: ;
  end;
  case N of
    -3..-1: ;
    -2..'a': ;
  end;
  case CZ of
    1: ;
    #0: ;
  end;
end.
