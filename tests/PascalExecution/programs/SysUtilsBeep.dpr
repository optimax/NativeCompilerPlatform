program SysUtilsBeep;
{ System.SysUtils' Beep (TO-DO-PAS "Native Pascal: System.SysUtils' Beep"): a procedure without parameters, called by
  its name and through a procedural variable of the unit's TProcedure, the program running on after each call; named
  with empty parentheses and through its unit too (compiled, not called). Its sound is not heard here. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

var
  P: TProcedure;

begin
  Beep;
  WriteLn('called');
  P := Beep;
  WriteLn('assigned: ', Assigned(P), ' ', @P = @Beep);
  P;
  WriteLn('called through a procedural variable');
  if ParamCount > 99 then
  begin
    Beep();
    System.SysUtils.Beep;
  end;
  WriteLn('done');
end.

(* Output:
called
assigned: TRUE TRUE
called through a procedural variable
done
*)
