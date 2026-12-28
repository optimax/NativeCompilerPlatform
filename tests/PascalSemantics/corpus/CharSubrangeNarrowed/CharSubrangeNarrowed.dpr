program CharSubrangeNarrowed;

{$APPTYPE CONSOLE}

{ A type declaration's subrange of characters from #128 to #255 up to one above #255, a set's in one too, as dcc64 37.0
  takes it (TO-DO-PAS "Native Pascal: A Set Type of a Char Subrange From #128 Beyond #255", its probes), each on dcc64's
  line: AnsiChar's, the high bound narrowed to AnsiChar, W1061 where it lost information, E2011 where it then falls below
  the low one; from below #128, or from above #255, a set of Char (W1050); a variable's set of such a subrange E2028. }

type
  TS1 = set of #128..#300;
  TS2 = set of #100..#300;
  TS3 = set of #128..#255;
  TS4 = set of #300..#400;
  TS5 = set of #0..#256;
  TS6 = set of #200..#$FFFF;
  TS7 = set of 'a'..#300;
  TS8 = set of #255..#256;
  TS9 = set of #128..#$20AC;
  TR1 = #128..#300;
  TR2 = #100..#300;
  TR3 = #$80..#$1234;

var
  S: set of #128..#300;
begin
end.
