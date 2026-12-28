program SystemArgumentRefusals;

{ System routines given declared arguments they refuse, as dcc64 37.0 reports them: FreeMem and Dispose of no pointer
  E2008, Eof and Eoln of no text file (Eoln of an untyped file too), Reset, Rewrite, Close, CloseFile, Erase and Append
  of no file (Append of an untyped file too) E2008, Reset's and Rewrite's record size for a text file E2034, Assert of no
  Boolean and its message of no string E2008, UniqueString of no long string E2250, a value in parentheses given to
  FillChar's or Move's variable E2197, to New E2064 after the E2008 of one that is no pointer's, Default of a value
  E2537, TypeInfo of no type's name E2133 and TypeOf of no object type's E2019 with nothing more wherever the call stands
  (E := TypeInfo(J), WriteLn(TypeInfo(J)), TypeInfo(J); alone), Length of an argument it refuses typed 'Length' (I :=
  Length(J) E2010 'Integer' and 'Length', Str(Length(J), S) E2008 twice) and UpCase's E2250 then an AnsiChar. The errors
  stand more than 10 columns apart, so that dcc64's flood control leaves none out (TO-DO-PAS "Native Pascal: System
  Routines' Errors After an Undeclared Name, as dcc64"). Written for these checks; the lines are dcc64 37.0's. }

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
  FreeMem(J)              ;
  FreeMem(S)              ;
  FreeMem(C)              ;
  FreeMem(P)              ;
  Dispose(S)              ;
  Dispose(J)              ;
  Dispose(P)              ;
  B := Eof(J)              ;
  B := Eof(S)              ;
  B := Eof(T)              ;
  B := Eoln(J)              ;
  B := Eoln(F)              ;
  B := Eoln(T)              ;
  Reset(J)              ;
  Reset(S)              ;
  Rewrite(J)              ;
  Close(J)              ;
  CloseFile(S)              ;
  Erase(J)              ;
  Append(F)              ;
  Append(J)              ;
  Append(T)              ;
  Assert(J)              ;
  Assert(S)              ;
  Assert(B              , 5)              ;
  Assert(B              , J)              ;
  Assert(B              , S)              ;
  UniqueString(SS)              ;
  UniqueString(PC)              ;
  UniqueString(J)              ;
  UniqueString((J))              ;
  UniqueString(S)              ;
  UniqueString(AStr)              ;
  FillChar((J)              , 2              , 0)              ;
  Move(Buf              , (J)              , 1)              ;
  I := Default((J))              ;
  I := Default(J)              ;
  E := Default(J)              ;
  E := TypeInfo(J)              ;
  E := TypeOf(J)              ;
  E := Assigned(J)              ;
  B := Assigned(J)              ;
  I := Length(J)              ;
  I := Length(J^)              ;
  C := UpCase(J)              ;
  C := UpCase(S)              ;
  I := TypeInfo(J)              ;
  S := TypeOf(J)              ;
  P := TypeOf(J)              ;
  WriteLn(TypeInfo(J))              ;
  if TypeInfo(J) then;
  if TypeInfo(J) = nil then;
  TypeInfo(J)              ;
  I := 1 + TypeInfo(J)              ;
  New((P))              ;
  New((J))              ;
  Reset(T              , 1)              ;
  Rewrite(T              , J)              ;
  Str(Length(J)              , S)              ;
end.
