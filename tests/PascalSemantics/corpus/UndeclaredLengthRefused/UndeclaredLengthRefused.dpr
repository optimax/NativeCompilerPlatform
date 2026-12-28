program UndeclaredLengthRefused;

{ Length's call of a name no scope declares, which it refuses, in other places, UpCase's after its E2250, and Concat's,
  Pos's and StringOfChar's calls of the name beside other arguments, after its E2003, as dcc64 37.0 reports them: Length's
  call of no type but 'Length', E2008 on an operator's right (1 + Length(Foo)), E2015 after - and not, E2008 given to an
  integer argument (Copy(S, Length(Foo), 2)), E2010 naming it where it is assigned, nothing more beside other operators,
  in Write, conditions, bounds and other System functions; Concat's errors at the name left out, its warnings given
  (Concat(S, S, Foo) W1058, Concat(PA, Foo) W1057); Pos's E2250 before any of them. The errors stand more than 10 columns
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
  I := Length(Foo              ) + 1;
  I := 1 + Length(Foo              )              ;
  I := Length(Foo              ) * 2;
  I := -Length(Foo              )              ;
  B := Length(Foo              ) = 0;
  B := 0 = Length(Foo              )              ;
  WriteLn(Length(Foo              ))              ;
  if Length(Foo              ) then;
  while Length(Foo              ) do;
  I := Abs(Length(Foo              ))              ;
  I := Length(Length(Foo              ))              ;
  Inc(I              , Length(Foo              ))              ;
  D := Length(Foo              )              ;
  V := Length(Foo              )              ;
  P := Length(Foo              )              ;
  C := Length(Foo              )              ;
  B := Length(Foo              )              ;
  E := Length(Foo              )              ;
  case Length(Foo              ) of 1: ; end;
  for I := Length(Foo              ) to 2 do;
  for I := 1 to Length(Foo              ) do;
  S := 'a' + Length(Foo              )              ;
  I := Length(Foo              ) div 2;
  I := Ord(Length(Foo              ))              ;
  S := Copy(S              , Length(Foo              )              , 2)              ;
  S := Copy(S              , 1              , Length(Foo              ))              ;
  SetLength(S              , Length(Foo              ))              ;
  I := SizeOf(Length(Foo              ))              ;
  Es := [Length(Foo              )];
  B := Length(Foo              ) in Es;
  I := A[Length(Foo              )];
  I := Integer(Length(Foo              ))              ;
  I := Length(Foo              ) and 1;
  B := not Length(Foo              )              ;
  Length(Foo              )              ;
  I := Ord(UpCase(Foo              ))              ;
  B := UpCase(Foo              ) = 'a';
  WriteLn(UpCase(Foo              ))              ;
  S := UpCase(Foo              ) + 'a';
  if UpCase(Foo              ) then;
  UpCase(Foo              )              ;
  D := UpCase(Foo              )              ;
  V := UpCase(Foo              )              ;
  E := UpCase(Foo              )              ;
  S := Concat(S              , S              , Foo              )              ;
  S := Concat('a'              , Foo              )              ;
  S := Concat(C              , Foo              )              ;
  S := Concat(SS              , Foo              )              ;
  S := Concat(AStr              , Foo              )              ;
  S := Concat(WS              , Foo              )              ;
  S := Concat(V              , Foo              )              ;
  S := Concat(PC              , Foo              )              ;
  S := Concat(PA              , Foo              )              ;
  S := Concat(AC              , Foo              )              ;
  S := Concat(CA              , Foo              )              ;
  S := Concat(S              , Foo                            , S)              ;
  S := Concat(Foo                            , Foo              )              ;
  S := Concat(A              , Foo              )              ;
  S := Concat('a'              , 'b'              , Foo              )              ;
  S := Concat(S + S              , Foo              )              ;
  A := Concat(A              , Foo              )              ;
  I := Pos(Foo                            , Foo              )              ;
  I := Pos(Foo                            , S              , 1)              ;
  I := Pos(S              , Foo                            , 1)              ;
  I := Pos(Foo                            , 'a')              ;
  I := Pos(C              , Foo              )              ;
  I := Pos(SS              , Foo              )              ;
  I := Pos(Foo                            , SS)              ;
  I := Pos(V              , Foo              )              ;
  I := Pos(S              , S              , Foo              )              ;
  C := UpCase(Foo              )              ;
  AC := UpCase(Foo              )              ;
  S := StringOfChar(Foo                            , 2)              ;
  S := StringOfChar(Foo                            , Foo              )              ;
  S := StringOfChar('a'              , Foo              )              ;
end.
