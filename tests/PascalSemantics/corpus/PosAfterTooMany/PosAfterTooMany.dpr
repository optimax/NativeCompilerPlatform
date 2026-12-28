program PosAfterTooMany;

{ Pos's value after its E2250 an Integer, as dcc64 37.0 types it, an assignment's E2010 far enough from the closing
  parenthesis, or after a warning, reported; Pos of too many arguments E2034 at the fourth, then where the first three
  fit no overload E2250 where far enough from it and the check against the first overload, as after E2250 alone; nil
  for Offset named 'Pointer'. (TO-DO-PAS "Native Pascal: Pos After E2250 and StringOfChar's E2250", its probes.) }

{$APPTYPE CONSOLE}

var
  I: Integer; S: string; B: Boolean;
  CharVariableWithAVeryLongName: Char;

procedure P1; begin S := Pos(1, S, 2); end;
procedure P2; begin S := Pos(1, 2)               ; end;
procedure P3; begin S := Pos(S, S, 1, 2)               ; end;
procedure P4; begin S := Pos(S, S, 1, 2); end;
procedure P5; begin I := Pos(S, S, 'a', 1); end;
procedure P6; begin I := Pos(S, 1, 2, CharVariableWithAVeryLongName); end;
procedure P7; begin S := Pos(1, S, 2, 3); end;
procedure P8; begin B := Pos(1, S); end;
procedure P9; begin S := Pos(S, 1); end;
procedure P10; begin I := Pos(S, S, nil); end;

begin
  P1;
end.
