program GuidConstantValueErrors;

{ A TGUID's typed constant or initialized variable given a constant that is no GUID's text, as dcc64 37.0 reports it
  (TO-DO-PAS "Native Pascal: The Diagnostics dcc64 Gives Around a Generic Instance's SizeOf, absolute and Hint
  Directives, as dcc64"): E2010 naming the value's type and 'AnsiString' for an integer, a real, a Boolean and nil;
  E2204 for a character, as for a string that is no GUID in braces. }

{$APPTYPE CONSOLE}

const
  G1: TGUID = 5;
  G2: TGUID = 2.5;
  G3: TGUID = True;
  G4: TGUID = '{11111111-2222-3333-4444-555555555555}';
  G5: TGUID = 'x';
  G6: TGUID = nil;
  G7: TGUID = 'nope';

var
  V1: TGUID = 7;

begin
  Writeln(G4.D1, ' ', V1.D1);
end.
