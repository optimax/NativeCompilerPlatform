program ShortStringLengths;

{$APPTYPE CONSOLE}

{ A short string type's length and a type starting with a real constant, as dcc64 37.0 reports them (TO-DO-PAS "Native
  Pascal: TypeErrors' Diagnostics as dcc64 37.0 Gives Them", its probes), each on dcc64's line: an integer constant from
  0 to 255 taken, one beyond E2056, a constant of another type E2013; a real constant starting a type "Type expected
  but real constant found", one in an enumeration's parentheses "Identifier expected but real constant found". }

const
  KR = 2.5;
  K300 = 300;
  KS = 'abc';

type
  T1 = string[300];
  T2 = string[256];
  T3 = string[0];
  T4 = string[-1];
  T5 = string[K300];
  T6 = string[1.5];
  T7 = string[KR];
  T8 = string['a'];
  T9 = string[KS];
  T10 = string[255];
  T11 = string[100000];
  T12 = 1.5..2;
  T14 = 1.5..2.5;
  T15 = 1..'z';
  T13 = (1.5)..2;

var
  S: string[1.5];
  L: string[1000];
begin
end.
