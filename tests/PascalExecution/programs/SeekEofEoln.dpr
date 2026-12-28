program SeekEofEoln;
{ SeekEof and SeekEoln (TO-DO-PAS "Native Pascal: System Routines npas Lacks"), as dcc64 37.0's program runs them: Eof
  and Eoln after the blanks and the tabs, the line ends too for SeekEof, which they read past; #26 the file's end to
  them, which Read of a Char reads; True for an empty file; of the console's Input without a file; True and I/O error
  104 for a file not open for input, a closed one's and one not assigned too, checked under $I+. }

{$APPTYPE CONSOLE}

var
  Name: string;
  T, Never: Text;
  I, Code: Integer;
  C: Char;
  B: Boolean;

procedure Make(const Text: string);
begin
  AssignFile(T, Name);
  Rewrite(T);
  Write(T, Text);
  CloseFile(T);
  Reset(T);
end;

procedure Show(const What: string; Given: Boolean);
begin
  Code := IOResult;
  WriteLn(What, ' ', Given, ' ', Code);
end;

begin
  Name := ParamStr(0) + '.txt';
  Make('  1 2'#9' 3  '#13#10#13#10'  4'#13#10'   '#13#10);
  while not SeekEof(T) do
  begin
    Read(T, I);
    Write(I, ' ');
  end;
  WriteLn('end');
  CloseFile(T);
  Make('1 2  '#13#10'  '#9#13#10'3'#13#10'  x y'#13#10);
  while not SeekEof(T) do
  begin
    Write('[');
    while not SeekEoln(T) do
    begin
      Read(T, C);
      Write(C);
    end;
    ReadLn(T);
    WriteLn(']');
  end;
  CloseFile(T);
  Make('');
  WriteLn('empty ', SeekEof(T), ' ', SeekEoln(T));
  CloseFile(T);
  Make('   ');
  WriteLn('blanks ', SeekEoln(T), ' ', SeekEof(T));
  CloseFile(T);
  Make('  '#26'5');
  B := SeekEof(T);
  Read(T, C);
  WriteLn('#26 ', B, ' ', Ord(C));
  CloseFile(T);
  while not SeekEof do
  begin
    Read(I);
    Write(I, ' ');
  end;
  WriteLn('Input');
  {$I-}
  B := SeekEof(Never); Show('not assigned', B);
  B := SeekEoln(T); Show('closed', B);
  Rewrite(T);
  B := SeekEof(T); Show('output', B);
  CloseFile(T);
  Erase(T);
  {$I+}
  WriteLn(SeekEof(T));
  WriteLn('not reached');
end.

(* Input:
  7 8
 9
*)
(* Output:
1 2 3 4 end
[12]
[3]
[xy]
empty TRUE TRUE
blanks TRUE TRUE
#26 TRUE 26
7 8 9 Input
not assigned TRUE 104
closed TRUE 104
output TRUE 104
Runtime error 104 at 00007FF66B621060
*)
(* ExitCode: 104 *)
