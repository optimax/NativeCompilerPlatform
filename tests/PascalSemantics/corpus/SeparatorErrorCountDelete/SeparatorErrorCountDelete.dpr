program SeparatorErrorCountDelete;

{$APPTYPE CONSOLE}

// Delete(1; before a block's end, after 97 errors, as dcc64 37.0 counts its errors toward its limit (TO-DO-PAS "Native
// Pascal: A Statement After a Call Ended at a Semicolon, and Item 38's Older Cases, as dcc64", its probes): the
// semicolon a comma, two errors; the argument missing after it one, and three more for each still missing, after the
// syntax error there; E2035 at the end three for each argument missing; E2226 where the count passes 100. dcc64's
// lines. Written for these checks.

var
  J: Integer;
  S: string;
  B: array[0..3] of Byte;

procedure Q0; begin
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
  J := 'x';
end;
procedure Q1; begin
  Delete(1;
end;
procedure Q2; begin
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
  J := 'y';
end;

begin
end.
