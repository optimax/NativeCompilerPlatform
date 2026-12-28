program ConditionAtNameCounts;

{ A name after the comma before a System routine's argument beyond its last in an if's condition, toward dcc64 37.0's
  limit of 100 errors (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or
  a Statement Word Follows a Bracket, as dcc64", its probes): read as Copy's next argument, Copy's E2008 and E2035 at it
  and one more there for the comma, "'THEN' expected" at the comma or the parenthesis after Copy's; else the condition
  closed at the name and checked, E2012 where it is no Boolean (Pos's, Abs's, an index's, FQ's after its E2010, Length's
  of its refused call, Length's own), none for a Boolean (Odd's) nor in parentheses, nor the then wanted after Odd(I,
  True); each left out and counted. A while's condition so in WhileConditionAtNameCounts. One statement in each routine,
  its then the routine's last word. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double; O: TObject; AStr: AnsiString;

function F(Ch: Char; Count: Integer): string; overload; begin Result := ''; end;
function F(Ch: AnsiChar; Count: Integer): AnsiString; overload; begin Result := ''; end;
procedure Q(X: string); begin end;
function FQ(X: string): Integer; begin Result := 0; end;
procedure P01; begin
  if Copy(Length(S, I), 2) = '' then
end;
procedure P02; begin
  if Copy(Length(S, I)) = '' then
end;
procedure P03; begin
  if Copy(S, Length(S, I), 2) = '' then
end;
procedure P04; begin
  if Pos(Length(S, I), S) = 0 then
end;
procedure P05; begin
  if Abs(Length(S, I)) = 0 then
end;
procedure P06; begin
  if A[Length(S, I)] = 0 then
end;
procedure P07; begin
  if FQ(Length(S, I)) = 0 then
end;
procedure P08; begin
  if Length(Length(S, I)) = 0 then
end;
procedure P09; begin
  if Length(S, I) = 0 then
end;
procedure P10; begin
  if Odd(I, True) then
end;
procedure P11; begin
  if (Length(S, I)) = 0 then
end;
procedure P12; begin
  if Odd(Length(S, I)) then
end;
procedure P13; begin
  if Copy(Length(S, I), 2) = '' then
end;
procedure P14; begin
  if Copy(Length(S, I)) = '' then
end;
procedure P15; begin
  if Copy(S, Length(S, I), 2) = '' then
end;
procedure P16; begin
  if Pos(Length(S, I), S) = 0 then
end;
procedure P17; begin
  if Abs(Length(S, I)) = 0 then
end;
procedure P18; begin
  if A[Length(S, I)] = 0 then
end;
procedure P19; begin
  if FQ(Length(S, I)) = 0 then
end;
procedure P20; begin
  if Length(Length(S, I)) = 0 then
end;
procedure P21; begin
  if Length(S, I) = 0 then
end;
procedure P22; begin
  if Odd(I, True) then
end;
procedure P23; begin
  if (Length(S, I)) = 0 then
end;
procedure P24; begin
  if Odd(Length(S, I)) then
end;
procedure P25; begin
  if Copy(Length(S, I), 2) = '' then
end;
procedure P26; begin
  if Copy(Length(S, I)) = '' then
end;
procedure P27; begin
  if Copy(S, Length(S, I), 2) = '' then
end;
procedure P28; begin
  if Pos(Length(S, I), S) = 0 then
end;
procedure P29; begin
  if Abs(Length(S, I)) = 0 then
end;
procedure P30; begin
  if A[Length(S, I)] = 0 then
end;

begin
end.
