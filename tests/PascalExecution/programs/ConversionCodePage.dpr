program ConversionCodePage;
{ SetMultiByteConversionCodePage and DefaultSystemCodePage (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as
  dcc64 37.0's program runs them: DefaultSystemCodePage the system's at the start, the code page of an AnsiString made
  from characters; SetMultiByteConversionCodePage sets it, and the strings made after it are made in its code
  page, the strings made before it keeping theirs. }

{$APPTYPE CONSOLE}

var
  Before, After: AnsiString;
  S: string;
  Start: Integer;

begin
  Start := DefaultSystemCodePage;
  S := 'caf' + Chr($E9);
  Before := AnsiString(S);
  WriteLn('start ', StringCodePage(Before) = Start);
  SetMultiByteConversionCodePage(1251);
  WriteLn('set ', DefaultSystemCodePage);
  S := Chr($439) + Chr($44F);
  After := AnsiString(S);
  WriteLn('after ', StringCodePage(After), ' ', Length(After), ' ', Ord(After[1]), ' ', Ord(After[2]));
  S := string(After);
  WriteLn('back ', Ord(S[1]), ' ', Ord(S[2]));
  S := string(Before);
  WriteLn('before kept ', StringCodePage(Before) = Start, ' ', Ord(S[4]));
  SetMultiByteConversionCodePage(Start);
  WriteLn('reset ', DefaultSystemCodePage = Start);
end.

(* Output:
start TRUE
set 1251
after 1251 2 233 255
back 1081 1103
before kept TRUE 233
reset TRUE
*)
