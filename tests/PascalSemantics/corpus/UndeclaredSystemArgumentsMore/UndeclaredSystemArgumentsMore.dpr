program UndeclaredSystemArgumentsMore;

{ A name no scope declares given to the System routines that move memory, convert, write, read and work on files, after
  its E2003, and Length's, UpCase's, Pos's, Concat's and Copy's calls of it in other places: dcc64 37.0 checks it as an
  Integer's variable (Str(I, Foo) E2008 twice, GetMem(Foo, 2), Reset(Foo), Assert(Foo) E2008, UniqueString(Foo) E2250,
  Initialize(Foo) H2243, Val(S, Foo, Foo) nothing), types Length's call of an argument it refuses 'Length' (S :=
  Length(Foo) E2010 'string' and 'Length', Length(Foo); E2014 naming it, WriteLn(Length(Foo)) nothing more) and UpCase's
  after its E2250 an AnsiChar. The errors stand more than 10 columns apart, so that dcc64's flood control leaves none out
  (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64"). Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (ea, eb, ec);
  TS = set of TE;

var
  I, J: Integer;
  S: string;
  C: Char;
  B: Boolean;
  D: Double;
  E: TE;
  Es: TS;
  P: Pointer;
  PC: PChar;
  A: TArray<Integer>;
  F: file;
  T: Text;
  Buf: array[0..9] of Byte;
  V: Variant;
  SS: ShortString;
  AStr: AnsiString;
  WS: WideString;
  PA: PAnsiChar;
  AC: AnsiChar;

begin
  I := Foo;
  Str(Foo                            , S)              ;
  Str(I              , Foo              )              ;
  Val(Foo                            , I              , I)              ;
  Val(S              , Foo                            , I)              ;
  Val(S              , I              , Foo              )              ;
  New(Foo              )              ;
  Dispose(Foo              )              ;
  GetMem(Foo                            , 2)              ;
  GetMem(P              , Foo              )              ;
  FreeMem(Foo              )              ;
  FreeMem(P              , Foo              )              ;
  ReallocMem(Foo                            , 2)              ;
  ReallocMem(P              , Foo              )              ;
  Initialize(Foo              )              ;
  Finalize(Foo              )              ;
  Finalize(S              , Foo              )              ;
  Halt(Foo              )              ;
  RunError(Foo              )              ;
  Assert(Foo              )              ;
  Assert(B              , Foo              )              ;
  Write(Foo              )              ;
  WriteLn(Foo              )              ;
  WriteLn(Foo              :2)              ;
  WriteLn(I:Foo              )              ;
  Read(Foo              )              ;
  ReadLn(Foo              )              ;
  Write(T              , Foo              )              ;
  WriteLn(Foo                            , I)              ;
  AssignFile(Foo                            , S)              ;
  AssignFile(T              , Foo              )              ;
  Assign(Foo                            , S)              ;
  Reset(Foo              )              ;
  Rewrite(Foo              )              ;
  Append(Foo              )              ;
  Close(Foo              )              ;
  CloseFile(Foo              )              ;
  Erase(Foo              )              ;
  Rename(Foo                            , S)              ;
  Rename(T              , Foo              )              ;
  Seek(Foo                            , 1)              ;
  Seek(F              , Foo              )              ;
  BlockRead(Foo                            , Buf              , 1)              ;
  BlockRead(F              , Foo                            , 1)              ;
  BlockRead(F              , Buf              , Foo              )              ;
  BlockRead(F              , Buf              , 1              , Foo              )              ;
  BlockWrite(Foo                            , Buf              , 1)              ;
  BlockWrite(F              , Foo                            , 1)              ;
  BlockWrite(F              , Buf              , Foo              )              ;
  Truncate(Foo              )              ;
  SetTextBuf(Foo                            , Buf)              ;
  SetTextBuf(T              , Foo              )              ;
  SetTextBuf(T              , Buf              , Foo              )              ;
  GetDir(Foo                            , S)              ;
  GetDir(0              , Foo              )              ;
  SetString(Foo                            , PC              , 2)              ;
  SetString(S              , Foo                            , 2)              ;
  SetString(S              , PC              , Foo              )              ;
  UniqueString(Foo              )              ;
  S := Length(Foo              )              ;
  WriteLn(Length(Foo              ))              ;
  if Length(Foo              ) = 0 then;
  I := Length(Foo              ) + 1;
  B := Length(Foo              ) = 0;
  Length(Foo              )              ;
  I := UpCase(Foo              )              ;
  S := UpCase(Foo              )              ;
  WriteLn(UpCase(Foo              ))              ;
  UpCase(Foo              )              ;
  S := Pos(Foo                            , S)              ;
  S := Concat(Foo                            , 'a')              ;
  I := Concat(Foo                            , S)              ;
  WriteLn(Concat(Foo                            , S))              ;
  I := Copy(Foo                            , 1              , 2)              ;
  WriteLn(Copy(Foo                            , 1              , 2))              ;
  S := Chr(Foo              )              ;
end.
