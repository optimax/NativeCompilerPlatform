program NlibProceduralCodes;
{ The code of a plain procedural value made of a routine of a unit given as a .nlib (TO-DO-PAS "Native Pascal: A
  Procedural Value of a .nlib Unit's Routine as Its Code"): @F of a value the unit made of a routine of its
  implementation, which neither the unit's code nor the program names or takes the address of, called back through a
  Pointer, compared, stored in a record's field of native code that Windows' qsort calls, and given to an external
  routine, as dcc64 37.0 gives it; and the code the unit takes of a value the program makes of a routine of its own,
  which the program's code neither takes nor names the address of. }
uses NlibProceduralCodesUnit;
type
  THolder = record
    Count: Integer;
    Cmp: TCmp;
  end;

procedure qsort(Base: Pointer; Count, Size: NativeUInt; Compare: TCmp); cdecl; external 'msvcrt.dll';
procedure qsortRec(Base: Pointer; Count, Size: NativeUInt; Compare: Pointer); cdecl; external 'msvcrt.dll' name 'qsort';

function Plus(X: Integer): Integer;
begin
  Result := X + 100;
end;

var
  F, G: TFunc1;
  P: TProc0;
  C: TCmp;
  H: THolder;
  Ptr: Pointer;
  A: array[0..4] of Integer = (3, 1, 4, 1, 5);
  I: Integer;

begin
  F := GetF();
  Ptr := @F;
  WriteLn(TFunc1(Ptr)(21));
  G := TFunc1(Ptr);
  WriteLn(G(5), ' ', @G = @F, ' ', @F = Ptr);
  WriteLn(TFunc1(@Table[1])(7), ' ', @Table[0] = @F);
  P := GetP();
  TProc0(@P)();
  C := Comparer();
  qsort(@A[0], 5, SizeOf(Integer), C);
  for I := 0 to 4 do Write(A[I], ' ');
  WriteLn;
  H.Cmp := C;
  A[0] := 0;
  qsortRec(@A[0], 5, SizeOf(Integer), @H.Cmp);
  for I := 0 to 4 do Write(A[I], ' ');
  WriteLn;
  Ptr := CodeOf(Plus);
  WriteLn(TFunc1(Ptr)(1));
end.

(* Libraries: NlibProceduralCodesUnit *)

(* Output:
42
10 TRUE TRUE
21 TRUE
Hidden
5 4 3 1 1 
4 3 1 1 0 
101
*)
