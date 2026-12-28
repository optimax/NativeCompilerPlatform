program Currency;
{ Currency and Comp (TO-DO-PAS "Native Pascal: Currency and Comp"), as Delphi's: a Currency is an Int64 of
  ten-thousandths, whose sum and difference are exact and whose product is rounded to four decimals, a half to the even
  neighbour, as are a real and a literal made one (a quotient is a real); an integer becomes one exactly. Trunc, Round
  (a half to even), Abs and Sqr of one are exact, and it compares exactly with another or an integer. A Comp is an Int64
  that arithmetic treats as a real, which becomes one rounded to an integer, a half to even. Both are written, Str'd and
  Val'd as reals are, through a Double (Bits shows a Currency's ten-thousandths exactly), Val of a Currency its Double
  rounded, the lowest Currency beyond its range, as dcc64 37.0's (TO-DO-PAS "Native Pascal: Val's Value After an
  Error"); both make fields, elements, parameters, results, typed constants and initialized variables. }

type
  TItem = record
    Name: string;
    Price: Currency;
    Count: Integer;
  end;

  TAccount = class
    Balance: Currency;
    procedure Deposit(const Amount: Currency);
    function Interest(Rate: Double): Currency;
  end;

const
  Least: Currency = -922337203685477.5808;
  Most: Currency = 922337203685477.5807;
  Rates: array[0..2] of Currency = (0.01, 0.0125, 0.02);

var
  Total: Currency = 10.5;
  Units: Comp = 3;
  A, B, C: Currency;
  X: Comp;
  D: Double;
  I, Code: Integer;
  Big: Int64;
  S: string;
  Items: array of TItem;
  Account: TAccount;
  P: PCurrency;

procedure TAccount.Deposit(const Amount: Currency);
begin
  Balance := Balance + Amount;
end;

function TAccount.Interest(Rate: Double): Currency;
begin
  Result := Balance * Rate;
end;

procedure Twice(var C: Currency);
begin
  C := C * 2;
end;

function Bits(C: Currency): Int64;
begin
  Result := PInt64(@C)^;
end;

function Sum(const Values: array of Currency): Currency;
var
  V: Currency;
begin
  Result := 0;
  for V in Values do
    Result := Result + V;
end;

