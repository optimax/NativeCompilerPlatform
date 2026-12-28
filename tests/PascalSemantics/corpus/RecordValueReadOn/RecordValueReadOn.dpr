program RecordValueReadOn;

{ A record's typed constant or initialized variable whose value does not start with a parenthesis, and a variable's hint
  directives before its =, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Record's Value Without Its Parenthesis
  and a Hint Directive Before a Variable's =, Read as dcc64"): "'(' expected" at the value's first token; a name there
  starts the section's next declaration (K1's N a constant again, E2004, its value J1 = 1 after the semicolon, J1
  undeclared; V1's Fresh1 and W1 variables of Integer, Fresh3 and W3 two initialized, E2196; Fresh5 then W5 "',' or ':'
  expected"); another token is skipped, the declaration's semicolon wanted after it ("';' expected but identifier" on
  the next line, nothing within 10 columns); K3's semicolon without its = is its value's too. A TGUID's string is taken.
  Hints before a variable's = are taken, with those after its value, a record's too, and its value missing there is
  "Expression expected". Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TP = record A, B: Integer; end;

const
  N = 5;

const
  K1: TP = N;
  J1 = 1;

const
  K2: TP = ;
  J2: Integer = 2;

const
  K3: TP;
  J3: Integer = 3;

const
  K4: TP = 'x';
  J4: Integer = 4;

const
  K5: TP = -1;
  J5: Integer = 5;

const
  K6: TP = (A: 1; B: 2);
  G: TGUID = '{00000000-0000-0000-C000-000000000046}';

var
  V1: TP = Fresh1;
  W1: Integer;

var
  V2: TP = ;
  W2: Integer;

var
  V3: TP = Fresh3;
  W3: Integer = 1;
  X3, Y3: Integer;

var
  V4: TP = [1];
  W4: Integer;

var
  V5: TP = Fresh5
  W5: Integer;

var
  V6: TP platform = Fresh6;
  W6: Integer;

var
  H1: Integer platform = 1;
  H2: Integer platform = 2 deprecated;
  H3: Integer deprecated 'old' = 3;
  H4: TP library experimental = (A: 4; B: 5);
  H5: Integer platform = ;
  H6: Integer;

begin
  WriteLn(J2, J3, J4, J5, K6.A, W1, W2, W4, W5, W6, H6);
  WriteLn(H1);
  WriteLn(H2);
  WriteLn(H3);
  WriteLn(SizeOf(H4));
end.
