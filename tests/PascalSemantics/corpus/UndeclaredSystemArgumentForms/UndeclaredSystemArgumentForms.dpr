program UndeclaredSystemArgumentForms;

{ A name no scope declares, its call, it in parentheses, its index and its dereference given to System routines, after
  its E2003: dcc64 37.0 takes the name and its call as an Integer's variable, in parentheses as an Integer's value
  (Inc((Foo)) E2064, FillChar((Foo), 2, 0) E2197), its index and its dereference as in error (Length(Foo[1]) no E2008,
  still 'Length'; Length(Foo^) E2017, then E2010 'Integer' and 'Length'; UpCase(Foo[1]) E2250). The errors stand more
  than 10 columns apart, so that dcc64's flood control leaves none out (TO-DO-PAS "Native Pascal: System Routines' Errors
  After an Undeclared Name, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }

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
  I := Length((Foo              ))              ;
  I := Length(Foo              [1])              ;
  I := Length(Foo              (1))              ;
  I := Length(Foo              ^)              ;
  I := Length(Foo               + 1)              ;
  I := Length(-Foo              )              ;
  I := Length(not Foo              )              ;
  S := Copy((Foo              )              , 1              , 2)              ;
  S := Copy(Foo              [1]              , 1              , 2)              ;
  S := Copy(Foo              (1)              , 1              , 2)              ;
  I := Pos((Foo              )              , S)              ;
  I := Pos(Foo              [1]              , S)              ;
  C := UpCase((Foo              ))              ;
  C := UpCase(Foo              (1))              ;
  SetLength((Foo              )              , 2)              ;
  SetLength(Foo              [1]              , 2)              ;
  SetLength(Foo              (1)              , 2)              ;
  Inc((Foo              ))              ;
  Inc(Foo              [1])              ;
  Inc(Foo              (1))              ;
  Str(I              , (Foo              ))              ;
  Str(I              , Foo              [1])              ;
  Str(I              , Foo              (1))              ;
  Delete((Foo              )              , 1              , 1)              ;
  Delete(Foo              [1]              , 1              , 1)              ;
  Delete(Foo              (1)              , 1              , 1)              ;
  Insert(S              , (Foo              )              , 1)              ;
  Insert(S              , Foo              (1)              , 1)              ;
  Val(S              , (Foo              )              , I)              ;
  Val(S              , Foo              (1)              , I)              ;
  B := Eof((Foo              ))              ;
  Reset((Foo              ))              ;
  Reset(Foo              (1))              ;
  FillChar((Foo              )              , 2              , 0)              ;
  FillChar(Foo              (1)              , 2              , 0)              ;
  Move(Buf              , (Foo              )              , 1)              ;
  GetMem((Foo              )              , 2)              ;
  Dispose(Foo              (1))              ;
  Initialize((Foo              ))              ;
  Initialize(Foo              (1))              ;
  Assert((Foo              ))              ;
  UniqueString((Foo              ))              ;
  UniqueString(Foo              (1))              ;
  S := Concat(S              , (Foo              ))              ;
  S := Concat(S              , Foo              (1))              ;
  I := Pos(S              , (Foo              ))              ;
  B := Assigned((Foo              ))              ;
  B := Assigned(Foo              (1))              ;
  P := TypeInfo((Foo              ))              ;
  P := TypeOf(Foo              (1))              ;
  I := Default((Foo              ))              ;
  I := SizeOf((Foo              ))              ;
  I := High((Foo              ))              ;
  I := Ord(Foo              (1))              ;
  I := Abs((Foo              ))              ;
  I := Abs(Foo              (1))              ;
  S := StringOfChar((Foo              )              , 2)              ;
end.
