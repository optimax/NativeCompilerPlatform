program OrdinaryCallEndedAtWord;

{$APPTYPE CONSOLE}

// A call's arguments that end at a word that ends no statement (then, do, of, to, until) or at a ], their parenthesis
// missing, of a routine other than Write, WriteLn, Read and ReadLn, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: What
// Section 16, Items 38 and 50 List After an Error, Further, as dcc64", its probes): "')' expected" there; in a System
// routine's call (Abs, Ord, Length, WriteLn) the word skipped and the statement after it read (CallEndedAtWord), a System
// function's call as a statement without E2014 (Abs(1;); else the statement ends at the word, the routine's statements
// after it skipped, an until ending a repeat. dcc64's lines. Written for these checks.

var
  J: Integer;
  S: string;
  B: Boolean;

procedure Take1(A: Integer); begin end;
function One(A: Integer): Integer; begin Result := 0; end;

procedure Q101; begin
  J := Abs(1 then J := 'x';
  J := 'a';
end;
procedure Q102; begin
  J := 'b';
end;
procedure Q201; begin
  Abs(1 then J := 'x';
  J := 'a';
end;
procedure Q202; begin
  J := 'b';
end;
procedure Q301; begin
  Take1(1 then J := 'x';
  J := 'a';
end;
procedure Q302; begin
  J := 'b';
end;
procedure Q401; begin
  if B then J := Abs(1 then J := 'x';
  J := 'a';
end;
procedure Q402; begin
  J := 'b';
end;
procedure Q501; begin
  J := Ord(1 then J := 'x';
  J := 'a';
end;
procedure Q502; begin
  J := 'b';
end;
procedure Q601; begin
  J := Abs(1 do J := 'x';
  J := 'a';
end;
procedure Q602; begin
  J := 'b';
end;
procedure Q701; begin
  J := Abs(1 ] J := 'x';
  J := 'a';
end;
procedure Q702; begin
  J := 'b';
end;
procedure Q801; begin
  J := Length(S then J := 'x';
  J := 'a';
end;
procedure Q802; begin
  J := 'b';
end;
procedure Q901; begin
  J := One(1 then J := 'x';
  J := 'a';
end;
procedure Q902; begin
  J := 'b';
end;
procedure R101; begin
  Take1(1 do J := 'x';
  J := 'a';
end;
procedure R102; begin
  J := 'b';
end;
procedure R201; begin
  Take1(1 ] J := 'x';
  J := 'a';
end;
procedure R202; begin
  J := 'b';
end;
procedure R301; begin
  if B then Take1(1 then J := 'x';
  J := 'a';
end;
procedure R302; begin
  J := 'b';
end;
procedure R401; begin
  repeat Take1(1 until B;
  J := 'a';
end;
procedure R402; begin
  J := 'b';
end;
procedure R501; begin
  Take1(One(1 then J := 'x';
  J := 'a';
end;
procedure R502; begin
  J := 'b';
end;
procedure R601; begin
  WriteLn(One(1 then J := 'x';
  J := 'a';
end;
procedure R602; begin
  J := 'b';
end;
procedure R701; begin
  Take1(1 of J := 'x';
  J := 'a';
end;
procedure R702; begin
  J := 'b';
end;
procedure R801; begin
  J := One(1 until J := 'x';
  J := 'a';
end;
procedure R802; begin
  J := 'b';
end;
procedure R901; begin
  Abs(1;
  J := 'a';
end;
procedure R902; begin
  J := 'b';
end;
procedure T101; begin
  Abs(1            ;
  J := 'a';
end;
procedure T102; begin
  J := 'b';
end;
procedure T201; begin
  Abs(1            then J := 'x';
  J := 'a';
end;
procedure T202; begin
  J := 'b';
end;

begin
end.
