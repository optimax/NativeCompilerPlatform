program ListElementRange;

{ An integer constant beyond the element type of the dynamic array a bracketed list is given to, warned of as dcc64 37.0
  warns of it (TO-DO-PAS "Native Pascal: W1012 for a Constant Out of a Byte Array's Range in a Bracketed List", its
  probes): W1012 for each such element, of an array of Byte, ShortInt, Word, Integer and Cardinal, in an assignment's
  list, an argument's, a constant's name, a join's, a nested list's, Concat's and Insert's; twice for each of an integer
  subrange's; E1012 for an enumeration's or a character's subrange. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TBytes2 = array of Byte;
  TShorts = array of ShortInt;
  TWords = array of Word;
  TInts = array of Integer;
  TCards = array of Cardinal;
  TM = array of TBytes2;
  TSub = 1..10;
  TSubs = array of TSub;
  TColor = (cRed, cGreen, cBlue);
  TRG = cRed..cGreen;
  TRGs = array of TRG;
  TCh = 'a'..'f';
  TChs = array of TCh;

const
  K = 300;

var
  Y: TBytes2;
  SH: TShorts;
  W: TWords;
  A: TInts;
  C: TCards;
  M: TM;
  SU: TSubs;
  RG: TRGs;
  CH: TChs;

procedure Take(const P: TBytes2);
begin
end;

begin
  Y := [300];
  Y := [1, 256, -1];
  Y := [255, 0];
  Take([300]);
  Y := [K];
  Y := [300] + [2];
  Y := Y + [400];
  M := [[300]];
  SH := [200];
  W := [70000];
  A := [5000000000];
  C := [-1];
  SU := [20];
  SU := [20, 30];
  SU := [5, 0];
  Y := Concat([300], [1]);
  Insert([300], Y, 0);
  RG := [cBlue];
  CH := ['z'];
end.
