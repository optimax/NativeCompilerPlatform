program StatementAfterWordsErrorCount;

{ A value read as a statement after the words skipped after Write's arguments, their parenthesis missing, toward dcc64
  37.0's limit of 100 errors (TO-DO-PAS "Native Pascal: A Statement Word After a Bracket and What Else a System
  Routine's Extra Argument Leaves, as dcc64", its probes): the "',' or ')' expected" at the word, the E2066 at the name
  and the E2014 at the semicolon after it, both left out, one each, so that WriteLn(1 then J; in each of many routines
  ends at E2226 in the 34th. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double;

procedure P01; begin
  WriteLn(1 then J;
end;
procedure P02; begin
  WriteLn(1 then J;
end;
procedure P03; begin
  WriteLn(1 then J;
end;
procedure P04; begin
  WriteLn(1 then J;
end;
procedure P05; begin
  WriteLn(1 then J;
end;
procedure P06; begin
  WriteLn(1 then J;
end;
procedure P07; begin
  WriteLn(1 then J;
end;
procedure P08; begin
  WriteLn(1 then J;
end;
procedure P09; begin
  WriteLn(1 then J;
end;
procedure P10; begin
  WriteLn(1 then J;
end;
procedure P11; begin
  WriteLn(1 then J;
end;
procedure P12; begin
  WriteLn(1 then J;
end;
procedure P13; begin
  WriteLn(1 then J;
end;
procedure P14; begin
  WriteLn(1 then J;
end;
procedure P15; begin
  WriteLn(1 then J;
end;
procedure P16; begin
  WriteLn(1 then J;
end;
procedure P17; begin
  WriteLn(1 then J;
end;
procedure P18; begin
  WriteLn(1 then J;
end;
procedure P19; begin
  WriteLn(1 then J;
end;
procedure P20; begin
  WriteLn(1 then J;
end;
procedure P21; begin
  WriteLn(1 then J;
end;
procedure P22; begin
  WriteLn(1 then J;
end;
procedure P23; begin
  WriteLn(1 then J;
end;
procedure P24; begin
  WriteLn(1 then J;
end;
procedure P25; begin
  WriteLn(1 then J;
end;
procedure P26; begin
  WriteLn(1 then J;
end;
procedure P27; begin
  WriteLn(1 then J;
end;
procedure P28; begin
  WriteLn(1 then J;
end;
procedure P29; begin
  WriteLn(1 then J;
end;
procedure P30; begin
  WriteLn(1 then J;
end;
procedure P31; begin
  WriteLn(1 then J;
end;
procedure P32; begin
  WriteLn(1 then J;
end;
procedure P33; begin
  WriteLn(1 then J;
end;
procedure P34; begin
  WriteLn(1 then J;
end;
procedure P35; begin
  WriteLn(1 then J;
end;
procedure P36; begin
  WriteLn(1 then J;
end;

begin
end.
