{$H-}
program LongStringsOff;

(* {$H-} and {$LONGSTRINGS OFF} ignored, as dcc64 37.0 ignores them (TO-DO-PAS "Native Pascal: {$H-} and string, as dcc64
   Gives Them"): string stays the long string under {$H-} before the program heading, in a unit and under {$LONGSTRINGS
   OFF}, 300 characters appended keeping all 300 and SizeOf the pointer's 8; a string declared under {$H-} given to a var
   parameter of System.String declared under {$H+}, one type; {$IFOPT H-} still sees the switch off. dcc64's output. *)

{$APPTYPE CONSOLE}

uses
  LongStringsOffUnit;

{$H+}
procedure Shout(var T: System.String);
begin
  T := T + '!';
end;
{$H-}

var
  S: string;
  I: Integer;
begin
  S := '';
  for I := 1 to 300 do
    S := S + 'x';
  WriteLn(Length(S), ' ', SizeOf(S), ' ', SizeOf(string));
  Shout(S);
  WriteLn(Length(S), ' ', S[301]);
{$IFOPT H-}
  WriteLn('IFOPT H- holds');
{$ELSE}
  WriteLn('IFOPT H- does not hold');
{$ENDIF}
{$IFOPT H+}
  WriteLn('IFOPT H+ holds');
{$ENDIF}
  WriteLn(UnitLength, ' ', UnitSize);
{$H+}
{$LONGSTRINGS OFF}
{$IFOPT H-}
  WriteLn('LONGSTRINGS OFF: IFOPT H- holds');
{$ENDIF}
  WriteLn(LongOffLength, ' ', LongOffSize);
end.

(* Output:
300 8 8
301 !
IFOPT H- holds
300 8
LONGSTRINGS OFF: IFOPT H- holds
300 8
*)
