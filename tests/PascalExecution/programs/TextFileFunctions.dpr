program TextFileFunctions;
{ A text file's OpenFunc, InOutFunc, FlushFunc and CloseFunc, the standard files' too, which System sets to functions of
  its own, as dcc64 37.0's System does (TO-DO-PAS "Native Pascal: finally Parts Run Before a Crash Without SysUtils, and
  the Standard Files' InOutFunc and FlushFunc, as dcc64"): AssignFile sets OpenFunc, an open file all four; InOutFunc
  writes the buffer out of a file open for output, BufPos 0 after it, and fills it for one open for input, BufEnd the
  bytes it holds; FlushFunc of a file open for output that is not a character device, as the redirected console is not,
  leaves the buffer, and of one open for input does nothing; each gives 0 where it succeeds. }

{$APPTYPE CONSOLE}

type
  TFunc = function(var F: TTextRec): Integer;

var
  R1, R2, P1, P2, P3, P4: Integer;
  F: Text;
  S: string;

procedure Show(const What: string; var T: Text);
var
  Rec: TTextRec absolute T;
begin
  WriteLn(What, ': Mode ', Rec.Mode - fmClosed, ' Open ', Assigned(Rec.OpenFunc), ' InOut ', Assigned(Rec.InOutFunc),
    ' Flush ', Assigned(Rec.FlushFunc), ' Close ', Assigned(Rec.CloseFunc));
end;

function Call(Func: Pointer; var T: Text): Integer;
begin
  Result := TFunc(Func)(TTextRec(T));
end;

begin
  WriteLn('start');
  Write('held');
  P1 := TTextRec(Output).BufPos;
  R1 := Call(TTextRec(Output).FlushFunc, Output);
  P2 := TTextRec(Output).BufPos;
  Write('more');
  P3 := TTextRec(Output).BufPos;
  R2 := Call(TTextRec(Output).InOutFunc, Output);
  P4 := TTextRec(Output).BufPos;
  WriteLn;
  WriteLn(P1, ' ', R1, ' ', P2, ' ', P3, ' ', R2, ' ', P4);
  Show('Output', Output);
  WriteLn(ErrOutput, 'to ErrOutput');
  Show('ErrOutput', ErrOutput);
  ReadLn(S);
  WriteLn('read ', S);
  Show('Input', Input);
  WriteLn('Input FlushFunc ', Call(TTextRec(Input).FlushFunc, Input));

  AssignFile(F, ParamStr(0) + '.txt');
  Show('assigned', F);
  Rewrite(F);
  Show('rewritten', F);
  Write(F, 'line one');
  P1 := TTextRec(F).BufPos;
  R1 := Call(TTextRec(F).FlushFunc, F);
  P2 := TTextRec(F).BufPos;
  R2 := Call(TTextRec(F).InOutFunc, F);
  P3 := TTextRec(F).BufPos;
  WriteLn('written ', P1, ' ', R1, ' ', P2, ' ', R2, ' ', P3);
  WriteLn(F);
  Write(F, 'line two');
  CloseFile(F);
  Show('closed', F);
  Reset(F);
  Show('reset', F);
  P1 := TTextRec(F).BufEnd;
  R1 := Call(TTextRec(F).InOutFunc, F);
  WriteLn('filled ', P1, ' ', R1, ' ', TTextRec(F).BufPos, ' ', TTextRec(F).BufEnd);
  ReadLn(F, S);
  WriteLn('read ', S);
  WriteLn('FlushFunc ', Call(TTextRec(F).FlushFunc, F), ' BufPos ', TTextRec(F).BufPos);
  ReadLn(F, S);
  WriteLn('read ', S, ' ', Eof(F));
  CloseFile(F);
  Append(F);
  Show('appended', F);
  Write(F, '!');
  CloseFile(F);
  Reset(F);
  ReadLn(F, S);
  ReadLn(F, S);
  WriteLn('read ', S);
  CloseFile(F);
  Erase(F);
  WriteLn('done');
end.
(* Input:
first line
second line
*)
(* Output:
start
heldmore
11 0 11 15 0 0
Output: Mode 2 Open TRUE InOut TRUE Flush TRUE Close TRUE
ErrOutput: Mode 2 Open TRUE InOut TRUE Flush TRUE Close TRUE
read first line
Input: Mode 1 Open TRUE InOut TRUE Flush TRUE Close TRUE
Input FlushFunc 0
assigned: Mode 0 Open TRUE InOut FALSE Flush FALSE Close FALSE
rewritten: Mode 2 Open TRUE InOut TRUE Flush TRUE Close TRUE
written 8 0 8 0 0
closed: Mode 0 Open TRUE InOut TRUE Flush TRUE Close TRUE
reset: Mode 1 Open TRUE InOut TRUE Flush TRUE Close TRUE
filled 0 0 0 18
read line one
FlushFunc 0 BufPos 10
read line two TRUE
appended: Mode 2 Open TRUE InOut TRUE Flush TRUE Close TRUE
read line two!
done
*)
