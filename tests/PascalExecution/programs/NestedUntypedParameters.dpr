program NestedUntypedParameters;
{ An untyped parameter used by a routine nested in its routine (TO-DO-PAS "Native Pascal: An Untyped Parameter Used by a Nested
  Routine, as dcc64", its probes of dcc64 37.0; the Language Reference's section 16, item 212 removed): the nested routine reads
  and writes the caller's variable through it, a const one read, a var one read and written, an out one written, through a
  typecast to an integer or a record, two routines deep, past a routine that does not use it, given to Move, FillChar and
  another untyped parameter, its address taken, in a method too. One used by an anonymous method is E2555, as dcc64's (the
  corpus's AnonymousUntypedConstCaptures). The output is dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TPair = record
    A, B: Integer;
  end;

procedure ReadConst(const X);

  procedure Show;
  begin
    WriteLn('const ', Integer(X));
  end;

begin
  Show;
end;

procedure ReadWriteVar(var X);

  procedure Bump;
  begin
    WriteLn('var ', Integer(X));
    Integer(X) := Integer(X) + 1;
  end;

begin
  Bump;
  Bump;
  WriteLn('after ', Integer(X));
end;

procedure WriteOut(out X);

  procedure Fill;
  begin
    Integer(X) := 42;
  end;

begin
  Fill;
end;

procedure Deeper(var X);

  procedure Middle;

    procedure Inner;
    begin
      TPair(X).B := TPair(X).A * 10;
    end;

  begin
    Inner;
    WriteLn('deeper ', TPair(X).A, ' ', TPair(X).B);
  end;

begin
  Middle;
end;

procedure Past(var X);

  procedure Outer;

    procedure Inner;
    begin
      Inc(Integer(X), 100);
    end;

  begin
    Inner;
  end;

begin
  Outer;
  WriteLn('past ', Integer(X));
end;

procedure Moved(const Source; var Dest; Count: Integer);

  procedure Copy;
  begin
    Move(Source, Dest, Count);
  end;

begin
  Copy;
end;

procedure Addressed(var X);

  function Address: Pointer;
  begin
    Result := @X;
  end;

begin
  WriteLn('address ', Address = @X);
  PInteger(Address)^ := 77;
end;

procedure Cleared(var X; Size: Integer);

  procedure Clear;
  begin
    FillChar(X, Size, 0);
  end;

begin
  Clear;
end;

procedure Passed(var X);

  procedure Again;
  begin
    ReadWriteVar(X);
  end;

begin
  Again;
end;

type
  TCounter = class
    Total: Integer;
    procedure Add(const X);
  end;

procedure TCounter.Add(const X);

  procedure Sum;
  begin
    Total := Total + Integer(X);
  end;

begin
  Sum;
end;

var
  I, J: Integer;
  P: TPair;
  C: TCounter;
begin
  I := 5;
  ReadConst(I);
  ReadWriteVar(I);
  WriteLn(I);
  WriteOut(J);
  WriteLn(J);
  P.A := 3;
  P.B := 0;
  Deeper(P);
  Past(J);
  WriteLn(J);
  I := 11;
  J := 0;
  Moved(I, J, SizeOf(Integer));
  WriteLn('moved ', J);
  Addressed(I);
  WriteLn('addressed ', I);
  Cleared(P, SizeOf(P));
  WriteLn('cleared ', P.A, ' ', P.B);
  I := 1;
  Passed(I);
  WriteLn('passed ', I);
  C := TCounter.Create;
  I := 4;
  C.Add(I);
  C.Add(I);
  WriteLn('total ', C.Total);
  C.Free;
end.

(* Output:
const 5
var 5
var 6
after 7
7
42
deeper 3 30
past 142
142
moved 11
address TRUE
addressed 77
cleared 0 0
var 1
var 2
after 3
passed 3
total 8
*)
