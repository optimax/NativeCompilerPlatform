program RunErrorWithoutArgument;
{ RunError without an argument (TO-DO-PAS "Native Pascal: RunError Without an Argument"), as dcc64 37.0's program runs
  it: runtime error 0, written as dcc64 writes it, the code right-aligned in three columns, an address after it (the
  checks take any: TO-DO-PAS "Native Pascal: The Address After a Runtime Error's Code"), and the program halted at once with exit code 0, neither the finally
  part nor the handler around it running. }

{$APPTYPE CONSOLE}

begin
  WriteLn('before');
  try
    try
      RunError;
    finally
      WriteLn('not reached: finally');
    end;
  except
    WriteLn('not reached: except');
  end;
  WriteLn('not reached');
end.

(* Output:
before
Runtime error   0 at 00007FF64FF8F25A
*)
