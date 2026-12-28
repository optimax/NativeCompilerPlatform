program SystemRefusalCounts;

{ System routines' checks that count errors toward dcc64 37.0's limit of 100 (TO-DO-PAS "Native Pascal: Errors Counted
  Toward the Limit Where a System Routine Checks a Name or a Statement Word Follows a Bracket, as dcc64", its probes): an
  overloaded routine's check against its first overload after E2250 gives no E2035 for its arguments missing
  (StringOfChar(C), F(C) the E2250 alone, StringOfChar(I) and F(I) one E2010 more), Write's E2054 for Length's refused
  call, Length's E2008 for its own refused call, and Insert's Source checked as a string's after a Dest it refuses: a
  second E2008, left out and counted, for one that is no text, W1057 for an AnsiString. One statement in each routine.
  Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

var
  I, J: Integer; S: string; B: Boolean; C: Char; A: array[0..9] of Integer; D: Double; O: TObject; AStr: AnsiString;

function F(Ch: Char; Count: Integer): string; overload; begin Result := ''; end;
function F(Ch: AnsiChar; Count: Integer): AnsiString; overload; begin Result := ''; end;
procedure Q(X: string); begin end;
function FQ(X: string): Integer; begin Result := 0; end;
procedure P01; begin
  S := StringOfChar(I);
end;
procedure P02; begin
  S := StringOfChar(C);
end;
procedure P03; begin
  S := F(I);
end;
procedure P04; begin
  S := F(C);
end;
procedure P05; begin
  WriteLn(Length(I)             , 1);
end;
procedure P06; begin
  Write(S, Length(J)             );
end;
procedure P07; begin
  I := Length(Length(Length(J)             )             )             ;
end;
procedure P08; begin
  Insert(J, I, 1);
end;
procedure P09; begin
  Insert(D, I, 1);
end;
procedure P10; begin
  Insert(AStr, I, 1);
end;
procedure P11; begin
  Insert(J, I, S);
end;
procedure P12; begin
  S := StringOfChar(I);
end;
procedure P13; begin
  S := StringOfChar(C);
end;
procedure P14; begin
  S := F(I);
end;
procedure P15; begin
  S := F(C);
end;
procedure P16; begin
  WriteLn(Length(I)             , 1);
end;
procedure P17; begin
  Write(S, Length(J)             );
end;
procedure P18; begin
  I := Length(Length(Length(J)             )             )             ;
end;
procedure P19; begin
  Insert(J, I, 1);
end;
procedure P20; begin
  Insert(D, I, 1);
end;
procedure P21; begin
  Insert(AStr, I, 1);
end;
procedure P22; begin
  Insert(J, I, S);
end;
procedure P23; begin
  S := StringOfChar(I);
end;
procedure P24; begin
  S := StringOfChar(C);
end;
procedure P25; begin
  S := F(I);
end;
procedure P26; begin
  S := F(C);
end;
procedure P27; begin
  WriteLn(Length(I)             , 1);
end;
procedure P28; begin
  Write(S, Length(J)             );
end;
procedure P29; begin
  I := Length(Length(Length(J)             )             )             ;
end;
procedure P30; begin
  Insert(J, I, 1);
end;
procedure P31; begin
  Insert(D, I, 1);
end;
procedure P32; begin
  Insert(AStr, I, 1);
end;
procedure P33; begin
  Insert(J, I, S);
end;
procedure P34; begin
  S := StringOfChar(I);
end;
procedure P35; begin
  S := StringOfChar(C);
end;
procedure P36; begin
  S := F(I);
end;
procedure P37; begin
  S := F(C);
end;
procedure P38; begin
  WriteLn(Length(I)             , 1);
end;
procedure P39; begin
  Write(S, Length(J)             );
end;
procedure P40; begin
  I := Length(Length(Length(J)             )             )             ;
end;
procedure P41; begin
  Insert(J, I, 1);
end;
procedure P42; begin
  Insert(D, I, 1);
end;
procedure P43; begin
  Insert(AStr, I, 1);
end;
procedure P44; begin
  Insert(J, I, S);
end;
procedure P45; begin
  S := StringOfChar(I);
end;
procedure P46; begin
  S := StringOfChar(C);
end;
procedure P47; begin
  S := F(I);
end;
procedure P48; begin
  S := F(C);
end;
procedure P49; begin
  WriteLn(Length(I)             , 1);
end;
procedure P50; begin
  Write(S, Length(J)             );
end;
procedure P51; begin
  I := Length(Length(Length(J)             )             )             ;
end;
procedure P52; begin
  Insert(J, I, 1);
end;
procedure P53; begin
  Insert(D, I, 1);
end;
procedure P54; begin
  Insert(AStr, I, 1);
end;
procedure P55; begin
  Insert(J, I, S);
end;
procedure P56; begin
  S := StringOfChar(I);
end;
procedure P57; begin
  S := StringOfChar(C);
end;
procedure P58; begin
  S := F(I);
end;
procedure P59; begin
  S := F(C);
end;
procedure P60; begin
  WriteLn(Length(I)             , 1);
end;

begin
end.
