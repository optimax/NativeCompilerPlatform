program IncludeOfNoSetStatements;

{$APPTYPE CONSOLE}

// Include of a value of no set before each kind of statement, as dcc64 37.0 reads on after its E2008: a call, an if,
// a while, a for, a repeat, a case, a try, an Exit, a with, a compound statement and a nested routine.

var
  J: Integer;
  S: string;
  SS: set of Byte;
  B: array[0..3] of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

procedure Q101; begin
  Include(J);
  WriteLn(Missing);
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  if J = 1 then Include(J);
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  Include(J);
  J := 'a';
  J := 'b';
  J := 'c';
end;
procedure Q302; begin
  J := 'd';
end;
procedure Q303; begin
  Exclude(S);
  J := 'e';
end;
procedure Q304; begin
  J := 'f';
end;
procedure Q401; begin
  Include(J);
  if J = 1 then J := 2;
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  Include(J);
  J := 'a';
  begin J := 'c'; end;
  J := 'd';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  Include(J);
  while J = 1 do J := 2;
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  Include(J);
  for J := 1 to 2 do ;
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;
procedure Q801; begin
  Include(J);
  repeat until True;
  J := 'a';
end;
procedure Q802; begin
  J := 'b';
end;
procedure Q901; begin
  Include(J);
  case J of 1: ; end;
  J := 'a';
end;
procedure Q902; begin
  J := 'b';
end;
procedure Q1001; begin
  Include(J);
  try finally end;
  J := 'a';
end;
procedure Q1002; begin
  J := 'b';
end;
procedure Q1101; begin
  begin
    Include(J);
    J := 'a';
  end;
  J := 'c';
end;
procedure Q1102; begin
  J := 'b';
end;
procedure Q1201; begin
  Include(J);
  Exit;
  J := 'a';
end;
procedure Q1202; begin
  J := 'b';
end;
procedure Q1301;
  procedure N; begin
    Include(J);
    J := 'a';
  end;
begin
  J := 'c';
end;
procedure Q1302; begin
  J := 'b';
end;
procedure Q1401; begin
  Include(J);
  with S do ;
  J := 'a';
end;
procedure Q1402; begin
  J := 'b';
end;

begin
end.
