program EqualsAsAssignmentCounts;

{ A statement whose value an = follows, and an is that its left operand refuses, toward dcc64 37.0's limit of 100 errors
  (TO-DO-PAS "Native Pascal: Errors Counted Toward the Limit Where a System Routine Checks a Name or a Statement Word
  Follows a Bracket, as dcc64", its probes): after "':=' expected but '=' found" dcc64 reads an assignment of the right
  operand to the left, one error more at the = where the left may not be written (I + 1, (B), 1, Abs(I), -I; not I or
  A[1]), E2010 naming the left's type and the right's after the right; B is TObject E2015 and the statement's E2014 of
  its Boolean, left out and counted. One statement in each routine. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double; O: TObject; AStr: AnsiString;

procedure P01; begin
  I + 1 = 2;
end;
procedure P02; begin
  (B) = B;
end;
procedure P03; begin
  1 = 2;
end;
procedure P04; begin
  Abs(I) = 2;
end;
procedure P05; begin
  -I = 2;
end;
procedure P06; begin
  I = 2;
end;
procedure P07; begin
  A[1] = 2;
end;
procedure P08; begin
  B is TObject;
end;
procedure P09; begin
  O is TObject;
end;
procedure P10; begin
  I =              S;
end;
procedure P11; begin
  'a' = S           ;
end;
procedure P12; begin
  I + 1 = 2;
end;
procedure P13; begin
  (B) = B;
end;
procedure P14; begin
  1 = 2;
end;
procedure P15; begin
  Abs(I) = 2;
end;
procedure P16; begin
  -I = 2;
end;
procedure P17; begin
  I = 2;
end;
procedure P18; begin
  A[1] = 2;
end;
procedure P19; begin
  B is TObject;
end;
procedure P20; begin
  O is TObject;
end;
procedure P21; begin
  I =              S;
end;
procedure P22; begin
  'a' = S           ;
end;
procedure P23; begin
  I + 1 = 2;
end;
procedure P24; begin
  (B) = B;
end;
procedure P25; begin
  1 = 2;
end;
procedure P26; begin
  Abs(I) = 2;
end;
procedure P27; begin
  -I = 2;
end;
procedure P28; begin
  I = 2;
end;
procedure P29; begin
  A[1] = 2;
end;
procedure P30; begin
  B is TObject;
end;
procedure P31; begin
  O is TObject;
end;
procedure P32; begin
  I =              S;
end;
procedure P33; begin
  'a' = S           ;
end;
procedure P34; begin
  I + 1 = 2;
end;
procedure P35; begin
  (B) = B;
end;
procedure P36; begin
  1 = 2;
end;
procedure P37; begin
  Abs(I) = 2;
end;
procedure P38; begin
  -I = 2;
end;
procedure P39; begin
  I = 2;
end;
procedure P40; begin
  A[1] = 2;
end;
procedure P41; begin
  B is TObject;
end;
procedure P42; begin
  O is TObject;
end;
procedure P43; begin
  I =              S;
end;
procedure P44; begin
  'a' = S           ;
end;
procedure P45; begin
  I + 1 = 2;
end;
procedure P46; begin
  (B) = B;
end;
procedure P47; begin
  1 = 2;
end;
procedure P48; begin
  Abs(I) = 2;
end;
procedure P49; begin
  -I = 2;
end;
procedure P50; begin
  I = 2;
end;
procedure P51; begin
  A[1] = 2;
end;
procedure P52; begin
  B is TObject;
end;
procedure P53; begin
  O is TObject;
end;
procedure P54; begin
  I =              S;
end;
procedure P55; begin
  'a' = S           ;
end;
procedure P56; begin
  I + 1 = 2;
end;
procedure P57; begin
  (B) = B;
end;
procedure P58; begin
  1 = 2;
end;
procedure P59; begin
  Abs(I) = 2;
end;
procedure P60; begin
  -I = 2;
end;
procedure P61; begin
  I = 2;
end;
procedure P62; begin
  A[1] = 2;
end;
procedure P63; begin
  B is TObject;
end;
procedure P64; begin
  O is TObject;
end;
procedure P65; begin
  I =              S;
end;
procedure P66; begin
  'a' = S           ;
end;

begin
end.