begin
  A := 1.5;
  B := 2.25;
  WriteLn(A * B:0:4, ' ', A + B:0:4, ' ', A - B:0:4, ' ', -(A - B):0:4);
  A := 0.0001;
  B := 0.5;
  C := A * B;
  WriteLn('products: ', C:0:4, ' ', A * 1.5:0:4);
  A := 0.0003;
  C := A * B;
  WriteLn('a half up to even: ', C:0:4);
  A := 3037000.4999;
  C := A * A;
  WriteLn('through 128 bits: ', Bits(C));
  B := -A;
  C := B * A;
  WriteLn('negative: ', Bits(C));
  A := 858993.4591;
  C := A * A;
  WriteLn('carries: ', Bits(C));
  C := 0.00005;
  A := 0.00015;
  B := -0.00025;
  WriteLn('literals: ', C:0:4, ' ', A:0:4, ' ', B:0:4);
  C := 1 / 3;
  WriteLn('a quotient: ', C:0:4);
  D := 2.71828;
  C := D;
  WriteLn('a real: ', C:0:4);
  I := 7;
  C := I;
  Big := 922337203685477;
  A := Big;
  WriteLn('integers: ', C:0:4, ' ', A = Big, ' ', A > I, ' ', C = 7, ' ', C < 7.5);
  D := C;
  WriteLn('to a real: ', D:0:2, ' ', Trunc(C * 1.5), ' ', Round(C / 2));
  C := 2.5;
  Write('round: ', Round(C), ' ', Round(-C), ' ', Trunc(-C), ' ', Round(C + 1), ' ', Round(C + 0.0001));
  C := 3.5;
  A := -2.7;
  WriteLn(' ', Round(C), ' ', Round(A), ' ', Trunc(A));
  C := -3.5;
  WriteLn('abs and sqr: ', Abs(C):0:4, ' ', Sqr(C):0:4, ' ', C);
  WriteLn('limits: ', Bits(Least), ' ', Bits(Most), ' ', Least < -922337203685477, ' ', Most > 922337203685477, ' ', Least < Most);
  A := Most;
  C := 0.0001;
  B := A - C;
  A := 922337203685477.0001;
  WriteLn('exact: ', A > Big, ' ', B < Most, ' ', A <> 922337203685477);
  C := -3.5;
  Str(C:0:2, S);
  WriteLn('str: ', S);
  Val('3.14159', C, Code);
  Write('val: ', C:0:4, ' ', Code);
  Val('  -12.34565', C, Code);
  Write(' ', C:0:4, ' ', Code);
  Val('922337203685477.5807', C, Code);
  Write(' ', Bits(C), ' ', Code);
  Val('-922337203685477.5808', C, Code);
  Write(' ', Bits(C), ' ', Code);
  Val('922337203685477.5808', C, Code);
  Write(' ', C:0:4, ' ', Code);
  Val('2.5e-4', C, Code);
  Write(' ', C:0:4, ' ', Code);
  Val('0.000050001', C, Code);
  Write(' ', C:0:4, ' ', Code);
  Val('3.1x', C, Code);
  WriteLn(' ', C:0:4, ' ', Code);
  X := 12345678901234;
  WriteLn('comp: ', X:0:0, ' ', Units:0:0);
  X := 2.5;
  Write(X:0:0);
  X := 3.5;
  Write(' ', X:0:0);
  X := X * 2.5;
  Write(' ', X:0:0);
  X := X / 4;
  Write(' ', X:0:0, ' ', X = 2, ' ', X > 1.5);
  C := X;
  X := 7.4999;
  Write(' ', C:0:4, ' ', X:0:0, ' ', SizeOf(Comp));
  Val('42.5', X, Code);
  WriteLn(' ', X:0:0, ' ', Code);
  WriteLn(X);
  Write(Bits(Least), ' ', Total:0:4);
  for I := Low(Rates) to High(Rates) do
    Write(' ', Rates[I]:0:4);
  WriteLn;
  SetLength(Items, 2);
  Items[0].Name := 'Pen';
  Items[0].Price := 1.99;
  Items[0].Count := 3;
  Items[1].Name := 'Book';
  Items[1].Price := 12.5;
  Items[1].Count := 2;
  Total := 0;
  for I := 0 to High(Items) do
    Total := Total + Items[I].Price * Items[I].Count;
  WriteLn('total ', Total:0:2);
  Account := TAccount.Create;
  Account.Deposit(100);
  Account.Deposit(0.3333);
  WriteLn('account ', Account.Balance:0:4, ' ', Account.Interest(0.05):0:4);
  Twice(Account.Balance);
  WriteLn('twice ', Account.Balance:0:4, ' ', Sum([1.1, 2.2, 3.3]):0:4);
  Account.Free;
  P := @Total;
  P^ := P^ + 1;
  WriteLn('through a pointer ', Total:0:2, ' ', SizeOf(Currency));
end.
(* Output:
3.3750 3.7500 -0.7500 0.7500
products: 0.0000 0.0002
a half up to even: 0.0002
through 128 bits: 92233720363928499
negative: -92233720363928499
carries: 7378697627765834
literals: 0.0000 0.0002 -0.0002
a quotient: 0.3333
a real: 2.7183
integers: 7.0000 TRUE TRUE TRUE TRUE
to a real: 7.00 10 4
round: 2 -2 -2 4 3 4 -3 -2
abs and sqr: 3.5000 12.2500 -3.50000000000000E+0000
limits: -9223372036854775808 9223372036854775807 TRUE TRUE TRUE
exact: TRUE TRUE TRUE
str: -3.50
val: 3.1416 0 -12.3456 0 -9223372036854775808 0 -9223372036854775808 0 -922337203685477.5808 0 0.0002 0 0.0001 0 3.1000 4
comp: 12345678901234 3
2 4 10 2 TRUE TRUE 2.0000 7 8 42 0
 4.20000000000000E+0001
-9223372036854775808 10.5000 0.0100 0.0125 0.0200
total 30.97
account 100.3333 5.0167
twice 200.6666 6.6000
through a pointer 31.97 8
*)
