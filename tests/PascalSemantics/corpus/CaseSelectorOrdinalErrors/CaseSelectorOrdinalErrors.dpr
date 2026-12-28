program CaseSelectorOrdinalErrors;

{ A case statement's string selector with a label that is an ordinal constant, a number, an enumeration's member, a
  Boolean or a constant of such a type, is E2001 at the selector, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A
  Case Statement With a String Selector"); its labels are then checked as an Integer selector's are, as after the E2001
  of any selector that is no ordinal value (a real, a PChar, a record, a pointer, an object, a character array, a
  procedure's call): a character, a string, an enumeration's member, a Boolean or a real E2010 'Integer' and its type, a
  number beyond an Integer W1012, a duplicate E2030, a variable E2026. A string selector whose labels are all strings and
  characters is Native Pascal's case over strings, which dcc64 refuses. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TE = (ea, eb);
  TRec = record X: Integer; end;

const
  KS = 'abc';
  KI = 7;

var
  S: string;
  SS: ShortString;
  AS1: AnsiString;
  WS: WideString;
  PC: PChar;
  D: Double;
  R: TRec;
  O: TObject;
  P: Pointer;
  CA: array[0..1] of Char;
  I: Integer;

procedure Proc;
begin
end;

begin
  case S of
    1: WriteLn('one');
  end;
  case SS of
    1: ;
  end;
  case AS1 of
    1: ;
  end;
  case WS of
    1: ;
  end;
  case S + 'x' of
    1: ;
  end;
  case S of
    1..5: ;
    'a'..'z': ;
    I: ;
  end;
  case S of
    5000000000: ;
  end;
  case S of
    -5: ;
    ea: ;
    True: ;
    1.5: ;
  end;
  case S of
    1, 1: ;
  end;
  case S of
    KI: ;
  end;
  case S of
    KS: ;
    -1: ;
  end;
  case S of
    1: ;
    'a': ;
  else
    I := 'x';
  end;
  case PC of
    1: ;
  end;
  case D of
    'a': ;
  end;
  case R of
    5000000000: ;
  end;
  case O of
    1: ;
  end;
  case P of
    ea: ;
  end;
  case CA of
    1: ;
  end;
  case Proc of
    'a': ;
  end;
  case D of
    1, 1: ;
  end;
  case S[1] of
    'a': ;
  end;
end.
