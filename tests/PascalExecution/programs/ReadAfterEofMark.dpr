program ReadAfterEofMark;
{ A text file holding #26, Eof's mark, read as dcc64 37.0's program reads it (TO-DO-PAS "Native Pascal: Read of a Char
  After #26 as dcc64's"): Eof is True at it; a Char read there is #26 and skips the byte after it, an AnsiChar's does not;
  ReadLn skips the #26 that ends its line; a string's and a number's read stop at it, which they leave; at the file's
  end a Char is #26. }

{$APPTYPE CONSOLE}

var
  Name: string;
  T: Text;
  G: file of Byte;
  C: Char;
  A: AnsiChar;
  S: string;
  N, Code: Integer;

procedure Make(const Bytes: array of Byte);
var
  J: Integer;
  B: Byte;
begin
  Rewrite(G);
  for J := 0 to High(Bytes) do
  begin
    B := Bytes[J];
    Write(G, B);
  end;
  CloseFile(G);
end;

procedure ByChar(Count: Integer);
var
  I: Integer;
begin
  Write('  chars:');
  Reset(T);
  for I := 1 to Count do
  begin
    Write(' ', Eof(T), ':');
    Read(T, C);
    Write(Ord(C));
  end;
  CloseFile(T);
  WriteLn;
  Write('  ansichars:');
  Reset(T);
  for I := 1 to Count do
  begin
    Read(T, A);
    Write(' ', Ord(A));
  end;
  CloseFile(T);
  WriteLn;
end;

procedure ByLine;
var
  I: Integer;
begin
  Write('  lines:');
  Reset(T);
  for I := 1 to 4 do
  begin
    Write(' ', Eof(T), ':');
    ReadLn(T, S);
    Write('[', S, ']');
  end;
  CloseFile(T);
  WriteLn;
  Write('  readln then char:');
  Reset(T);
  for I := 1 to 3 do
  begin
    ReadLn(T);
    Read(T, C);
    Write(' ', Ord(C));
  end;
  CloseFile(T);
  WriteLn;
end;

procedure ByNumber;
var
  I: Integer;
begin
  Write('  numbers:');
  {$I-}
  Reset(T);
  for I := 1 to 3 do
  begin
    N := -1;
    Read(T, N);
    Code := IOResult;
    Write(' ', N, '/', Code);
  end;
  CloseFile(T);
  {$I+}
  WriteLn;
end;

procedure ByString;
var
  I: Integer;
begin
  Write('  string then char:');
  Reset(T);
  for I := 1 to 3 do
  begin
    Read(T, S);
    Write(' [', S, ']');
    Read(T, C);
    Write(Ord(C));
  end;
  CloseFile(T);
  WriteLn;
end;

procedure Probe(const Title: string; const Bytes: array of Byte; Lines: Boolean);
begin
  WriteLn(Title);
  Make(Bytes);
  ByChar(Length(Bytes) + 1);
  ByLine;
  ByNumber;
  if not Lines then
    ByString;
end;

begin
  Name := ParamStr(0) + '.txt';
  AssignFile(G, Name);
  AssignFile(T, Name);
  Probe('in the middle', [32, 26, 53, 54], False);
  Probe('at the start', [26, 49, 50], False);
  Probe('at the end', [49, 50, 26], False);
  Probe('two', [49, 26, 26, 50, 51], False);
  Probe('in a number', [49, 50, 26, 51, 52, 32, 53], False);
  Probe('a line of its own', [49, 13, 10, 26, 13, 10, 50, 13, 10], True);
  Probe('before a line end', [49, 26, 13, 10, 50], True);
  Erase(G);
end.

(* Output:
in the middle
  chars: FALSE:32 TRUE:26 FALSE:54 TRUE:26 TRUE:26
  ansichars: 32 26 53 54 26
  lines: FALSE:[ ] FALSE:[56] TRUE:[] TRUE:[]
  readln then char: 53 26 26
  numbers: 0/0 0/0 0/0
  string then char: [ ]26 [6]26 []26
at the start
  chars: TRUE:26 FALSE:50 TRUE:26 TRUE:26
  ansichars: 26 49 50 26
  lines: TRUE:[] FALSE:[12] TRUE:[] TRUE:[]
  readln then char: 49 26 26
  numbers: 0/0 0/0 0/0
  string then char: []26 [2]26 []26
at the end
  chars: FALSE:49 FALSE:50 TRUE:26 TRUE:26
  ansichars: 49 50 26 26
  lines: FALSE:[12] TRUE:[] TRUE:[] TRUE:[]
  readln then char: 26 26 26
  numbers: 12/0 0/0 0/0
  string then char: [12]26 []26 []26
two
  chars: FALSE:49 TRUE:26 FALSE:50 FALSE:51 TRUE:26 TRUE:26
  ansichars: 49 26 26 50 51 26
  lines: FALSE:[1] TRUE:[] FALSE:[23] TRUE:[]
  readln then char: 26 26 26
  numbers: 1/0 0/0 0/0
  string then char: [1]26 [23]26 []26
in a number
  chars: FALSE:49 FALSE:50 TRUE:26 FALSE:52 FALSE:32 FALSE:53 TRUE:26 TRUE:26
  ansichars: 49 50 26 51 52 32 53 26
  lines: FALSE:[12] FALSE:[34 5] TRUE:[] TRUE:[]
  readln then char: 51 26 26
  numbers: 12/0 0/0 0/0
  string then char: [12]26 [4 5]26 []26
a line of its own
  chars: FALSE:49 FALSE:13 FALSE:10 TRUE:26 FALSE:10 FALSE:50 FALSE:13 FALSE:10 TRUE:26 TRUE:26
  ansichars: 49 13 10 26 13 10 50 13 10 26
  lines: FALSE:[1] TRUE:[] FALSE:[] FALSE:[2]
  readln then char: 26 50 26
  numbers: 1/0 0/0 0/0
before a line end
  chars: FALSE:49 TRUE:26 FALSE:10 FALSE:50 TRUE:26 TRUE:26
  ansichars: 49 26 13 10 50 26
  lines: FALSE:[1] FALSE:[] FALSE:[2] TRUE:[]
  readln then char: 13 50 26
  numbers: 1/0 0/0 0/0
*)
