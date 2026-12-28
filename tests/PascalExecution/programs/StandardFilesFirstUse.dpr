program StandardFilesFirstUse;
{ Input, Output and ErrOutput opened at their first use, as dcc64 37.0 opens them (TO-DO-PAS "Native Pascal: The Standard
  Files Opened on First Use, as dcc64"): closed until then, without a buffer or functions; Flush, a Write of nothing,
  SetTextBuf (whose buffer the opening keeps) and SetTextCodePage (whose code page it keeps) leave them closed; the first
  character written opens Output or ErrOutput, Eof and Eoln open Input. Closing Input never opened does nothing, Output
  and ErrOutput never opened are I/O error 103; closing one that is open leaves it open, and Rewrite and Reset after it
  open it again. Each state is taken first and written at the end. Written for these checks. }
{$APPTYPE CONSOLE}
{$I-}
type
  TState = record
    Mode: Word;
    BufSize: Cardinal;
    BufNil, OpenNil, InOutNil, FlushNil, CloseNil: Boolean;
    CodePage: Word;
    IO: Integer;
  end;
var
  States: array[0..40] of TState;
  Labels: array[0..40] of string;
  Count: Integer;
  Buf: array[0..63] of AnsiChar;

procedure Take(const What: string; var F: Text);
begin
  with States[Count] do
  begin
    IO := IOResult;
    Mode := TTextRec(F).Mode;
    BufSize := TTextRec(F).BufSize;
    BufNil := TTextRec(F).BufPtr = nil;
    OpenNil := TTextRec(F).OpenFunc = nil;
    InOutNil := TTextRec(F).InOutFunc = nil;
    FlushNil := TTextRec(F).FlushFunc = nil;
    CloseNil := TTextRec(F).CloseFunc = nil;
    CodePage := TTextRec(F).CodePage;
  end;
  Labels[Count] := What;
  Inc(Count);
end;

function ModeName(Mode: Word): string;
begin
  case Mode of
    fmClosed: Result := 'closed';
    fmInput: Result := 'input';
    fmOutput: Result := 'output';
  else
    Result := 'other';
  end;
end;

procedure Show;
var
  I: Integer;
begin
  for I := 0 to Count - 1 do
    with States[I] do
      Writeln(Labels[I], ': ', ModeName(Mode), ' io ', IO, ' bufsize ', BufSize, ' no buffer ', BufNil, ' no functions ',
        OpenNil, ' ', InOutNil, ' ', FlushNil, ' ', CloseNil);
end;

begin
  Count := 0;
  Take('Input at the start', Input);
  Take('Output at the start', Output);
  Take('ErrOutput at the start', ErrOutput);
  Flush(Output);
  Take('Output after Flush', Output);
  Write('');
  Take('Output after Write of nothing', Output);
  Write(Output, '');
  Take('Output after Write(Output) of nothing', Output);
  Write(ErrOutput, '':0);
  Take('ErrOutput after Write of width 0', ErrOutput);
  SetTextBuf(Output, Buf);
  Take('Output after SetTextBuf', Output);
  SetTextCodePage(ErrOutput, 1250);
  Take('ErrOutput after SetTextCodePage', ErrOutput);
  Close(Input);
  Take('Input after Close', Input);
  Close(ErrOutput);
  Take('ErrOutput after Close', ErrOutput);
  Write(ErrOutput, '':2);
  Take('ErrOutput after Write of width 2', ErrOutput);
  States[Count - 1].IO := TTextRec(ErrOutput).CodePage;
  Labels[Count - 1] := Labels[Count - 1] + ' (code page as io)';
  Take('Input after Output and ErrOutput used', Input);
  Eoln(Input);
  Take('Input after Eoln', Input);
  Close(Input);
  Take('Input after Close of the open one', Input);
  Write(Output, 5);
  Take('Output after Write(Output, 5)', Output);
  Close(Output);
  Take('Output after Close of the open one', Output);
  Writeln(' written after Close');
  Take('Output after Writeln', Output);
  Close(ErrOutput);
  Take('ErrOutput after Close of the open one', ErrOutput);
  Rewrite(Output);
  Take('Output after Rewrite', Output);
  Reset(Input);
  Take('Input after Reset', Input);
  Show;
end.

(* Input:
first line
*)

(* Output:
5 written after Close
Input at the start: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Output at the start: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
ErrOutput at the start: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Output after Flush: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Output after Write of nothing: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Output after Write(Output) of nothing: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
ErrOutput after Write of width 0: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Output after SetTextBuf: closed io 0 bufsize 64 no buffer FALSE no functions TRUE TRUE TRUE TRUE
ErrOutput after SetTextCodePage: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Input after Close: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
ErrOutput after Close: closed io 103 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
ErrOutput after Write of width 2 (code page as io): output io 1250 bufsize 128 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Input after Output and ErrOutput used: closed io 0 bufsize 0 no buffer TRUE no functions TRUE TRUE TRUE TRUE
Input after Eoln: input io 0 bufsize 128 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Input after Close of the open one: input io 0 bufsize 128 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Output after Write(Output, 5): output io 0 bufsize 64 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Output after Close of the open one: output io 0 bufsize 64 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Output after Writeln: output io 0 bufsize 64 no buffer FALSE no functions FALSE FALSE FALSE FALSE
ErrOutput after Close of the open one: output io 0 bufsize 128 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Output after Rewrite: output io 0 bufsize 64 no buffer FALSE no functions FALSE FALSE FALSE FALSE
Input after Reset: input io 0 bufsize 128 no buffer FALSE no functions FALSE FALSE FALSE FALSE
*)
