program TraceFreedSlot;
{ --trace's report of an object slot holding a freed class object (TO-DO-PAS "Native Pascal: A Test of --trace's Report for an
  Object Slot Holding a Freed Pascal Object"; Documents\decisions\NC-003.1-amendment-trace.md): run with a case's name, the
  program frees a Pascal object that C#'s System.Object, HNIR's object slot, still holds, and then copies the slot, which
  retains it, tests it with is, which retains it too, or clears it, which releases it. A build with --trace reports it where
  it happens, the address of the retain or release and of the platform's helper, and ends with exit code 223 (0xDF), the
  report the last line of its standard error (its (* Traced: … *) comments, each 0x… an address). Run without arguments, it
  clears the slot and its copy before it frees the object. The platform's rules, which dcc64 has no counterpart of: the
  program names the core's namespace System (uses NativeCore.System) for System.&Object, which PascalExecution's builds take
  from the core's cache, as npas does. Output's buffer is flushed before the case, as the report ends the program at once. }

{$APPTYPE CONSOLE}

uses
  NativeCore.System;

type
  TNode = class
    Value: Integer;
  end;

var
  Kind: string;
  O, Copy: System.&Object;
  N: TNode;
begin
  Kind := ParamStr(1);
  N := TNode.Create;
  N.Value := ParamCount + 3;
  O := N;
  WriteLn('held ', N.Value, ' ', O is TNode);
  Flush(Output);
  if Kind = 'copy' then
  begin
    N.Free;
    Copy := O;
  end
  else if Kind = 'is' then
  begin
    N.Free;
    WriteLn(O is TNode);
  end
  else if Kind = 'clear' then
  begin
    N.Free;
    O := nil;
  end
  else if Kind <> '' then
    WriteLn('no such case')
  else
  begin
    Copy := O;
    WriteLn('copied ', Copy is TNode);
    O := nil;
    Copy := nil;
    N.Free;
    WriteLn('freed once');
  end;
  if Kind <> '' then
  begin
    WriteLn('not reported');
    ExitCode := 1;
  end;
end.

(* Traced: copy
held 4 TRUE
retain of an object slot whose class object was freed already, from 0x… (the helper at 0x…)
*)

(* Traced: is
held 4 TRUE
retain of an object slot whose class object was freed already, from 0x… (the helper at 0x…)
*)

(* Traced: clear
held 4 TRUE
release of an object slot whose class object was freed already, from 0x… (the helper at 0x…)
*)

(* Output:
held 3 TRUE
copied TRUE
freed once
*)
