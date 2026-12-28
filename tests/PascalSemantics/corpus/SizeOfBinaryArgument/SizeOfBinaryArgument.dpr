program SizeOfBinaryArgument;

{ SizeOf's argument is a factor, which dcc64 37.0 parses up to its first binary operator, its E2029 there (TO-DO-PAS "Native
  Pascal: SizeOf of an Untyped Integer Constant as dcc64's"); a parenthesized operation is a factor, which it takes. }

{$APPTYPE CONSOLE}

const
  C = 5;

var
  V: Integer;
  B: Byte;

begin
  V := 1;
  B := 1;
  Writeln(SizeOf(2 + 3));
  Writeln(SizeOf(V * 2));
  Writeln(SizeOf(C shl 1));
  Writeln(SizeOf(-5 + 3));
  Writeln(SizeOf(B = 1));
  Writeln(SizeOf(V div 2), SizeOf((2 + 3)), SizeOf((V * 2)), SizeOf(-C), SizeOf(not B));
end.
