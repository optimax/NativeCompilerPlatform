program IncludeOfNoSet;

{$APPTYPE CONSOLE}

// Include and Exclude of a value of no set, as dcc64 37.0 reads them: E2008, then the routine's statements after it
// passed over to its end, or to a statement that stops dcc64's skipping, as its probes find (begin, if, while, a
// nested routine's end).

var
  J: Integer;
  S: string;
  B: array[0..3] of Byte;
  SS: set of Byte;
  E: Extended;
  A: array of Integer;
  C: Char;

procedure Q101; begin
  Include(J);
  J := 'a';
  J := 'b';
  J := 'c';
  if J = 'd' then J := 1;
end;
procedure Q102; begin
  Include(J, 1);
  J := 'e';
end;
procedure Q103; begin
  Include(SS);
  J := 'f';
end;
procedure Q104; begin
  Include(S);
  J := 'g';
  J := 'h';
end;
procedure Q105; begin
  Include(J)
  ;
  J := 'i';
end;
procedure Q106; begin
  Include(SS, 'x');
  J := 'j';
end;
procedure Q107; begin
  J := 1; Include(J);
  J := 'k';
end;
procedure Q201; begin
  Include(J);
  WriteLn(J, 'a');
  J := 'b';
end;
procedure Q202; begin
  J := 'c';
end;
procedure Q203; begin
  Include(J);
  begin J := 'd'; end;
  J := 'e';
end;
procedure Q204; begin
  J := 'f';
end;
procedure Q205; begin
  Include(J);
  while J = 'g' do J := 1;
  J := 'h';
end;
procedure Q206; begin
  J := 'i';
end;
procedure Q207; begin
  Include(J);
  J := Missing;
  Gone;
end;
procedure Q208; begin
  J := 'j';
end;
procedure Q301; begin
  Include(J);
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  Include(J);
  if J = 1 then J := 2;
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  Include(J);
  begin end;
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  Include(J);
  J := 'a'
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  Include(J)
end;
procedure Q702; begin
  J := 'b';
end;

begin
end.
