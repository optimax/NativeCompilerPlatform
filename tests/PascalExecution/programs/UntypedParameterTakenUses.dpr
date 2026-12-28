program UntypedParameterTakenUses;
{ The uses of an untyped parameter's value dcc64 37.0 takes beside those it refuses (TO-DO-PAS "Native Pascal: An Untyped
  Parameter's Other Uses Refused by the Binder, as dcc64"; the corpus's UntypedValueErrors and UntypedValueSystemRoutines):
  SizeOf of it 0, in parentheses too, Initialize and Finalize of it dropped (H2243), a typecast of it, its address, Move
  and FillChar of it, and it given on to another untyped parameter; of a var, a const and an out one, in a nested routine
  too. Written for these checks; dcc64 37.0's output at -O0 and -O2. }

{$APPTYPE CONSOLE}

procedure Show(const X);
begin
  WriteLn('Show ', Integer(X));
end;

procedure Sizes(var X; const Y; out Z);
begin
  WriteLn(SizeOf(X), ' ', SizeOf(Y), ' ', SizeOf(Z), ' ', SizeOf((X)));
  Integer(Z) := Integer(X);
end;

procedure Used(var X);
var
  P: Pointer;
  N: Integer;
begin
  Finalize(X);
  Initialize(X);
  WriteLn('Cast ', Integer(X));
  P := @X;
  WriteLn('Address ', PInteger(P)^);
  P := Addr(X);
  WriteLn('Addr ', PInteger(P)^);
  Integer(X) := Integer(X) + 1;
  Move(X, N, SizeOf(Integer));
  WriteLn('Moved ', N);
  FillChar(X, 1, 0);
  Show(X);
end;

procedure Outer(var X);

  procedure Inner;
  begin
    WriteLn('Inner ', SizeOf(X), ' ', Integer(X));
  end;

begin
  Inner;
end;

var
  A: Integer;
  B: Integer;
begin
  A := 258;
  B := 0;
  Sizes(A, A, B);
  Used(A);
  WriteLn(A);
  Outer(A);
end.

(* Output:
0 0 0 0
Cast 258
Address 258
Addr 258
Moved 259
Show 256
256
Inner 0 256
*)
