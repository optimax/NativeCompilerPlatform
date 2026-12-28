program UntypedValueSystemRoutines;
{ An untyped parameter's value given to System routines (TO-DO-PAS "Native Pascal: An Untyped Parameter's Other Uses
  Refused by the Binder, as dcc64"; the Language Reference's section 16, item 249, removed), as dcc64 37.0 reports it:
  E2008 where a routine takes a value of a type, E2250 where its System declares the routine overloaded, then Pos's check
  against its first overload, E2010 naming 'string' for Concat's and 'Int64' for Move's count, E2019 for TypeOf's,
  H2243 for Initialize's and Finalize's, after the E2008 of a count; in parentheses no variable, E2008 all the same;
  Include's set, after which dcc64 reads none of the routine's statements. The
  buffers of Move, FillChar, BlockRead, BlockWrite and SetTextBuf take it, and SizeOf and Addr. A routine whose
  arguments go on over lines has its error once dcc64 has read the call. Written for these checks; the lines are dcc64
  37.0's. }

{$APPTYPE CONSOLE}

type
  TSet = set of 0..31;

var
  I: Integer;
  S: string;
  B: Boolean;
  C: Char;
  D: Double;
  P: Pointer;
  ST: TSet;
  F: Text;
  FU: file;

procedure Ordinals(var X);
begin
  Inc(X);
  Dec(X);
  Inc(X, 2);
  Inc(I, X);
  Inc((X));
  I := Ord(X);
  I := Succ(X);
  I := Pred(X);
  I := High(X);
  I := Low(X);
  B := Odd(X);
  C := Chr(X);
  I := Abs(X);
  I := Round(X);
  I := Trunc(X);
  I := Hi(X);
  I := Swap(X);
  I := Sqr(X);
  B := Assigned(X);
  Exclude(ST, X);
  Include(X, 1);
  I := Ord(X) + Ord(X);
end;

procedure Strings(var X);
begin
  I := Length(X);
  S := Copy(X, 1, 2);
  S := Copy(S, X, 1);
  SetLength(X, 1);
  SetLength(S, X);
  Delete(X, 1, 1);
  Delete(S, X, 1);
  Insert('a', X, 1);
  Insert(X, S, 1);
  Insert(S, S, X);
  S := Concat(X, S);
  UniqueString(X);
  SetString(S, X, 1);
  C := UpCase(X);
  I := Pos(X, S);
  I := Pos(S, X);
end;

procedure Reals(var X);
begin
  D := Sqrt(X);
  D := Sin(X);
  D := Frac(X);
  D := Int(X);
end;

procedure Memory(var X);
begin
  New(X);
  Dispose(X);
  GetMem(X, 1);
  GetMem(P, X);
  FreeMem(X);
  ReallocMem(P, X);
  P := Ptr(X);
  Move(X, I, X);
  FillChar(I, X, 0);
  FillChar(I, 1, X);
  AtomicIncrement(X);
  AtomicExchange(X, 1);
  P := TypeOf(X);
end;

procedure Files(var X);
begin
  AssignFile(X, 'a');
  Reset(X);
  Rewrite(X);
  Close(X);
  B := Eof(X);
  Seek(FU, X);
  I := FilePos(X);
  BlockWrite(FU, I, X);
  GetDir(0, X);
end;

procedure Others(var X);
begin
  Halt(X);
  RunError(X);
  Assert(X);
  Assert(True, X);
  Finalize(X);
  Initialize(X);
  Finalize(I, X);
  Initialize(X, 1);
end;

procedure Taken(var X);
begin
  I := SizeOf(X);
  I := SizeOf((X));
  P := Addr(X);
  Move(X, I, 1);
  Move(I, X, 1);
  FillChar(X, 1, 0);
  BlockRead(FU, X, 1);
  BlockWrite(FU, X, 1);
  SetTextBuf(F, X);
end;

procedure Spread(var X);
begin
  S := Concat(
    X
    ,
    S
    )
    ;
  I := Pos(
    S
    ,
    X
    )
    ;
  SetLength(
    X
    ,
    1
    )
    ;
  Finalize(
    X
    )
    ;
end;

var
  N: Integer;
begin
  Ordinals(N);
  Taken(N);
end.
