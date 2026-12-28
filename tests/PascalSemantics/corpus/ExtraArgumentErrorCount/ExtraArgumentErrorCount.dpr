program ExtraArgumentErrorCount;

{$APPTYPE CONSOLE}

// A System routine given an argument beyond its last, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native
// Pascal: What Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes): the argument's E2008
// one, the "')' expected" at the comma before the argument too many, which it leaves out, one and three more, so that
// Delete(S, 1, 'x', 2) in each of many routines ends at E2226 in the 21st. dcc64's lines. Written for these checks.

var
  S: string;

procedure P01; begin
  Delete(S, 1, 'x', 2);
end;
procedure P02; begin
  Delete(S, 1, 'x', 2);
end;
procedure P03; begin
  Delete(S, 1, 'x', 2);
end;
procedure P04; begin
  Delete(S, 1, 'x', 2);
end;
procedure P05; begin
  Delete(S, 1, 'x', 2);
end;
procedure P06; begin
  Delete(S, 1, 'x', 2);
end;
procedure P07; begin
  Delete(S, 1, 'x', 2);
end;
procedure P08; begin
  Delete(S, 1, 'x', 2);
end;
procedure P09; begin
  Delete(S, 1, 'x', 2);
end;
procedure P10; begin
  Delete(S, 1, 'x', 2);
end;
procedure P11; begin
  Delete(S, 1, 'x', 2);
end;
procedure P12; begin
  Delete(S, 1, 'x', 2);
end;
procedure P13; begin
  Delete(S, 1, 'x', 2);
end;
procedure P14; begin
  Delete(S, 1, 'x', 2);
end;
procedure P15; begin
  Delete(S, 1, 'x', 2);
end;
procedure P16; begin
  Delete(S, 1, 'x', 2);
end;
procedure P17; begin
  Delete(S, 1, 'x', 2);
end;
procedure P18; begin
  Delete(S, 1, 'x', 2);
end;
procedure P19; begin
  Delete(S, 1, 'x', 2);
end;
procedure P20; begin
  Delete(S, 1, 'x', 2);
end;
procedure P21; begin
  Delete(S, 1, 'x', 2);
end;
procedure P22; begin
  Delete(S, 1, 'x', 2);
end;
procedure P23; begin
  Delete(S, 1, 'x', 2);
end;
procedure P24; begin
  Delete(S, 1, 'x', 2);
end;

begin
end.
