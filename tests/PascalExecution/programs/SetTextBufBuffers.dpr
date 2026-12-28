program SetTextBufBuffers;
{ SetTextBuf's buffer used (TO-DO-PAS "Native Pascal: SetTextBuf's Buffer Used"), as dcc64 37.0's program uses it: a
  text file's own buffer of 128 bytes after AssignFile; the buffer and the size given read and written through, before
  Reset, Rewrite and Append and after them, the buffer emptied into the file once it is full, CloseFile and Flush, and
  filled from it once it is used up; what the buffer held before dropped, a line read or text not yet written; the
  buffer kept after CloseFile, until AssignFile. }

{$APPTYPE CONSOLE}

var
  Name: string;
  T: Text;
  Small: array[0..15] of AnsiChar;
  Large: array[0..65535] of AnsiChar;
  Tiny: array[0..3] of AnsiChar;
  S: string;
  C: Char;
  I: Integer;

{ The buffer's first Count bytes, and the file's position in its buffer, the bytes it holds, its size, and whether the
  buffer is B. }
procedure ShowBuf(const What: string; var B; Count: Integer);
var
  P: PAnsiChar;
  K: Integer;
begin
  P := @B;
  Write(What, ' [');
  for K := 0 to Count - 1 do
    if P[K] < ' ' then
      Write('#', Ord(P[K]))
    else
      Write(P[K]);
  WriteLn('] pos ', TTextRec(T).BufPos, ' end ', TTextRec(T).BufEnd, ' size ', TTextRec(T).BufSize, ' given ',
    TTextRec(T).BufPtr = PAnsiChar(@B));
end;

