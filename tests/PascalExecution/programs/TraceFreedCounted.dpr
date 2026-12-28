program TraceFreedCounted;
{ --trace's reports of a retain or a release of a freed counted object (TO-DO-PAS "Native Pascal: PascalExecution's Traced Tests
  and the Manuals on --trace's Checks"; Documents\decisions\NC-003.1-amendment-trace.md): run with a case's name, the program
  frees a string, a dynamic array or an anonymous method by clearing its last reference, puts the reference back into another
  variable's bytes uncounted, and then copies that variable, which retains the freed object, or clears it, which releases it.
  A build with --trace reports it where it happens, the addresses of the retain or release, of the platform's helper and of
  the free, and the object's type, and ends with exit code 223 (0xDF), the report the last line of its standard error (its
  (* Traced: … *) comments, each 0x… an address). Run without arguments, it frees each object once. Output's buffer is flushed
  before the case, as the report ends the program at once, without the finalization that writes the buffer out where the
  standard output is no console. }

{$APPTYPE CONSOLE}

uses
  SysUtils;

var
  Kind: string;
  S, T, U: string;
  A, B, C: TArray<Integer>;
  F, G, H: TProc;
  Raw: Pointer;
  Count: Integer;
begin
  Kind := ParamStr(1);
  Count := ParamCount + 3;
  S := 'text ' + IntToStr(Count);
  SetLength(A, Count);
  A[0] := 5;
  F := procedure begin WriteLn('called ', Count) end;
  WriteLn(S, ' ', Length(A), ' ', A[0]);
  F();
  Flush(Output);
  if Kind = 'retain-string' then
  begin
    Raw := PPointer(@S)^;
    S := '';
    PPointer(@T)^ := Raw;
    U := T;
  end
  else if Kind = 'release-string' then
  begin
    Raw := PPointer(@S)^;
    S := '';
    PPointer(@T)^ := Raw;
    T := '';
  end
  else if Kind = 'retain-array' then
  begin
    Raw := PPointer(@A)^;
    A := nil;
    PPointer(@B)^ := Raw;
    C := B;
  end
  else if Kind = 'release-array' then
  begin
    Raw := PPointer(@A)^;
    A := nil;
    PPointer(@B)^ := Raw;
    B := nil;
  end
  else if Kind = 'retain-anonymous' then
  begin
    Raw := PPointer(@F)^;
    F := nil;
    PPointer(@G)^ := Raw;
    H := G;
  end
  else if Kind = 'release-anonymous' then
  begin
    Raw := PPointer(@F)^;
    F := nil;
    PPointer(@G)^ := Raw;
    G := nil;
  end
  else if Kind <> '' then
    WriteLn('no such case')
  else
  begin
    T := S;
    S := '';
    B := A;
    A := nil;
    G := F;
    F := nil;
    WriteLn(T, ' ', Length(B), ' ', B[0]);
    G();
    T := '';
    B := nil;
    G := nil;
    WriteLn('each freed once');
  end;
  if Kind <> '' then
  begin
    WriteLn('not reported');
    ExitCode := 1;
  end;
end.

(* Traced: retain-string
text 4 4 5
called 4
retain of a counted object freed already, from 0x… (the helper at 0x…): System.String, freed from 0x…
*)

(* Traced: release-string
text 4 4 5
called 4
release of a counted object freed already, from 0x… (the helper at 0x…): System.String, freed from 0x…
*)

(* Traced: retain-array
text 4 4 5
called 4
retain of a counted object freed already, from 0x… (the helper at 0x…): System.Int32[], freed from 0x…
*)

(* Traced: release-array
text 4 4 5
called 4
release of a counted object freed already, from 0x… (the helper at 0x…): System.Int32[], freed from 0x…
*)

(* Traced: retain-anonymous
text 4 4 5
called 4
retain of a counted object freed already, from 0x… (the helper at 0x…): System.Delegate, freed from 0x…
*)

(* Traced: release-anonymous
text 4 4 5
called 4
release of a counted object freed already, from 0x… (the helper at 0x…): System.Delegate, freed from 0x…
*)

(* Output:
text 3 3 5
called 3
text 3 3 5
called 3
each freed once
*)
