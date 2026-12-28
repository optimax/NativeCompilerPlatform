program TextFiles;
{ Text files (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"), as Delphi's: AssignFile, Rewrite, Append and
  Reset; Write and WriteLn of each kind of value, with widths and decimals; Read of integers, reals, characters and
  strings, a string up to its line's end; ReadLn; Eof and Eoln; Rename, Erase and Flush; a file of no name, the
  console's; Output as a file; IOResult under $I-. Its files are named after the executable, so that the -O0 and the
  -O2 builds running at once do not share them. The file of no name and Output each have a buffer of their own on the
  console's handle: Output's, redirected, is written out when its 128 bytes are full and at the program's end, the
  file's when it is closed, so that the file's line comes in the middle of a line of Output's, as in dcc64 37.0's program (TO-DO-PAS "Native Pascal: A Text File's Buffer
  at Its End and Output's Buffer for Write Without a File"). }
var
  F: TextFile;
  T: Text;
  Name, Other, S: string;
  A: AnsiString;
  Short: string[5];
  I, J, Lines: Integer;
  U: Cardinal;
  B: Byte;
  Big: Int64;
  R: Double;
  Sg: Single;
  C, D: Char;

begin
  Name := ParamStr(0) + '.txt';
  Other := ParamStr(0) + '.renamed.txt';
  AssignFile(F, Name);
  Rewrite(F);
  WriteLn(F, 'First line');
  WriteLn(F, 12, ' ', -345, ' ', 4000000000, ' ', $10);
  WriteLn(F, 2.5:6:2, ' ', -0.125:0:3, ' ', 1E3:0:0);
  WriteLn(F, 'x':3, True:6, 'abc':5, '|');
  Write(F, 'no line end');
  CloseFile(F);
  Append(F);
  WriteLn(F, ', appended');
  WriteLn(F, '  7  8');
  WriteLn(F, '9');
  CloseFile(F);

  Reset(F);
  ReadLn(F, S);
  WriteLn('[', S, ']');
  Read(F, I, J, U, B);
  ReadLn(F);
  WriteLn(I, ' ', J, ' ', U, ' ', B);
  Read(F, R, Sg);
  ReadLn(F, Big);
  WriteLn(R:0:2, ' ', Sg:0:3, ' ', Big);
  Read(F, C, D);
  ReadLn(F, A);
  WriteLn('[', C, '][', D, '][', A, ']');
  ReadLn(F, Short);
  WriteLn('[', Short, ']');
  Read(F, I, J);
  WriteLn(I + J, ' ', Eoln(F), ' ', Eof(F));
  ReadLn(F);
  Read(F, I);
  WriteLn(I, ' ', Eof(F));
  ReadLn(F);
  WriteLn(Eof(F), ' ', Eoln(F));
  CloseFile(F);

  Reset(F);
  Lines := 0;
  while not Eof(F) do
  begin
    ReadLn(F, S);
    Inc(Lines);
  end;
  WriteLn(Lines, ' lines');
  CloseFile(F);

  Rename(F, Other);
  Reset(F);
  ReadLn(F, S);
  WriteLn('Renamed: ', S);
  CloseFile(F);
  Erase(F);

  {$I-}
  Reset(F);
  WriteLn('Reset after Erase: ', IOResult);
  ReadLn(F, S);
  WriteLn('ReadLn of a closed file: ', IOResult);
  Rewrite(T);
  WriteLn('Rewrite before AssignFile: ', IOResult);
  WriteLn(F, 'x');
  WriteLn(F, 'y');
  WriteLn('WriteLn of a closed file: ', IOResult, ' ', IOResult);
  {$I+}

  AssignFile(T, '');
  Rewrite(T);
  WriteLn(T, 'the console through a file of no name');
  CloseFile(T);
  WriteLn(Output, 'to Output ', 42);
  Write(Output, 'and ');
  WriteLn('the console');
  Flush(Output);
end.

(* Output:
[First line]
12 -345 4000000000 16
2.50 -0.125 1000
[ ][ ][x  TRUE  abc|]
[no li]
15 TRUE FALSE
9 FALSE
TRUE TRUE
7 lines
Renamed: First line
Reset after Erase: 2
ReadLn of a closed file: 104
Rewrite before AssignFile: 102
WriteLn of a closed the console through a file of no name
file: 103 0
to Output 42
and the console
*)
