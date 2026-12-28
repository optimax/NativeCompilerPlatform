program NewNoPointerArgument;

{ New's one argument that is no pointer, as dcc64 37.0 reports it at the token after the argument (TO-DO-PAS "Native
  Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): a variable, a constant, a dereference,
  a parenthesized value or a type that is no pointer E2008, nil E2064, as a statement and as a value, each read on after;
  an argument with a binary operator, read up to it, E2008 there, E2035 where the value before it is a pointer, the rest of
  the routine skipped; a pointer's variable, an untyped pointer's and a pointer type taken. Written for these checks; the
  lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record X: Integer; end;
  PI = ^Integer;

var
  I: Integer; S: string; P: PInteger; Q: Pointer;

procedure OfInteger; begin New(I); I := 'a'; end;
procedure OfString; begin New(S); I := 'a'; end;
procedure OfConstant; begin New(1); I := 'a'; end;
procedure OfDereference; begin New(P^); I := 'a'; end;
procedure OfParenthesized; begin New((I)); I := 'a'; end;
procedure OfRecordType; begin New(TR); I := 'a'; end;
procedure OfNil; begin New(nil); I := 'a'; end;
procedure AsValue; begin P := New(I); I := 'a'; end;
procedure Taken; begin New(P); New(Q); New(PI); I := 'a'; end;
procedure Sum; begin New(I + 1); I := 'a'; end;
procedure Product; begin New(I * 2); I := 'a'; end;
procedure PointerSum; begin New(P + 1); I := 'a'; end;

procedure Twice;
begin
  New(I);
  New(S);
  I := 'a';
end;

procedure CloseFar; begin Lost;New(I          ); I := 'a'; end;
procedure SumNear; begin Lost;New(I          + 1); I := 'a'; end;
procedure NilCloseFar; begin Lost;New(nil          ); I := 'a'; end;

procedure OnLines;
begin
  New(
    I
    );
  I := 'a';
end;

begin
  OfInteger; OfString; OfConstant; OfDereference; OfParenthesized; OfRecordType; OfNil; AsValue; Taken; Sum; Product;
  PointerSum; Twice; CloseFar; SumNear; NilCloseFar; OnLines;
  I := 'z';
end.
