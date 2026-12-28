program ConsoleRead;
{ Read and ReadLn of the console (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"), as Delphi's: integers,
  reals and strings of the standard input, as UTF-8; numbers after blanks and line ends, a string to its line's end, a
  character as it comes; Eof and Eoln without a file and without parentheses (Eof() is dcc64 37.0's E2029; TO-DO-PAS
  "Native Pascal: Halt() and RunError() With Empty Parentheses"); Input as a file. }
var
  I, J: Integer;
  U: Cardinal;
  R: Double;
  S: string;
  A: AnsiString;
  C: Char;
  Total: Int64;
  Count: Integer;

begin
  ReadLn(I, J);
  WriteLn(I + J);
  Read(R);
  ReadLn;
  WriteLn(R:0:3);
  ReadLn(S);
  WriteLn('[', S, '] ', Length(S));
  Read(C);
  ReadLn(A);
  WriteLn(C, '|', A);
  ReadLn(Input, U);
  WriteLn(U);
  ReadLn(S);
  WriteLn('[', S, '] ', Length(S), ' ', Ord(S[1]));
  Read(I);
  WriteLn(I, ' ', Eoln, ' ', Eof(Input));
  Total := 0;
  Count := 0;
  while not Eof do
  begin
    Read(I);
    Total := Total + I;
    Inc(Count);
    if Eoln(Input) then
      ReadLn;
  end;
  WriteLn(Count, ' numbers, ', Total);
end.

(* Input:
3 4
  2.5
hello world
xyz
4000000000
Ünïcödé €
-12
1 2 3
4
  5
*)
(* Output:
7
2.500
[hello world] 11
x|yz
4000000000
[Ünïcödé €] 9 220
-12 TRUE FALSE
5 numbers, 15
*)
