program TextFileOwnFunctions;
{ A text file's InOutFunc, FlushFunc and CloseFunc that a program sets beside System's OpenFunc, called as dcc64 37.0
  calls them (TO-DO-PAS "Native Pascal: A Text File's Own InOutFunc and FlushFunc Called Beside System's OpenFunc, as
  dcc64"): FlushFunc at the end of each Write and WriteLn; InOutFunc when the buffer is full, in the middle of a Write
  too, at Flush and at Close, however much the buffer holds, and for reading when the buffer is used up, at the file's
  end leaving none; CloseFunc at Close, the file's Mode as it leaves it, a Rewrite after it closing the file by it
  again; an I/O error a function gives, and Close leaving the file open after an InOutFunc's error. Each function calls
  System's, saved, and writes what it was given; a function writes to Output in the middle of a Write to the file.
  Written for these checks. }
{$APPTYPE CONSOLE}
{$I-}
type
  TIO = function(var F: TTextRec): Integer;
var
  Flushes, InOuts, Ins: Integer;
  Quiet: Boolean;
  SavedInOut, SavedFlush, SavedIn, SavedClose: Pointer;
  F, G: Text;
  S, Name: string;
  I: Integer;

function MyFlush(var T: TTextRec): Integer;
begin
  Inc(Flushes);
  if not Quiet then
    Writeln(' flush at ', T.BufPos);
  Result := TIO(SavedFlush)(T);
end;

function MyInOut(var T: TTextRec): Integer;
begin
  Inc(InOuts);
  Writeln(' inout at ', T.BufPos);
  Result := TIO(SavedInOut)(T);
end;

function MyIn(var T: TTextRec): Integer;
begin
  Inc(Ins);
  Writeln(' in at ', T.BufPos, ' ', T.BufEnd);
  Result := TIO(SavedIn)(T);
  Writeln(' in gave ', Result, ' ', T.BufPos, ' ', T.BufEnd);
end;

function MyClose(var T: TTextRec): Integer;
begin
  Writeln(' close at mode ', T.Mode - fmClosed);
  Result := TIO(SavedClose)(T);
  Writeln(' close gave ', Result, ', mode ', T.Mode - fmClosed);
end;

function NoClose(var T: TTextRec): Integer;
begin
  Writeln(' own close at mode ', T.Mode - fmClosed);
  Result := 0;
end;

function Fails(var T: TTextRec): Integer;
begin
  Writeln(' failing at ', T.BufPos);
  Result := 99;
end;

begin
  Name := ParamStr(0) + '.txt';
  AssignFile(F, Name);
  Rewrite(F);
  SavedFlush := TTextRec(F).FlushFunc;
  SavedInOut := TTextRec(F).InOutFunc;
  TTextRec(F).FlushFunc := @MyFlush;
  TTextRec(F).InOutFunc := @MyInOut;
  Writeln('write abc');
  Write(F, 'abc');
  Writeln('writeln');
  Writeln(F);
  Writeln('write 200, one at a time');
  Quiet := True;
  for I := 1 to 200 do
    Write(F, 'x');
  Quiet := False;
  Writeln('flushes ', Flushes);
  Writeln('write 200 at once');
  Write(F, StringOfChar('y', 200));
  Writeln('flush');
  Flush(F);
  Writeln('close');
  CloseFile(F);
  Writeln('flushes ', Flushes, ' inouts ', InOuts, ' io ', IOResult);
  Writeln('reset');
  AssignFile(G, Name);
  Reset(G);
  SavedIn := TTextRec(G).InOutFunc;
  TTextRec(G).InOutFunc := @MyIn;
  Writeln('readln');
  Readln(G, S);
  Writeln('read ', S);
  Readln(G, S);
  Writeln('read ', Length(S));
  Writeln('eof');
  Writeln('eof ', Eof(G));
  CloseFile(G);
  Writeln('ins ', Ins, ' io ', IOResult);
  Rewrite(F);
  SavedClose := TTextRec(F).CloseFunc;
  TTextRec(F).CloseFunc := @MyClose;
  Writeln('close');
  CloseFile(F);
  Writeln('io ', IOResult, ' mode ', TTextRec(F).Mode - fmClosed);
  Rewrite(F);
  TTextRec(F).CloseFunc := @NoClose;
  Writeln('close by a CloseFunc that leaves it open');
  CloseFile(F);
  Writeln('io ', IOResult, ' mode ', TTextRec(F).Mode - fmClosed);
  Writeln('rewrite');
  Rewrite(F);
  Writeln('io ', IOResult, ' mode ', TTextRec(F).Mode - fmClosed);
  AssignFile(F, Name + '2');
  Rewrite(F);
  Writeln('another file: io ', IOResult, ' mode ', TTextRec(F).Mode - fmClosed);
  TTextRec(F).FlushFunc := @Fails;
  Write(F, 'abc');
  Writeln('io after a failing FlushFunc ', IOResult);
  TTextRec(F).InOutFunc := @Fails;
  Flush(F);
  Writeln('io after a failing InOutFunc ', IOResult);
  CloseFile(F);
  Writeln('io after close ', IOResult, ' mode ', TTextRec(F).Mode - fmClosed);
  Writeln('done');
end.

(* Output:
write abc
 flush at 3
writeln
 flush at 5
write 200, one at a time
 inout at 128
flushes 202
write 200 at once
 inout at 128
 inout at 128
 flush at 21
flush
 inout at 21
close
 inout at 0
flushes 203 inouts 5 io 0
reset
readln
 in at 0 0
 in gave 0 0 128
read abc
 in at 128 128
 in gave 0 0 128
 in at 128 128
 in gave 0 0 128
 in at 128 128
 in gave 0 0 21
 in at 21 21
 in gave 0 0 0
read 400
eof
eof  in at 1 1
 in gave 0 0 0
TRUE
ins 6 io 0
close
 close at mode 2
 close gave 0, mode 0
io 0 mode 0
close by a CloseFunc that leaves it open
 own close at mode 2
io 0 mode 2
rewrite
 own close at mode 2
io 32 mode 0
another file: io 0 mode 2
 failing at 3
io after a failing FlushFunc 99
 failing at 3
io after a failing InOutFunc 99
 failing at 3
io after close 99 mode 2
done
*)
