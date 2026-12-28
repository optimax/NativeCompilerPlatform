program NameCheckedAtNameCounts;

{ A name after the comma before a System routine's argument beyond its last, where the call is in another call's
  arguments, in parentheses or in an index's brackets, toward dcc64 37.0's limit of 100 errors (TO-DO-PAS "Native Pascal:
  Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a Bracket, as dcc64",
  its probes): dcc64 closes each opener at the name and checks what holds the call as so closed, up to the statement, each
  error left out there and counted: Length's E2008 and the assignment's E2010 'Integer' and 'Length', Insert's second
  E2008 for a Source that is no text, Inc's E2064 once, StringOfChar's and F's E2250 without the E2035 of their first
  overload, E2010 'string' and 'Integer' of S := Abs(...) and S := A[...], WriteLn's E2054, Copy's E2008, FQ's E2010, and
  nothing beyond a parenthesis that is the assignment's value. One statement in each routine. Written for these checks;
  the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double; O: TObject; AStr: AnsiString;

function F(Ch: Char; Count: Integer): string; overload; begin Result := ''; end;
function F(Ch: AnsiChar; Count: Integer): AnsiString; overload; begin Result := ''; end;
procedure Q(X: string); begin end;
function FQ(X: string): Integer; begin Result := 0; end;
procedure P01; begin
  I := Length(Length(S, I));
end;
procedure P02; begin
  Insert(Length(S, I), S, 1);
end;
procedure P03; begin
  Inc(Length(S, I));
end;
procedure P04; begin
  S := StringOfChar(Length(S, I), 2);
end;
procedure P05; begin
  D := Length(Length(S, I));
end;
procedure P06; begin
  S := Abs(Length(S, I));
end;
procedure P07; begin
  S := A[Length(S, I)];
end;
procedure P08; begin
  WriteLn(Length(Length(S, I)));
end;
procedure P09; begin
  S := Copy(S, 1, Length(Length(S, I)));
end;
procedure P10; begin
  I := FQ(Length(S, I));
end;
procedure P11; begin
  Q(Abs(Length(S, I)));
end;
procedure P12; begin
  S := (Length(Length(S, I)));
end;
procedure P13; begin
  S := Abs((Length(S, I)));
end;
procedure P14; begin
  I := 1 + Length(Length(S, I));
end;
procedure P15; begin
  F(Length(S, I));
end;
procedure P16; begin
  Inc(Copy(S, 1, 2, I));
end;

begin
end.
