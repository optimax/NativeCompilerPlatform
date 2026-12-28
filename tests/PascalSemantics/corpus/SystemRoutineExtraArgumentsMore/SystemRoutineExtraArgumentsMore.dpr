program SystemRoutineExtraArgumentsMore;

{ A System routine given an argument beyond its last, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A System
  Routine's Extra Argument as dcc64 Reports It", its probes): one it compiles itself E2029 "')' expected but ','
  found" at the comma before it (at the argument where it takes none, Pi(1)), the rest of the block skipped, in a
  function and a method too; one of overloads in its System's source, Move, Reset and Rewrite E2034, read on;
  Ptr(S, O) E2091, read on; Assign takes a code page as AssignFile does. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    procedure M;
  end;

var
  I: Integer; S: string; B: Boolean; P: Pointer; X: Double; F: TextFile; G: File; St: set of Byte;

procedure PAssert; begin Assert(B, S, 1); I := 'a'; end;
procedure PInitialize; begin Initialize(S, 1, 2); I := 'a'; end;
procedure PTypeInfo; begin P := TypeInfo(Integer, 1); I := 'a'; end;
procedure PClose; begin Close(F, 1); I := 'a'; end;
procedure PBlockRead; begin BlockRead(G, I, 1, I, 1); I := 'a'; end;
procedure PEof; begin B := Eof(F, 1); I := 'a'; end;
procedure PAtomic; begin AtomicExchange(I, 1, 2); I := 'a'; end;
procedure PPi; begin X := Pi(1); I := 'a'; end;
procedure PWriteLn; begin WriteLn(Length(S, 1)); I := 'a'; end;

procedure PPos; begin I := Pos(S, S, 1, 2); I := 'a'; end;
procedure PMove; begin Move(I, I, 1, 1); I := 'a'; end;
procedure PSqrt; begin X := Sqrt(X, 1); I := 'a'; end;
procedure PReset; begin Reset(F, 1, 2); I := 'a'; end;
procedure PPtr; begin P := Ptr(1, 2); I := 'a'; end;
procedure PAssign; begin Assign(F, S, 1); I := 'a'; end;

function FExit: Integer; begin Exit(1, 2); I := 'a'; end;

procedure TFoo.M; begin Inc(I, 1, I); I := 'a'; end;

begin
  Include(St, 1, 2);
  I := 'z';
end.
