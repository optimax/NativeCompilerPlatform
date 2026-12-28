program SubrangeBoundsAsDcc;

{$APPTYPE CONSOLE}

{ Subrange types as dcc64 37.0 reads and checks them (TO-DO-PAS "Native Pascal: E2011 for a Subrange Beyond Int64, and
  an Anonymous Enumeration's Subrange Named 'Enumeration'", its probes), each on dcc64's line: integer bounds held in 64
  bits, one above High(Int64) its bits as an Int64's, so that a high one beyond it is E2011 after a low one within it,
  W1012 first where it is above 9223372036854775808, and two beyond it are taken; a subrange of an anonymous
  enumeration named 'Enumeration' in E2010 and E2014; a typecast starting a subrange read as the type's name, E2029
  "';' expected but '(' found" at its '(', the next identifier the next declaration's name and a '(' after it an
  enumeration's, in a type section, a set's, a variable's and a field's. }

const
  KU = 18446744073709551615;
  KH = 9223372036854775808;

type
  TBig = 9223372036854775807..9223372036854775808;
  TBig2 = 9223372036854775808..9223372036854775809;
  TBig3 = 0..18446744073709551615;
  TBig4 = 18446744073709551615..18446744073709551615;
  TBig5 = -9223372036854775808..0;
  TU64 = High(UInt64) - 1..High(UInt64);
  TOk = 9223372036854775806..9223372036854775807;
  TBig6 = 0..KH;
  TBig7 = -5..KU;
  TBig8 = 5000000000..KU;
  TBig9 = 0..$8000000000000000;
  TBig10 = 0..9223372036854775809;
  TBig11 = Low(Int64)..High(UInt64);
  TBig12 = 9223372036854775808..18446744073709551615;
  TAnon = (aA, aB, aC);
  TES = aA..aB;
  TAC = AnsiChar(#65)..AnsiChar(#90);
  TB1 = Byte(1)..Byte(5);
  TC2 = Char(65)..'z';
  TS = set of Char(65)..Char(70);
  TE = TAnon(1)..TAnon(2);
  TQ = System.Byte(1)..5;
  TP = Integer(1) + 1..5;
  TR = record
    F: AnsiChar(#65)..AnsiChar(#90);
    G: Integer;
  end;
  TAfter = Integer;

var
  E: (eA, eB, eC);
  ES: eA..eB;
  EV: eB..eC;
  I: Integer;
  B: TBig;
  V: Byte(1)..5;
  W: AnsiChar(#65)..AnsiChar(#90);
  X: TAfter;
begin
  ES := 5;
  ES := I;
  ES := 'a';
  EV := ES + 1;
  I := ES;
  ES := aA;
  ES;
end.
