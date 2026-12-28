program ConcatCharErrors;
{ Concat of character pointers and arrays of characters refused as dcc64 37.0 refuses them, as + refuses its operands
  (TO-DO-PAS "Native Pascal: Concat of Character Pointers and Character Arrays Checked and Lowered as dcc64", its
  probes): two character pointers, or one and an array of characters from 0, E2015 (PC2 := Concat(PC, 2, PC) too, PC + 2
  being a PChar); an array of Char beside a character pointer, another array of characters, a Variant, a character or
  a short string E2008 (a Variant before it W1058 'Variant' to 'ShortString' first), and an array of characters that
  does not start at 0 beside an integer. Written for these checks. }
{$APPTYPE CONSOLE}

type
  TA0 = array[0..5] of Char;
  TA1 = array[1..5] of Char;
  TB0 = array[0..5] of AnsiChar;
  TB1 = array[1..5] of AnsiChar;

var
  PC, PC2: PChar;
  PA: PAnsiChar;
  PW: PWideChar;
  A0: TA0;
  A1: TA1;
  B0: TB0;
  B1: TB1;
  V: Variant;
  I: Integer;
  S: string;
  C: Char;
  AC: AnsiChar;
  SS: ShortString;

begin
  S := Concat(PC, PC);
  S := Concat(PC, PA);
  S := Concat(PA, PA);
  PC2 := Concat(PC, 2, PC);
  S := Concat(PC, A0);
  S := Concat(B0, PA);
  S := Concat(PC, A1);
  S := Concat(A1, PW);
  S := Concat(A0, A0);
  S := Concat(A0, B1);
  S := Concat(B0, A1);
  S := Concat(A0, V);
  S := Concat(V, A1);
  S := Concat(V, A0);
  S := Concat(V, 2, A1);
  S := Concat(A1, 2);
  S := Concat(I, B1);
  S := Concat(A0, 'x');
  S := Concat('x', A1);
  S := Concat(A0, C);
  S := Concat(C, A0);
  S := Concat(A1, AC);
  S := Concat(SS, A0);
  S := Concat(PC, 2, A0);
  Writeln(S, PC2);
end.
