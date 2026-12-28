program TypedFiles;
{ Typed and untyped files (TO-DO-PAS "Native Pascal: Text Files, Read and ReadLn"), as Delphi's: Write and Read of a
  file of T, each value one element; Seek, FilePos, FileSize and Eof in elements; Reset of a typed file opened for
  reading and writing (FileMode 2), an element written over; BlockRead and BlockWrite of an untyped file in records of
  the size Reset and Rewrite give (128 bytes where they give none), the count done given back, and without it an error
  where fewer are done. }
type
  TPoint = record
    X, Y: Integer;
  end;

var
  P: file of TPoint;
  N: file of Integer;
  B: file;
  Point: TPoint;
  Name: string;
  I, Value, Done: Integer;
  Buffer: array[0..255] of Byte;

begin
  Name := ParamStr(0) + '.dat';
  AssignFile(P, Name);
  Rewrite(P);
  for I := 1 to 4 do
  begin
    Point.X := I;
    Point.Y := I * I;
    Write(P, Point);
  end;
  WriteLn('Size ', FileSize(P), ' at ', FilePos(P), ' ', Eof(P));
  Seek(P, 1);
  Read(P, Point);
  WriteLn(Point.X, ',', Point.Y, ' then at ', FilePos(P));
  Point.Y := -1;
  Write(P, Point);
  CloseFile(P);

  Reset(P);
  while not Eof(P) do
  begin
    Read(P, Point);
    Write(' ', Point.X, ':', Point.Y);
  end;
  WriteLn;
  CloseFile(P);

  AssignFile(N, Name);
  Reset(N);
  WriteLn('As integers: ', FileSize(N));
  Seek(N, 5);
  Read(N, Value);
  WriteLn('The sixth: ', Value);
  CloseFile(N);

  AssignFile(B, Name);
  Reset(B, 4);
  BlockRead(B, Buffer, 3, Done);
  WriteLn('Read ', Done, ' records of 4 bytes: ', Buffer[0], ' ', Buffer[4], ' ', Buffer[8]);
  WriteLn('Size ', FileSize(B), ' at ', FilePos(B));
  BlockRead(B, Buffer, 100, Done);
  WriteLn('Then ', Done, ', ', Eof(B));
  CloseFile(B);

  Rewrite(B, 1);
  for I := 0 to 9 do
    Buffer[I] := I * 3;
  BlockWrite(B, Buffer, 10);
  WriteLn('Wrote ', FileSize(B), ' bytes');
  CloseFile(B);
  Reset(B);
  BlockRead(B, Buffer, 1, Done);
  WriteLn('Records of 128 bytes: ', Done, ' read');
  {$I-}
  BlockRead(B, Buffer, 1);
  WriteLn('Without the count: ', IOResult);
  {$I+}
  CloseFile(B);
  Reset(B, 1);
  BlockRead(B, Buffer, 10);
  WriteLn(Buffer[1], ' ', Buffer[9]);
  CloseFile(B);
  Erase(B);
end.

(* Output:
Size 4 at 4 TRUE
2,4 then at 2
 1:1 2:4 2:-1 4:16
As integers: 8
The sixth: -1
Read 3 records of 4 bytes: 1 1 2
Size 8 at 3
Then 5, TRUE
Wrote 10 bytes
Records of 128 bytes: 0 read
Without the count: 100
3 27
*)
