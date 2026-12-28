program UndeclaredSystemResults;

{ System functions' calls of a name no scope declares, of its index and of its dereference given to an enumeration,
  after its E2003: dcc64 37.0 types each call of the name as it types an Integer's (E := Eof(Foo) E2008 then E2010 'TE'
  and 'Boolean', E := Ptr(Foo) 'Pointer', E := StringOfChar(Foo, 2) E2250 then 'string'; E := Sqr(Foo) and E :=
  Concat(Foo, S) nothing), of its index as in error (E := Eof(Foo[1]) 'Boolean', E := UpCase(Foo[1]) E2250 then
  'AnsiChar', E := Length(Foo[1]) 'Length'). The errors stand more than 10 columns apart, so that dcc64's flood control
  leaves none out (TO-DO-PAS "Native Pascal: System Routines' Errors After an Undeclared Name, as dcc64"). Written for
  these checks; the lines are dcc64 37.0's. }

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
  E := Length(Foo              )              ;
  E := Copy(Foo                            , 1              , 2)              ;
  E := Copy(S              , Foo                            , 2)              ;
  E := Pos(Foo                            , S)              ;
  E := UpCase(Foo              )              ;
  E := Abs(Foo              )              ;
  E := Sqr(Foo              )              ;
  E := Sqrt(Foo              )              ;
  E := Round(Foo              )              ;
  E := Chr(Foo              )              ;
  E := Odd(Foo              )              ;
  E := Ord(Foo              )              ;
  E := Succ(Foo              )              ;
  E := Hi(Foo              )              ;
  E := High(Foo              )              ;
  E := SizeOf(Foo              )              ;
  E := Swap(Foo              )              ;
  E := Assigned(Foo              )              ;
  E := Concat(Foo                            , S)              ;
  E := Concat(S              , Foo              )              ;
  E := Eof(Foo              )              ;
  E := Eoln(Foo              )              ;
  E := SeekEof(Foo              )              ;
  E := Ptr(Foo              )              ;
  E := Addr(Foo              )              ;
  E := TypeInfo(Foo              )              ;
  E := TypeOf(Foo              )              ;
  E := Default(Foo              )              ;
  E := IsManagedType(Foo              )              ;
  E := HasWeakRef(Foo              )              ;
  E := GetTypeKind(Foo              )              ;
  E := AtomicIncrement(Foo              )              ;
  E := AtomicExchange(Foo                            , 1)              ;
  E := StringOfChar(Foo                            , 2)              ;
  E := Pos(S              , Foo              )              ;
  E := Length(Foo              [1])              ;
  E := Copy(Foo              [1]              , 1              , 2)              ;
  E := Ord(Foo              [1])              ;
  E := Abs(Foo              [1])              ;
  E := Chr(Foo              [1])              ;
  E := Eof(Foo              [1])              ;
  E := Concat(Foo              [1]              , S)              ;
  E := UpCase(Foo              [1])              ;
  E := Pos(Foo              [1]              , S)              ;
  E := High(Foo              [1])              ;
  E := SizeOf(Foo              [1])              ;
  E := Assigned(Foo              [1])              ;
  E := Succ(Foo              [1])              ;
  E := Round(Foo              [1])              ;
  E := Sqrt(Foo              [1])              ;
  E := Sqr(Foo              [1])              ;
  E := Odd(Foo              [1])              ;
  E := Swap(Foo              [1])              ;
end.
