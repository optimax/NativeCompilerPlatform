program CaseLabelTypecasts;

{$APPTYPE CONSOLE}

{ Typecasts beyond their types' ranges as case labels, as dcc64 37.0 reports them (TO-DO-PAS "Native Pascal: W1018 for
  Boolean(5) as a Case Label", its probes): a typecast to Boolean of 0 to 4294967295 keeps its value, W1018 above 1
  (Boolean(5), Boolean(256), Boolean(2147483648), Boolean('a')), and of a negative value or an 8-byte integer is False or
  True as it is zero or not (Boolean(-1), Boolean(Int64(5)), Boolean(4294967296) True, each a duplicate of True), a
  constant declared so too; a range's bounds so (Boolean(5)..True E2011). A label of a subrange type within the
  selector's bounds is W1018 without W1012 (TSmall(50), TTiny(50) of a TSmall) or E1012 (TVowels('5') of an 'a'..'z',
  TSub2(White) of a Red..Blue), one of a wider type W1012 first (TWide(50), Byte(50)). }

type
  TSmall = 1..10;
  TTiny = 2..5;
  TWide = 0..10;
  TBig = 1000..2000;
  TLetters = 'a'..'z';
  TVowels = 'a'..'e';
  TColor = (Red, Green, Blue, White);
  TSub = Red..Blue;
  TSub2 = Green..Blue;

const
  KB = Boolean(5);
  KN = Boolean(-1);

var
  B: Boolean;
  BB: ByteBool;
  Sm: TSmall;
  Bg: TBig;
  L: TLetters;
  S: TSub;
begin
  case B of
    Boolean(5): WriteLn('five');
  end;
  case B of
    Boolean(2): ;
    Boolean(-1): ;
    Boolean(255): ;
    Boolean(256): ;
  end;
  case B of
    Boolean(0): ;
    Boolean(256): ;
  end;
  case B of
    Boolean(2147483648): ;
    Boolean(4294967295): ;
    Boolean('a'): ;
  end;
  case B of
    Boolean(-256): ;
    True: ;
  end;
  case B of
    Boolean(4294967296): ;
    True: ;
  end;
  case B of
    Boolean(Int64(5)): ;
    True: ;
  end;
  case B of
    Boolean(Int64(0)): ;
    False: ;
  end;
  case B of
    Boolean(Byte(-1)): ;
    Boolean(Cardinal(-1)): ;
  end;
  case B of
    KB: ;
  end;
  case B of
    KN: ;
    True: ;
  end;
  case B of
    Boolean(5), Boolean(5): ;
  end;
  case B of
    False..Boolean(5): ;
  end;
  case B of
    Boolean(5)..True: ;
  end;
  case B of
    True: ;
    Boolean(1): ;
  end;
  case BB of
    ByteBool(5): ;
  end;
  case Sm of
    TSmall(50): ;
    50: ;
  end;
  case Sm of
    TSmall(300): ;
    44: ;
  end;
  case Sm of
    TTiny(50): ;
  end;
  case Sm of
    TWide(50): ;
  end;
  case Sm of
    Byte(50): ;
  end;
  case Sm of
    TSmall(0)..TSmall(20): ;
  end;
  case Sm of
    TSmall(20)..TSmall(0): ;
  end;
  case Bg of
    TBig(70000): ;
  end;
  case L of
    TVowels('5'): ;
  end;
  case S of
    TSub2(White): ;
  end;
end.
