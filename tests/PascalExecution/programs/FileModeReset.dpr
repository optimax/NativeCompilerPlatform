program FileModeReset;
{ Reset of a typed and an untyped file by FileMode (TO-DO-PAS "Native Pascal: A Typed File Reset With FileMode 0 Opened
  for Reading"), as dcc64 37.0's program runs it: FileMode's low two bits, 0 for reading, 1 for writing, 2 and 3 for
  both; a read of a file not open for reading 103, a typed file's Write where it is not open for writing 5, BlockWrite
  and Truncate 103; Seek, FilePos and FileSize in any open mode; Reset of a read-only file for writing 5; a text file's
  Reset whatever FileMode holds, its Rewrite and Append of a read-only file 5; BlockRead's count left as it was where
  the file is not open for reading. }

{$APPTYPE CONSOLE}
{$I-}

type
  TIntFile = file of Integer;

var
  Writable, ReadOnly: string;
  F, Never: TIntFile;
  U: file;
  T: Text;
  N, Code, Mode, Done: Integer;
  Buf: array[0..3] of Integer;

function SetFileAttributesW(Name: PChar; Attributes: Cardinal): LongBool; stdcall; external 'kernel32.dll';

procedure Show(const What: string);
begin
  Code := IOResult;
  Write(What, '=', Code, ' ');
end;

procedure Make(const Name: string; IsReadOnly: Boolean);
var
  G: TIntFile;
  J: Integer;
begin
  SetFileAttributesW(PChar(Name), $80);
  AssignFile(G, Name);
  Rewrite(G);
  for J := 1 to 4 do
    Write(G, J);
  CloseFile(G);
  if IsReadOnly then
    SetFileAttributesW(PChar(Name), 1);
end;

procedure Typed(const Name: string; IsReadOnly: Boolean);
begin
  Make(Name, IsReadOnly);
  AssignFile(F, Name);
  Reset(F); Show('reset');
  Read(F, N); Show('read'); Write('N=', N, ' ');
  Seek(F, 1); Show('seek');
  Write('pos=', FilePos(F), ' ');
  Show('pos');
  N := 7;
  Write(F, N); Show('write');
  Write('size=', FileSize(F), ' ');
  Show('size');
  Seek(F, 2); Show('seek2');
  Truncate(F); Show('trunc');
  Write('size=', FileSize(F), ' ');
  Show('size');
  Write('eof=', Eof(F), ' ');
  Show('eof');
  CloseFile(F); Show('close');
  WriteLn;
end;

procedure Untyped(const Name: string; IsReadOnly: Boolean);
begin
  Make(Name, IsReadOnly);
  AssignFile(U, Name);
  Reset(U, 4); Show('reset');
  Buf[0] := 9;
  Done := -1;
  BlockRead(U, Buf, 1, Done); Show('blockread'); Write('B=', Buf[0], ' done=', Done, ' ');
  Seek(U, 1); Show('seek');
  Done := -1;
  BlockWrite(U, Buf, 1, Done); Show('blockwrite'); Write('done=', Done, ' ');
  BlockWrite(U, Buf, 1); Show('blockwrite');
  Write('size=', FileSize(U), ' ');
  Show('size');
  Seek(U, 2); Show('seek2');
  Truncate(U); Show('trunc');
  Write('size=', FileSize(U), ' ');
  Show('size');
  CloseFile(U); Show('close');
  WriteLn;
end;

procedure TextFile(const Name: string; IsReadOnly: Boolean);
begin
  Make(Name, IsReadOnly);
  AssignFile(T, Name);
  Reset(T); Show('reset');
  CloseFile(T); Show('close');
  Rewrite(T); Show('rewrite');
  CloseFile(T); Show('close');
  Append(T); Show('append');
  CloseFile(T); Show('close');
  WriteLn;
end;

begin
  Writable := ParamStr(0) + '.dat';
  ReadOnly := ParamStr(0) + '.read-only.dat';
  for Mode := 0 to 3 do
  begin
    FileMode := Mode;
    WriteLn('FileMode ', Mode);
    Write('  typed writable: '); Typed(Writable, False);
    Write('  typed read-only: '); Typed(ReadOnly, True);
    Write('  untyped writable: '); Untyped(Writable, False);
    Write('  untyped read-only: '); Untyped(ReadOnly, True);
    Write('  text writable: '); TextFile(Writable, False);
    Write('  text read-only: '); TextFile(ReadOnly, True);
  end;
  FileMode := $40;
  WriteLn('FileMode $40');
  Write('  typed writable: '); Typed(Writable, False);
  FileMode := $42;
  WriteLn('FileMode $42');
  Write('  typed writable: '); Typed(Writable, False);
  FileMode := 2;
  Write('closed: ');
  Done := -1;
  BlockRead(U, Buf, 1, Done); Show('blockread'); Write('done=', Done, ' ');
  Done := -1;
  BlockWrite(U, Buf, 1, Done); Show('blockwrite'); Write('done=', Done, ' ');
  WriteLn;
  Write('never: ');
  Write(Never, N); Show('write');
  Read(Never, N); Show('read');
  WriteLn;
  SetFileAttributesW(PChar(ReadOnly), $80);
  AssignFile(F, Writable);
  Erase(F); Show('erase');
  AssignFile(F, ReadOnly);
  Erase(F); Show('erase');
  WriteLn;
end.

(* Output:
FileMode 0
  typed writable: reset=0 read=0 N=1 seek=0 pos=1 pos=0 write=5 size=4 size=0 seek2=0 trunc=103 size=4 size=0 eof=FALSE eof=0 close=0 
  typed read-only: reset=0 read=0 N=1 seek=0 pos=1 pos=0 write=5 size=4 size=0 seek2=0 trunc=103 size=4 size=0 eof=FALSE eof=0 close=0 
  untyped writable: reset=0 blockread=0 B=1 done=1 seek=0 blockwrite=103 done=-1 blockwrite=103 size=4 size=0 seek2=0 trunc=103 size=4 size=0 close=0 
  untyped read-only: reset=0 blockread=0 B=1 done=1 seek=0 blockwrite=103 done=-1 blockwrite=103 size=4 size=0 seek2=0 trunc=103 size=4 size=0 close=0 
  text writable: reset=0 close=0 rewrite=0 close=0 append=0 close=0 
  text read-only: reset=0 close=0 rewrite=5 close=103 append=5 close=103 
FileMode 1
  typed writable: reset=0 read=103 N=7 seek=0 pos=1 pos=0 write=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 eof=TRUE eof=0 close=0 
  typed read-only: reset=5 read=103 N=7 seek=103 pos=-1 pos=103 write=5 size=-1 size=103 seek2=103 trunc=103 size=-1 size=103 eof=TRUE eof=103 close=103 
  untyped writable: reset=0 blockread=103 B=9 done=-1 seek=0 blockwrite=0 done=1 blockwrite=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 close=0 
  untyped read-only: reset=5 blockread=103 B=9 done=-1 seek=103 blockwrite=103 done=-1 blockwrite=103 size=-1 size=103 seek2=103 trunc=103 size=-1 size=103 close=103 
  text writable: reset=0 close=0 rewrite=0 close=0 append=0 close=0 
  text read-only: reset=0 close=0 rewrite=5 close=103 append=5 close=103 
FileMode 2
  typed writable: reset=0 read=0 N=1 seek=0 pos=1 pos=0 write=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 eof=TRUE eof=0 close=0 
  typed read-only: reset=5 read=103 N=7 seek=103 pos=-1 pos=103 write=5 size=-1 size=103 seek2=103 trunc=103 size=-1 size=103 eof=TRUE eof=103 close=103 
  untyped writable: reset=0 blockread=0 B=1 done=1 seek=0 blockwrite=0 done=1 blockwrite=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 close=0 
  untyped read-only: reset=5 blockread=103 B=9 done=-1 seek=103 blockwrite=103 done=-1 blockwrite=103 size=-1 size=103 seek2=103 trunc=103 size=-1 size=103 close=103 
  text writable: reset=0 close=0 rewrite=0 close=0 append=0 close=0 
  text read-only: reset=0 close=0 rewrite=5 close=103 append=5 close=103 
FileMode 3
  typed writable: reset=0 read=0 N=1 seek=0 pos=1 pos=0 write=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 eof=TRUE eof=0 close=0 
  typed read-only: reset=5 read=103 N=7 seek=103 pos=-1 pos=103 write=5 size=-1 size=103 seek2=103 trunc=103 size=-1 size=103 eof=TRUE eof=103 close=103 
  untyped writable: reset=0 blockread=0 B=1 done=1 seek=0 blockwrite=0 done=1 blockwrite=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 close=0 
  untyped read-only: reset=5 blockread=103 B=9 done=-1 seek=103 blockwrite=103 done=-1 blockwrite=103 size=-1 size=103 seek2=103 trunc=103 size=-1 size=103 close=103 
  text writable: reset=0 close=0 rewrite=0 close=0 append=0 close=0 
  text read-only: reset=0 close=0 rewrite=5 close=103 append=5 close=103 
FileMode $40
  typed writable: reset=0 read=0 N=1 seek=0 pos=1 pos=0 write=5 size=4 size=0 seek2=0 trunc=103 size=4 size=0 eof=FALSE eof=0 close=0 
FileMode $42
  typed writable: reset=0 read=0 N=1 seek=0 pos=1 pos=0 write=0 size=4 size=0 seek2=0 trunc=0 size=2 size=0 eof=TRUE eof=0 close=0 
closed: blockread=103 done=-1 blockwrite=103 done=-1 
never: write=5 read=103 
erase=0 erase=0 
*)