{ The file's lines. }
procedure Dump(const What: string);
var
  F: Text;
  Line: string;
begin
  Write(What, ':');
  AssignFile(F, Name);
  Reset(F);
  while not Eof(F) do
  begin
    ReadLn(F, Line);
    Write(' <', Line, '>');
  end;
  CloseFile(F);
  WriteLn;
end;

procedure Fill;
begin
  FillChar(Small, SizeOf(Small), '.');
  FillChar(Tiny, SizeOf(Tiny), '.');
end;

begin
  Name := ParamStr(0) + '.txt';
  { Written through a buffer of 16 bytes given before Rewrite. }
  Fill;
  AssignFile(T, Name);
  WriteLn('assigned size ', TTextRec(T).BufSize, ' own ', TTextRec(T).BufPtr = PAnsiChar(@TTextRec(T).Buffer));
  SetTextBuf(T, Small);
  ShowBuf('A set', Small, 16);
  Rewrite(T);
  ShowBuf('A rewrite', Small, 16);
  Write(T, 'abcdefghij');
  ShowBuf('A 10', Small, 16);
  Write(T, 'klmnopqrst');
  ShowBuf('A 20', Small, 16);
  WriteLn(T);
  ShowBuf('A line', Small, 16);
  CloseFile(T);
  ShowBuf('A closed', Small, 16);
  Dump('A');
  { The buffer kept after CloseFile. }
  Rewrite(T);
  ShowBuf('B rewrite', Small, 16);
  Write(T, 'xyz');
  ShowBuf('B 3', Small, 16);
  CloseFile(T);
  Dump('B');
  { A size smaller than the buffer. }
  Fill;
  AssignFile(T, Name);
  SetTextBuf(T, Small, 4);
  Rewrite(T);
  Write(T, 'ABCDEFG');
  ShowBuf('C 7', Small, 16);
  CloseFile(T);
  Dump('C');
  { Given after Rewrite, with text not yet written. }
  Fill;
  AssignFile(T, Name);
  Rewrite(T);
  Write(T, 'lost?');
  SetTextBuf(T, Small);
  ShowBuf('D set', Small, 16);
  Write(T, 'after');
  ShowBuf('D 5', Small, 16);
  CloseFile(T);
  Dump('D');
  { Read through a buffer of 16 bytes. }
  AssignFile(T, Name);
  Rewrite(T);
  WriteLn(T, 'line one');
  WriteLn(T, 'line two');
  WriteLn(T, 'line three is longer');
  WriteLn(T, 'four');
  CloseFile(T);
  Fill;
  SetTextBuf(T, Small);
  Reset(T);
  ShowBuf('E reset', Small, 16);
  ReadLn(T, S);
  WriteLn('<', S, '>');
  ShowBuf('E read 1', Small, 16);
  Read(T, C);
  ShowBuf('E char ' + C, Small, 16);
  ReadLn(T, S);
  WriteLn('<', S, '>');
  ShowBuf('E read 2', Small, 16);
  ReadLn(T, S);
  WriteLn('<', S, '>');
  ShowBuf('E read 3', Small, 16);
  ReadLn(T, S);
  WriteLn('<', S, '> ', Eof(T));
  CloseFile(T);
  { Given after a ReadLn through the file's own buffer, which held the file's rest. }
  AssignFile(T, Name);
  Reset(T);
  ReadLn(T, S);
  WriteLn('<', S, '>');
  Fill;
  SetTextBuf(T, Small);
  ShowBuf('F set', Small, 16);
  ReadLn(T, S);
  WriteLn('<', S, '> ', Eof(T));
  CloseFile(T);
  { A buffer of 64 KB, emptied by Flush. }
  AssignFile(T, Name);
  SetTextBuf(T, Large);
  Rewrite(T);
  for I := 1 to 100 do
    WriteLn(T, 'line ', I);
  WriteLn('G pos ', TTextRec(T).BufPos, ' size ', TTextRec(T).BufSize);
  Flush(T);
  WriteLn('G flushed pos ', TTextRec(T).BufPos);
  CloseFile(T);
  Reset(T);
  I := 0;
  while not Eof(T) do
  begin
    ReadLn(T, S);
    Inc(I);
  end;
  WriteLn('G lines ', I, ' last ', S);
  CloseFile(T);
  { A buffer of 1 byte. }
  Fill;
  AssignFile(T, Name);
  SetTextBuf(T, Tiny, 1);
  Rewrite(T);
  Write(T, 'hello');
  ShowBuf('H 5', Tiny, 4);
  CloseFile(T);
  Dump('H');
  { AssignFile again. }
  AssignFile(T, Name);
  WriteLn('I size ', TTextRec(T).BufSize, ' given ', TTextRec(T).BufPtr = PAnsiChar(@Tiny));
  { Append. }
  Fill;
  SetTextBuf(T, Small);
  Append(T);
  ShowBuf('J append', Small, 16);
  WriteLn(T, '+more');
  WriteLn(T, 'second line');
  ShowBuf('J 2', Small, 16);
  CloseFile(T);
  Dump('J');
  { A read buffer of 4 bytes, a line longer than it. }
  Fill;
  AssignFile(T, Name);
  SetTextBuf(T, Tiny);
  Reset(T);
  ReadLn(T, S);
  WriteLn('<', S, '>');
  ShowBuf('K read', Tiny, 4);
  Read(T, C);
  ShowBuf('K char ' + C, Tiny, 4);
  CloseFile(T);
  Erase(T);
end.

(* Output:
assigned size 128 own TRUE
A set [................] pos 0 end 0 size 16 given TRUE
A rewrite [................] pos 0 end 0 size 16 given TRUE
A 10 [abcdefghij......] pos 10 end 0 size 16 given TRUE
A 20 [qrstefghijklmnop] pos 4 end 0 size 16 given TRUE
A line [qrst#13#10ghijklmnop] pos 6 end 0 size 16 given TRUE
A closed [qrst#13#10ghijklmnop] pos 0 end 0 size 16 given TRUE
A: <abcdefghijklmnopqrst>
B rewrite [qrst#13#10ghijklmnop] pos 0 end 0 size 16 given TRUE
B 3 [xyzt#13#10ghijklmnop] pos 3 end 0 size 16 given TRUE
B: <xyz>
C 7 [EFGD............] pos 3 end 0 size 4 given TRUE
C: <ABCDEFG>
D set [................] pos 0 end 0 size 16 given TRUE
D 5 [after...........] pos 5 end 0 size 16 given TRUE
D: <after>
E reset [................] pos 0 end 0 size 16 given TRUE
<line one>
E read 1 [line one#13#10line t] pos 10 end 16 size 16 given TRUE
E char l [line one#13#10line t] pos 11 end 16 size 16 given TRUE
<ine two>
E read 2 [wo#13#10line three i] pos 4 end 16 size 16 given TRUE
<line three is longer>
E read 3 [s longer#13#10four#13#10] pos 10 end 16 size 16 given TRUE
<four> TRUE
<line one>
F set [................] pos 0 end 0 size 16 given TRUE
<> TRUE
G pos 892 size 65536
G flushed pos 0
G lines 100 last line 100
H 5 [o...] pos 0 end 0 size 1 given TRUE
H: <hello>
I size 128 given FALSE
J append [................] pos 0 end 0 size 16 given TRUE
J 2 [ne#13#10e#13#10second li] pos 4 end 0 size 16 given TRUE
J: <hello+more> <second line>
<hello+more>
K read [re#13#10] pos 4 end 4 size 4 given TRUE
K char s [seco] pos 1 end 4 size 4 given TRUE
*)
