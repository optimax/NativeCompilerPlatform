program VariantCaseLabels;

{ A case statement's selector that is a Variant or an OleVariant, taken as an Integer, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: A Variant Case Selector"; tests\PascalExecution's VariantCaseSelector): no E2001, and its labels Integer
  constants, a character, a Boolean, an enumeration's member, a string and a real E2010 'Integer' and their type, a label
  twice E2030, one beyond an Integer W1012. }

{$APPTYPE CONSOLE}

type
  TE = (e1, e2);

var
  V: Variant;
  OV: OleVariant;
begin
  case V of
    'a': ;
  end;
  case V of
    True: ;
  end;
  case V of
    e1: ;
  end;
  case V of
    'ab': ;
  end;
  case V of
    1.5: ;
  end;
  case V of
    1, 1: ;
  end;
  case V of
    5000000000: ;
  end;
  case OV of
    1: ;
    2..3: ;
  end;
  case V of
    -2147483648..2147483647: ;
  end;
end.
