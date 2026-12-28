program OutputBuffer;
{ Write and WriteLn without a file write to Output's buffer, as dcc64 37.0's do (TO-DO-PAS "Native Pascal: A Text File's
  Buffer at Its End and Output's Buffer for Write Without a File"): BufPos counts what a statement wrote, the text that
  comes before a statement's argument included, and a buffer SetTextBuf gives Output holds it; with Output redirected,
  as the tests run it, the buffer is written out only when it is full, at Flush and at the program's end. Output and
  ErrOutput are open from the program's start. }
{$APPTYPE CONSOLE}
var
  Buf: array[0..255] of AnsiChar;
  Small: array[0..15] of AnsiChar;
  Pos1, Pos2, Pos3, I: Integer;
  S: string;

function Shown(P: PAnsiChar; Count: Integer): string;
var
  K: Integer;
begin
  Result := '';
  for K := 0 to Count - 1 do
    if P[K] < ' ' then
      Result := Result + '#' + Chr(Ord('0') + Ord(P[K]) div 10) + Chr(Ord('0') + Ord(P[K]) mod 10)
    else
      Result := Result + Char(P[K]);
end;

begin
  Write('abc');
  Pos1 := TTextRec(Output).BufPos;
  WriteLn;
  Pos2 := TTextRec(Output).BufPos;
  WriteLn('positions ', Pos1, ' ', Pos2, ' mode ', TTextRec(Output).Mode = fmOutput, ' size ', TTextRec(Output).BufSize);
  WriteLn('in the statement ', TTextRec(Output).BufPos);
  Flush(Output);
  Pos3 := TTextRec(Output).BufPos;
  WriteLn('after flush ', Pos3);
  Flush(Output);
  FillChar(Buf, SizeOf(Buf), '.');
  SetTextBuf(Output, Buf);
  Write('xyz');
  S := Shown(@Buf[0], 8);
  WriteLn;
  WriteLn('buffer <', S, '> size ', TTextRec(Output).BufSize, ' ours ', TTextRec(Output).BufPtr = PAnsiChar(@Buf));
  WriteLn('then <', Shown(@Buf[0], 8), '>');
  Flush(Output);
  FillChar(Small, SizeOf(Small), '.');
  SetTextBuf(Output, Small);
  Write('0123456789', '0123456789', 'ABCDEFGHIJ', 'abcdefghij');
  Pos1 := TTextRec(Output).BufPos;
  S := Shown(@Small[0], 16);
  WriteLn;
  WriteLn('small ', Pos1, ' <', S, '>');
  Flush(Output);
  Write(ErrOutput, 'err');
  WriteLn(ErrOutput);
  WriteLn('errors ', TTextRec(ErrOutput).BufSize, ' ', TTextRec(ErrOutput).Mode = fmOutput);
  for I := 1 to 3 do
    Write(I, ' ');
  WriteLn('end ', TTextRec(Output).BufPos);
end.

(* Output:
abc
positions 3 5 mode TRUE size 128
in the statement 56
after flush 0
xyz
buffer <xyz.....> size 256 ours TRUE
then <xyz#13#10buf>
01234567890123456789ABCDEFGHIJabcdefghij
small 8 <cdefghijEFGHIJab>
errors 128 TRUE
1 2 3 end 11
*)
