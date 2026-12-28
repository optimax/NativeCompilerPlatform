program UndeclaredSystemArguments;

{ A name no scope declares given to each System routine that checks its arguments, in each argument's place, after its
  E2003: dcc64 37.0 checks it as an Integer's variable (Length(Foo), Copy(Foo, 1, 2), Eof(Foo) E2008, UpCase(Foo) E2250
  and then an AnsiChar, Copy(S, Foo, 2) and Inc(Foo) nothing), but as in error where it takes it so (Pos(S, Foo) E2250
  with no E2008, Concat(S, Foo) the warning alone, Sqr(Foo) and the atomic routines nothing), and types Length's call of
  an argument it refuses 'Length' (I := Length(Foo) E2010 'Integer' and 'Length'). The errors stand more than 10 columns
  apart, so that dcc64's flood control leaves none out (TO-DO-PAS "Native Pascal: System Routines' Errors After an
  Undeclared Name, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }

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
  I := Length(Foo              )              ;
  S := Copy(Foo                            , 1              , 2)              ;
  S := Copy(S              , Foo                            , 2)              ;
  S := Copy(S              , 1              , Foo              )              ;
  S := Copy(Foo              )              ;
  S := Copy(Foo                            , 1)              ;
  A := Copy(Foo                            , 1              , 2)              ;
  I := Pos(Foo                            , S)              ;
  I := Pos(S              , Foo              )              ;
  I := Pos('a'              , S              , Foo              )              ;
  I := Pos(Foo              )              ;
  C := UpCase(Foo              )              ;
  I := Abs(Foo              )              ;
  I := Sqr(Foo              )              ;
  D := Sqrt(Foo              )              ;
  D := Sin(Foo              )              ;
  D := Int(Foo              )              ;
  I := Round(Foo              )              ;
  I := Trunc(Foo              )              ;
  C := Chr(Foo              )              ;
  B := Odd(Foo              )              ;
  I := Ord(Foo              )              ;
  I := Succ(Foo              )              ;
  I := Pred(Foo              )              ;
  I := Hi(Foo              )              ;
  I := Lo(Foo              )              ;
  I := Low(Foo              )              ;
  I := High(Foo              )              ;
  I := SizeOf(Foo              )              ;
  I := Swap(Foo              )              ;
  B := Assigned(Foo              )              ;
  S := Concat(Foo                            , S)              ;
  S := Concat(S              , Foo              )              ;
  S := Concat(Foo              )              ;
  B := Eof(Foo              )              ;
  B := Eoln(Foo              )              ;
  I := FilePos(Foo              )              ;
  I := FileSize(Foo              )              ;
  B := SeekEof(Foo              )              ;
  B := SeekEoln(Foo              )              ;
  P := Ptr(Foo              )              ;
  P := Addr(Foo              )              ;
  P := TypeInfo(Foo              )              ;
  P := TypeOf(Foo              )              ;
  I := Default(Foo              )              ;
  B := IsManagedType(Foo              )              ;
  B := HasWeakRef(Foo              )              ;
  I := AtomicIncrement(Foo              )              ;
  I := AtomicIncrement(I              , Foo              )              ;
  I := AtomicDecrement(Foo              )              ;
  I := AtomicExchange(Foo                            , 1)              ;
  I := AtomicExchange(I              , Foo              )              ;
  I := AtomicCmpExchange(Foo                            , 1              , 2)              ;
  I := AtomicCmpExchange(I              , Foo                            , 2)              ;
  I := AtomicCmpExchange(I              , 1              , Foo              )              ;
  S := StringOfChar(Foo                            , 2)              ;
  S := StringOfChar('a'              , Foo              )              ;
  Inc(Foo              )              ;
  Dec(Foo              )              ;
  Inc(I              , Foo              )              ;
  Inc(Foo                            , 2)              ;
  Delete(Foo                            , 1              , 2)              ;
  Delete(S              , Foo                            , 2)              ;
  Delete(S              , 1              , Foo              )              ;
  Insert(Foo                            , S              , 1)              ;
  Insert(S              , Foo                            , 1)              ;
  Insert(S              , S              , Foo              )              ;
  SetLength(Foo                            , 2)              ;
  SetLength(S              , Foo              )              ;
  SetLength(A              , Foo              )              ;
  FillChar(Foo                            , 2              , 0)              ;
  FillChar(Buf              , Foo                            , 0)              ;
  FillChar(Buf              , 2              , Foo              )              ;
  Move(Foo                            , Buf              , 1)              ;
  Move(Buf              , Foo                            , 1)              ;
  Move(Buf              , Buf              , Foo              )              ;
end.
