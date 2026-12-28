program MoveArgumentsBeforeTooMany;

{$APPTYPE CONSOLE}

// Move given four arguments, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: What Section 16, Items 38 and 50 List
// After an Error, Further, as dcc64", its probes): its three arguments checked first (E2197 for a constant as its Dest,
// E2036 for one as its Source), then E2034 at the fourth, left out within 10 columns of their error. dcc64's lines.
// Written for these checks.

var
  J: Integer;
  B: array[0..3] of Byte;

procedure Q101; begin
  Move(B, 'x', 1, 2);
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  Move(B, 'x', 1,           2);
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  Move('x', B, 1, 2);
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  Move('x', B, 1,           2);
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  Move(B, B, 1, 2);
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  Move(B, 1, 1,           2);
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  Move(B,          'x', 1, 2);
end;
procedure Q702; begin
  J := 'b';
end;

begin
end.
