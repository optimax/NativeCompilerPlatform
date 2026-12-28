program UInt64BesideSignedWarnings;
{ W1073 where dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: A UInt64 Beside a Signed Operand as dcc64"): + - * div
  and mod of a UInt64 beside an Int64, an Integer, a ShortInt or a negative constant, either side; none for the bitwise
  operators, comparisons, shifts, a UInt64 beside an unsigned operand or a constant from 0, and two signed operands. }

{$APPTYPE CONSOLE}

var
  S: Int64;
  I: Integer;
  B: ShortInt;
  U, Q: UInt64;
  C: Cardinal;
  W: Word;
begin
  S := -7;
  I := -7;
  B := -7;
  U := 5;
  Q := 6;
  C := 5;
  W := 5;
  Writeln(S + U);
  Writeln(U - S);
  Writeln(S * U);
  Writeln(S div U);
  Writeln(U mod S);
  Writeln(I + U);
  Writeln(U * B);
  Writeln(-1 + U);
  Writeln((S + U) div 2);
  Writeln(S and U);
  Writeln(S or U);
  Writeln(U xor I);
  Writeln(S < U);
  Writeln(U = I);
  Writeln(U shl I);
  Writeln(U + C);
  Writeln(U * W);
  Writeln(U + 1);
  Writeln(U div 2);
  Writeln(U + Q);
  Writeln(S + I);
  Writeln(S * C);
end.
