program RealsOnlyThroughMemory;

(* A program whose only floating-point code reads and writes reals through memory (TO-DO-PAS "Native Pascal: _fltused at
   -O0 for TEqualityComparer of a Record"): TEqualityComparer's Equals of a record, whose System.Generics.Defaults code
   compares a Single and a Double through pointers in a branch that -O0 keeps and -O2 removes (not GetHashCode, whose
   branch has a real constant), and globals of Double and Single, a pointer's Double and a record's Double field, copied
   and compared, with no real local, parameter, result, constant or conversion. LLVM's code generator references _fltused
   from any instruction of a floating-point type, so the backend defines it for such code too: it failed to link at -O0.
   Written for these checks. *)

{$APPTYPE CONSOLE}

uses
  System.Generics.Defaults;

type
  TPair = record
    A: Integer;
    B: Integer;
  end;

  TMeasure = record
    Value: Double;
    Count: Integer;
  end;

var
  Equality: IEqualityComparer<TPair>;
  X, Y: TPair;
  A, B, Zero: Double;
  S, T: Single;
  M, N: TMeasure;
  P: PDouble;
begin
  Equality := TEqualityComparer<TPair>.Default;
  X.A := 1;
  X.B := 2;
  Y := X;
  WriteLn('equal ', Equality.Equals(X, Y));
  Y.B := 3;
  WriteLn('equal ', Equality.Equals(X, Y));
  { 1.5 written as its bits, a Double's and a Single's, so that the program has no real constant or conversion. }
  PInt64(@A)^ := $3FF8000000000000;
  B := A;
  P := @B;
  WriteLn('double ', PInt64(@B)^, ' ', P^ = A, ' ', A = Zero, ' ', Zero < P^);
  PInteger(@S)^ := $3FC00000;
  T := S;
  WriteLn('single ', PInteger(@T)^);
  M.Value := P^;
  M.Count := 2;
  N := M;
  WriteLn('field ', N.Value = A, ' ', N.Value = Zero, ' ', N.Count);
end.

(* Output:
equal TRUE
equal FALSE
double 4609434218613702656 TRUE FALSE TRUE
single 1069547520
field TRUE FALSE 2
*)
