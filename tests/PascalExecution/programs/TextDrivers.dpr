program TextDrivers;
{ Text file device drivers (TO-DO-PAS "Native Pascal: Text Files' Device Drivers"): a text file whose OpenFunc a program
  set, as Vcl.Printers' AssignPrn sets it, opened by Rewrite, Reset and Append through it, which sets the other three:
  InOutFunc when its buffer is full, by Flush and before CloseFile's CloseFunc, and to fill it for Read; FlushFunc at the end
  of each Write and WriteLn; the program's data in UserData, its buffer TTextRec's own; a line ended by LF alone where
  Flags asks for no CR; a function's error code IOResult's. }
{$APPTYPE CONSOLE}
{$I-}

type
  { What the driver keeps in UserData: 32 bytes. }
  TSink = record
    Outputs, Flushes, Closes, Fills, Failing: Integer;
    Reserved: array[0..2] of Integer;
  end;

var
  Log: string;
  Source: string;
  SourcePos: Integer;

procedure Note(const S: string);
begin
  Log := Log + S;
end;

function Sink(var F: TTextRec): Integer;
var
  I: Integer;
begin
  Note('[');
  I := 0;
  while I < Integer(F.BufPos) do
  begin
    if F.BufPtr[I] = #13 then
      Note('\r')
    else if F.BufPtr[I] = #10 then
      Note('\n')
    else
      Note(Char(F.BufPtr[I]));
    Inc(I);
  end;
  Note(']');
  F.BufPos := 0;
  Inc(TSink(F.UserData).Outputs);
  Result := 0;
end;

function SinkFlush(var F: TTextRec): Integer;
begin
  Note('{' + Chr(Ord('0') + Integer(F.BufPos)) + '}');
  Inc(TSink(F.UserData).Flushes);
  Result := TSink(F.UserData).Failing;
end;

function SinkClose(var F: TTextRec): Integer;
begin
  Note('<close>');
  Inc(TSink(F.UserData).Closes);
  F.Mode := fmClosed;
  Result := 0;
end;

function SourceFill(var F: TTextRec): Integer;
var
  Count: Integer;
begin
  Count := 0;
  while (Count < 4) and (SourcePos <= Length(Source)) do
  begin
    F.BufPtr[Count] := AnsiChar(Source[SourcePos]);
    Inc(Count);
    Inc(SourcePos);
  end;
  F.BufPos := 0;
  F.BufEnd := Count;
  Inc(TSink(F.UserData).Fills);
  Result := 0;
end;

function Ignore(var F: TTextRec): Integer;
begin
  Result := 0;
end;

function DeviceOpen(var F: TTextRec): Integer;
begin
  with F, TSink(UserData) do
  begin
    if Mode = fmInput then
    begin
      Note('<open input>');
      InOutFunc := @SourceFill;
      FlushFunc := @Ignore;
      CloseFunc := @SinkClose;
    end
    else
    begin
      if Mode = fmInOut then
        Note('<open append>')
      else
        Note('<open output>');
      Mode := fmOutput;
      InOutFunc := @Sink;
      FlushFunc := @SinkFlush;
      CloseFunc := @SinkClose;
    end;
    Result := 0;
  end;
end;

function FailingOpen(var F: TTextRec): Integer;
begin
  Note('<refused>');
  Result := 5;
end;

{ As Vcl.Printers' AssignPrn: the record cleared, closed, its buffer its own (8 bytes of it, so that it fills), its
  open function the program's. }
procedure AssignDevice(var F: Text; CRLF: Boolean);
begin
  with TTextRec(F) do
  begin
    FillChar(F, SizeOf(F), 0);
    Mode := fmClosed;
    BufSize := 8;
    BufPtr := @Buffer;
    OpenFunc := @DeviceOpen;
    if CRLF then
      Flags := 1;
  end;
end;

procedure Show(const Title: string);
begin
  WriteLn(Title, ': ', Log);
  Log := '';
end;

var
  F, G: Text;
  S: string;
  N: Integer;
begin
  AssignDevice(F, False);
  Rewrite(F);
  Show('rewrite');
  Write(F, 'abc');
  Show('write');
  WriteLn(F, 'defghij');
  Show('writeln');
  Write(F, 'x', 42, ' ', True);
  Show('values');
  Flush(F);
  Show('flush');
  WriteLn(F, 'last');
  CloseFile(F);
  Show('close');
  with TSink(TTextRec(F).UserData) do
    WriteLn('outputs ', Outputs, ' flushes ', Flushes, ' closes ', Closes, ' IOResult ', IOResult);

  AssignDevice(F, True);
  Append(F);
  WriteLn(F, 'crlf');
  CloseFile(F);
  Show('append');

  AssignDevice(F, False);
  Rewrite(F);
  TSink(TTextRec(F).UserData).Failing := 42;
  Write(F, 'q');
  N := IOResult;
  Show('failing flush');
  WriteLn('IOResult ', N, ' then ', IOResult);
  TSink(TTextRec(F).UserData).Failing := 0;
  CloseFile(F);
  Show('closed');

  AssignDevice(G, False);
  TTextRec(G).OpenFunc := @FailingOpen;
  Rewrite(G);
  N := IOResult;
  Show('refused');
  WriteLn('IOResult ', N);

  Source := 'one two' + #13#10 + 'three' + #13#10;
  SourcePos := 1;
  AssignDevice(F, False);
  Reset(F);
  ReadLn(F, S);
  WriteLn('read [', S, ']');
  Read(F, S);
  WriteLn('read [', S, '] eof ', Eof(F));
  CloseFile(F);
  Show('reset');
  with TSink(TTextRec(F).UserData) do
    WriteLn('fills ', Fills, ' closes ', Closes, ' IOResult ', IOResult);
end.

(* Output:
rewrite: <open output>
write: {3}
writeln: [abcdefgh]{3}
values: [ij\nx42 T]{3}
flush: [RUE]
close: {5}[last\n]<close>
outputs 4 flushes 4 closes 1 IOResult 0
append: <open append>{6}[crlf\r\n]<close>
failing flush: <open output>{1}
IOResult 42 then 0
closed: [q]<close>
refused: <refused>
IOResult 5
read [one two]
read [three] eof FALSE
reset: <open input><close>
fills 4 closes 1 IOResult 0
*)
