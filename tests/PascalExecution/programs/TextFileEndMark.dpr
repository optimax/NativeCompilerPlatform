program TextFileEndMark;
{ What each Read at a text file's end leaves in its buffer, as dcc64 37.0's (TO-DO-PAS "Native Pascal: A Text File's
  Buffer at Its End and Output's Buffer for Write Without a File"): the #26 at the end, which a Char and an AnsiChar read
  give, and which Eof, Eoln and SeekEoln see; and a #26 within the file, which a Char's Read gives, passing over the byte
  after it, and which Eof does not take for the end. }
{$APPTYPE CONSOLE}
{$I-}
uses System.SysUtils;
var
  Name: string;
  T: Text;
  S: string;
  C: Char;
  A: AnsiChar;
  I: Integer;

procedure Show(const What: string);
begin
  WriteLn(What, ' first ', Ord(TTextRec(T).BufPtr[0]), ' pos ', TTextRec(T).BufPos, ' end ', TTextRec(T).BufEnd,
    ' io ', IOResult);
end;

procedure Open(const Text: string);
begin
  Rewrite(T);
  Write(T, Text);
  CloseFile(T);
  FillChar(TTextRec(T).Buffer, SizeOf(TTextRec(T).Buffer), '.');
  Reset(T);
end;

begin
  Name := ParamStr(0) + '.txt';
  AssignFile(T, Name);
  Open('');
  Read(T, C); Show('char ' + IntToStr(Ord(C)));
  Read(T, C); Show('char ' + IntToStr(Ord(C)));
  Read(T, C); Show('char ' + IntToStr(Ord(C)));
  CloseFile(T);
  Open('');
  Read(T, A); Show('ansichar ' + IntToStr(Ord(A)));
  Read(T, A); Show('ansichar ' + IntToStr(Ord(A)));
  CloseFile(T);
  Open('');
  Read(T, S); Show('string <' + S + '>');
  Read(T, S); Show('string <' + S + '>');
  CloseFile(T);
  Open('');
  ReadLn(T, S); Show('line <' + S + '>');
  ReadLn(T, S); Show('line <' + S + '>');
  CloseFile(T);
  Open('');
  ReadLn(T); Show('ReadLn');
  CloseFile(T);
  Open('');
  I := 7;
  Read(T, I); Show('integer ' + IntToStr(I));
  CloseFile(T);
  Open('5');
  Read(T, I); Show('integer ' + IntToStr(I));
  Read(T, I); Show('integer again ' + IntToStr(I));
  CloseFile(T);
  Open('');
  WriteLn('eoln ', Eoln(T)); Show('eoln');
  CloseFile(T);
  Open('');
  WriteLn('seekeoln ', SeekEoln(T)); Show('seekeoln');
  CloseFile(T);
  Open('x');
  Read(T, C); Show('x ' + C);
  WriteLn('eof ', Eof(T)); Show('eof');
  Read(T, C); Show('char ' + IntToStr(Ord(C)));
  WriteLn('eof ', Eof(T)); Show('eof');
  CloseFile(T);
  Show('closed');
  Open('ab'#26'cd');
  Read(T, C); Show('a ' + C);
  Read(T, C); Show('b ' + C);
  Read(T, C); Show('sub ' + IntToStr(Ord(C)));
  WriteLn('eof ', Eof(T)); Show('eof');
  Read(T, C); Show('then ' + IntToStr(Ord(C)));
  CloseFile(T);
  Erase(T);
end.

(* Output:
char 26 first 26 pos 2 end 1 io 0
char 26 first 26 pos 2 end 1 io 0
char 26 first 26 pos 2 end 1 io 0
ansichar 26 first 26 pos 1 end 1 io 0
ansichar 26 first 26 pos 1 end 1 io 0
string <> first 26 pos 0 end 1 io 0
string <> first 26 pos 0 end 1 io 0
line <> first 26 pos 1 end 1 io 0
line <> first 26 pos 1 end 1 io 0
ReadLn first 26 pos 1 end 1 io 0
integer 0 first 26 pos 0 end 1 io 0
integer 5 first 26 pos 0 end 1 io 0
integer again 0 first 26 pos 0 end 1 io 0
eoln TRUE
eoln first 26 pos 0 end 1 io 0
seekeoln TRUE
seekeoln first 26 pos 0 end 1 io 0
x x first 120 pos 1 end 1 io 0
eof TRUE
eof first 26 pos 0 end 1 io 0
char 26 first 26 pos 2 end 1 io 0
eof TRUE
eof first 26 pos 0 end 1 io 0
closed first 26 pos 0 end 1 io 0
a a first 97 pos 1 end 5 io 0
b b first 97 pos 2 end 5 io 0
sub 26 first 97 pos 4 end 5 io 0
eof FALSE
eof first 97 pos 4 end 5 io 0
then 100 first 97 pos 5 end 5 io 0
*)
