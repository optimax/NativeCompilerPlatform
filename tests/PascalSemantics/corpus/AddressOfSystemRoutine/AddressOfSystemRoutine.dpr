program AddressOfSystemRoutine;
{ @, @@ and Addr of a System routine dcc64 37.0 compiles itself (TO-DO-PAS "Native Pascal: @ of a System Routine or a Type
  and @ as No Use, as dcc64"): of a function that wants its parentheses, its parser wants the '(' at the token after the
  name, E2029 there, nothing more reported of it (@Eof + 1, WriteLn(@Length) no E2015 or E2054); of a routine that is no
  function of its own (Eof, Eoln, SeekEof, WriteLn, Read, Write, Exit, Halt, RunError, Pi, ReturnAddress) E2036, of Fail
  E2078. Written for these checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

procedure Run;
var
  P: Pointer;
  I: Integer;
begin
  P := @Length;
  P := @System.Length;
  P := @@Length;
  P := @Ord;
  P := @Assigned;
  P := @Concat;
  P := Addr(SizeOf);
  P := @(Length);
  P := @Length[1];
  I := @Length;
  WriteLn(@Length);
  P := @Eof;
  P := @Eoln;
  P := @SeekEof;
  P := @WriteLn;
  P := @System.WriteLn;
  P := @Read;
  P := @ReadLn;
  P := @Write;
  P := @Exit;
  P := @Halt;
  P := @RunError;
  P := @Pi;
  P := @ReturnAddress;
  P := Addr(Eof);
  P := Addr(Pi);
  P := @Eof + 1;
  WriteLn(@Eof);
  P := @Fail;
  P := Addr(Fail);
  I := 'z';
end;

begin
  Run;
end.
