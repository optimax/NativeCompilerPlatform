program UnsignedIntegerOperations;
{ An operation dcc64 37.0 takes as an unsigned Integer (TO-DO-PAS "Native Pascal: An Unsigned Integer Operation Widened,
  Divided and Compared as dcc64"), + * div mod of two unsigned operands such as W * W of a Word: widened with zeros
  (assigned to an Int64, a Cardinal and a Double, passed as an Int64 and a Double, the amount of Inc, beside an Int64),
  divided and compared unsigned beside an unsigned operand or a constant from 0, a variant of it an Int64 of the
  unsigned value, and written and taken by overloads as the signed Integer it holds; and - of two, and Sqr, signed. }

{$APPTYPE CONSOLE}

uses System.Variants;

procedure P64(X: Int64); begin Writeln('P64 ', X); end;
procedure PD(X: Double); begin Writeln('PD ', X:0:0); end;
procedure PO(X: Int64); overload; begin Writeln('PO Int64 ', X); end;
procedure PO(X: Integer); overload; begin Writeln('PO Integer ', X); end;

var
  N: Int64;
  W: Word;
  B: Byte;
  I, K: Integer;
  D: Cardinal;
  V: Variant;
  R: Double;
begin
  W := 65535;
  B := 200;
  I := -1;
  K := -2;
  N := W * W;
  Writeln(N);
  Writeln(W * W);
  Writeln((W * W) div 2);
  Writeln(W * W > 0, ' ', W * W < 0);
  Writeln(W * W + N);
  D := W * W;
  Writeln(D);
  V := W * W;
  Writeln(VarType(V), ' ', V);
  R := W * W;
  Writeln(R:0:0);
  Writeln((W * W) mod 7);
  Writeln((W * W) div K);
  Writeln((W + 1) div 2, ' ', W * W div W);
  Writeln((W * W) shr 1);
  P64(W * W);
  PD(W * W);
  PO(W * W);
  N := 0;
  Inc(N, W * W);
  Writeln(N);
  N := Sqr(W);
  Writeln(N);
  N := B * B * B * B;
  Writeln(N);
  N := W * W - 1;
  Writeln(N);
  N := (W + 0) * W;
  Writeln(N);
  Writeln(W * W > I, ' ', W * W < I);
  N := W * W;
  N := N + W * W;
  Writeln(N);
end.

(* Output:
4294836225
-131071
2147418112
TRUE FALSE
8589672450
4294836225
19 4294836225
4294836225
1
65535
32768 65535
2147418112
P64 4294836225
PD 4294836225
PO Integer -131071
4294836225
-131071
1600000000
-131072
4294836225
FALSE TRUE
8589672450
*)
