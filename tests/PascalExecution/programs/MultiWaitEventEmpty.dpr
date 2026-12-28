program MultiWaitEventEmpty;
{ TMultiWaitEvent's WaitForAll and WaitForAny of no events, an abstract method's error, as dcc64 37.0's (TO-DO-PAS
  "Native Pascal: Winapi.Windows Without System.SysUtils, as dcc64's"): with SysUtils, EAbstractError, which System.Types
  raises through System's abstract error though it does without SysUtils. Written for these checks. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils, System.Types;
begin
  try
    TMultiWaitEvent.WaitForAll([], 10);
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
  try
    TMultiWaitEvent.WaitForAny([], 10);
  except
    on E: Exception do
      Writeln(E.ClassName, ': ', E.Message);
  end;
  Writeln('done');
end.

(* Output:
EAbstractError: Abstract Error
EAbstractError: Abstract Error
done
*)
