program TextFileBufferEnd;
{ A text file's buffer at the file's end, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A Text File's Buffer at Its End and
  Output's Buffer for Write Without a File"): a #26 at its start and BufEnd 1, after a line, a character, an empty file,
  a buffer of SetTextBuf's and SeekEof. }
{$APPTYPE CONSOLE}
{$I-}
uses System.SysUtils;
var
  Name: string;
  T: Text;
  Small: array[0..7] of AnsiChar;
  S: string;
  C: Char;
  I: Integer;

procedure Show(const What: string);
var
  P: PAnsiChar;
  K: Integer;
begin
  P := TTextRec(T).BufPtr;
  Write(What, ' [');
  for K := 0 to 7 do
    if P[K] < ' ' then
      Write('#', Ord(P[K]))
    else
      Write(P[K]);
  WriteLn('] pos ', TTextRec(T).BufPos, ' end ', TTextRec(T).BufEnd, ' io ', IOResult);
end;

begin
  Name := ParamStr(0) + '.txt';
  AssignFile(T, Name);
  Rewrite(T);
  WriteLn(T, 'ab');
  Write(T, 'cd');
  CloseFile(T);
  FillChar(TTextRec(T).Buffer, SizeOf(TTextRec(T).Buffer), '.');
  Reset(T);
  Show('reset');
  ReadLn(T, S);
  Show('line ' + S);
  WriteLn('eof ', Eof(T));
  Show('after eof');
  Read(T, C);
  Show('char ' + IntToStr(Ord(C)));
  WriteLn('eof ', Eof(T), ' eoln ', Eoln(T));
  Show('after eof 2');
  Read(T, C);
  Show('char again ' + IntToStr(Ord(C)));
  Read(T, C);
  Show('char again 2 ' + IntToStr(Ord(C)));
  ReadLn(T, S);
  Show('line at end <' + S + '>');
  CloseFile(T);
  { Read to the end without Eof. }
  FillChar(TTextRec(T).Buffer, SizeOf(TTextRec(T).Buffer), '.');
  Reset(T);
  ReadLn(T, S);
  ReadLn(T, S);
  Show('two lines <' + S + '>');
  WriteLn('eof ', Eof(T));
  Show('after eof');
  CloseFile(T);
  { An empty file. }
  Rewrite(T);
  CloseFile(T);
  FillChar(TTextRec(T).Buffer, SizeOf(TTextRec(T).Buffer), '.');
  Reset(T);
  Show('empty reset');
  WriteLn('eof ', Eof(T));
  Show('empty eof');
  Read(T, C);
  Show('empty char ' + IntToStr(Ord(C)));
  CloseFile(T);
  { Through a buffer of 8 bytes, a file of 10. }
  Rewrite(T);
  Write(T, '0123456789');
  CloseFile(T);
  FillChar(Small, SizeOf(Small), '.');
  SetTextBuf(T, Small);
  Reset(T);
  for I := 1 to 10 do
    Read(T, C);
  Show('ten chars ' + C);
  WriteLn('eof ', Eof(T));
  Show('ten eof');
  CloseFile(T);
  { SeekEof and SeekEoln. }
  Rewrite(T);
  Write(T, '1 2  ');
  CloseFile(T);
  Reset(T);
  Read(T, I);
  Read(T, I);
  Show('numbers ' + IntToStr(I));
  WriteLn('seekeof ', SeekEof(T));
  Show('after seekeof');
  CloseFile(T);
  Erase(T);
end.

(* Output:
reset [........] pos 0 end 0 io 0
line ab [ab#13#10cd..] pos 4 end 6 io 0
eof FALSE
after eof [ab#13#10cd..] pos 4 end 6 io 0
char 99 [ab#13#10cd..] pos 5 end 6 io 0
eof FALSE eoln FALSE
after eof 2 [ab#13#10cd..] pos 5 end 6 io 0
char again 100 [ab#13#10cd..] pos 6 end 6 io 0
char again 2 26 [#26b#13#10cd..] pos 2 end 1 io 0
line at end <> [#26b#13#10cd..] pos 1 end 1 io 0
two lines <cd> [#26b#13#10cd..] pos 1 end 1 io 0
eof TRUE
after eof [#26b#13#10cd..] pos 0 end 1 io 0
empty reset [........] pos 0 end 0 io 0
eof TRUE
empty eof [#26.......] pos 0 end 1 io 0
empty char 26 [#26.......] pos 2 end 1 io 0
ten chars 9 [89234567] pos 2 end 2 io 0
eof TRUE
ten eof [#269234567] pos 0 end 1 io 0
numbers 2 [1 2  567] pos 3 end 5 io 0
seekeof TRUE
after seekeof [#26 2  567] pos 0 end 1 io 0
*)
