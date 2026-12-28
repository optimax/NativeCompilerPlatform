program TruncateFiles;
{ Truncate (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as dcc64 37.0's program runs it: a typed or an
  untyped file ended at its position; I/O error 103 for a file not assigned, closed, or Reset with FileMode 0 to read
  alone; checked under $I+. }

{$APPTYPE CONSOLE}

var
  Name: string;
  F, Never: file of Integer;
  U: file;
  I, Code: Integer;

procedure Show(const What: string);
begin
  Code := IOResult;
  WriteLn(What, ' ', Code);
end;

begin
  Name := ParamStr(0) + '.dat';
  AssignFile(F, Name);
  Rewrite(F);
  for I := 1 to 10 do
    Write(F, I);
  Seek(F, 4);
  Truncate(F);
  WriteLn('typed ', FileSize(F), ' ', FilePos(F));
  Seek(F, 0);
  while not Eof(F) do
  begin
    Read(F, I);
    Write(I, ' ');
  end;
  WriteLn;
  CloseFile(F);
  AssignFile(U, Name);
  Reset(U, 1);
  Seek(U, 6);
  Truncate(U);
  WriteLn('untyped ', FileSize(U), ' ', FilePos(U));
  CloseFile(U);
  {$I-}
  Truncate(Never); Show('not assigned');
  Truncate(F); Show('closed');
  FileMode := 0;
  Reset(F);
  Truncate(F); Show('read alone');
  WriteLn('size ', FileSize(F));
  CloseFile(F);
  FileMode := 2;
  Erase(F);
  {$I+}
  Truncate(F);
  WriteLn('not reached');
end.

(* Output:
typed 4 4
1 2 3 4 
untyped 6 6
not assigned 103
closed 103
read alone 103
size 1
Runtime error 103 at 00007FF68132047D
*)
(* ExitCode: 103 *)
