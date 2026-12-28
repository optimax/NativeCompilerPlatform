program StringOfCharAnsi;
{ StringOfChar of an AnsiChar: an AnsiString of Count bytes, empty for a Count of 0 or less, as dcc64 37.0's overload of
  its System gives it, beside the Char one's string (TO-DO-PAS "Native Pascal: Pos After E2250 and StringOfChar's E2250"). }

{$APPTYPE CONSOLE}

var
  A: AnsiString;
  C: AnsiChar;
  S: string;
begin
  C := 'x';
  A := StringOfChar(C, 3);
  WriteLn(A, ' ', Length(A), ' ', Ord(A[3]));
  A := StringOfChar(C, 0);
  WriteLn('[', A, '] ', Length(A));
  A := StringOfChar(AnsiChar(66), -1);
  WriteLn('[', A, '] ', Length(A));
  A := StringOfChar(AnsiChar('z'), 4) + StringOfChar(AnsiChar('q'), 1);
  WriteLn(A, ' ', Length(A));
  S := StringOfChar('y', 2);
  WriteLn(S, ' ', Length(S));
end.
(* Output:
xxx 3 120
[] 0
[] 0
zzzzq 5
yy 2
*)
