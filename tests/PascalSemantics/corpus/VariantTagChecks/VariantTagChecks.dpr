program VariantTagChecks;

{ A variant part's labels checked as dcc64 37.0 checks them (TO-DO-PAS "Native Pascal: A Variant Part's Tags Checked as
  dcc64"): E2027 for a value an earlier label of its variant part holds, in one label's list too, a nested variant part's
  labels apart from its enclosing one's; an integer label beyond an integer tag type's bounds W1012, its value cut to the
  type's size (signed for a 4-byte type), E1012 where the cut value is outside the type's bounds, which dcc64 leaves out
  where the label is a duplicate; a label of an enumeration or a character type beyond the tag type's bounds E1012, a
  WideChar above #$FF for an AnsiChar narrowed with W1061; a label of another type E2010, one that is no constant E2026. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TRG = Red..Green;
  TSmall = 1..5;
  TLetters = 'a'..'f';

  RIntegers = record
    case Integer of
      1: (A: Integer);
      1: (B: Byte);
  end;

  RList = record
    case Integer of
      1, 2, 1: (A: Integer);
  end;

  RLists = record
    case Integer of
      1, 2: (A: Integer);
      3, 2: (B: Byte);
  end;

  RColors = record
    case TColor of
      Red: (A: Integer);
      Red: (B: Byte);
  end;

  RBooleans = record
    case Boolean of
      True: (A: Integer);
      False: (B: Byte);
      True: (C: Word);
  end;

  RChars = record
    case Tag: Char of
      'a': (A: Integer);
      'a': (B: Byte);
  end;

  RNested = record
    case Integer of
      1: (A: Integer;
          case Byte of
            1: (C: Byte);
            1: (D: Byte));
      1: (B: Byte);
  end;

  RByte = record
    case Byte of
      300: (A: Integer);
      44: (B: Byte);
  end;

  RByteAfter = record
    case Tag: Byte of
      44: (A: Integer);
      300: (B: Byte);
  end;

  RShortInt = record
    case ShortInt of
      200: (A: Integer);
      -56: (B: Byte);
  end;

  RSmall = record
    case TSmall of
      7: (A: Integer);
      0: (B: Byte);
      258: (C: Byte);
      256: (D: Byte);
  end;

  RCardinal = record
    case Cardinal of
      -1: (A: Integer);
      4294967295: (B: Byte);
      3000000000: (C: Byte);
      5000000000: (D: Byte);
  end;

  RUInt64 = record
    case UInt64 of
      -5: (A: Integer);
  end;

  REnumBeyond = record
    case TColor of
      TColor(5): (A: Integer);
      TColor(5): (B: Byte);
  end;

  RSubrangeBeyond = record
    case TRG of
      Blue: (A: Integer);
      Red: (B: Byte);
  end;

  RLettersBeyond = record
    case TLetters of
      'z': (A: Integer);
      'a': (B: Byte);
  end;

  RIncompatible = record
    case Char of
      1: (A: Integer);
  end;

  RAnsi = record
    case AnsiChar of
      #300: (A: Integer);
      'I': (B: Byte);
  end;

var
  V: Integer;

type
  RVariable = record
    case Integer of
      V: (A: Integer);
  end;

begin
  V := 0;
  Writeln(SizeOf(RIntegers), SizeOf(RList), SizeOf(RLists), SizeOf(RColors), SizeOf(RBooleans), SizeOf(RChars), SizeOf(RNested));
  Writeln(SizeOf(RByte), SizeOf(RByteAfter), SizeOf(RShortInt), SizeOf(RSmall), SizeOf(RCardinal), SizeOf(RUInt64));
  Writeln(SizeOf(REnumBeyond), SizeOf(RSubrangeBeyond), SizeOf(RLettersBeyond), SizeOf(RIncompatible), SizeOf(RAnsi), SizeOf(RVariable));
end.
