program StringConstantCharArrays;

{ A string or a character constant given to an array of characters of one index, as dcc64 37.0 takes it (TO-DO-PAS
  "Native Pascal: A String Constant Assigned to an Array of Char"): an array whose index starts at 0 (an enumeration's
  from its first value too) takes one of no more characters than its elements, the rest #0; another one of as many
  characters as its elements; assigned, given to a parameter of the array's type, and as a typed constant's value, of
  an array of AnsiChar its bytes in the ANSI code page. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

type
  TC5 = array[0..4] of Char;
  TC5b = array[1..5] of Char;
  TA5 = array[0..4] of AnsiChar;
  TA5b = array[1..5] of AnsiChar;
  TW3 = array[0..2] of WideChar;
  TE = (e0, e1, e2, e3, e4);
  TCE = array[TE] of Char;
  TAB = array[Byte] of AnsiChar;

const
  S3 = 'abc';
  KC5: TC5 = 'abc';
  KA5: TA5 = 'xy';
  KC5b: TC5b = 'vwxyz';
  KE: TC5 = '';
  KOne: TC5 = 'q';
  K2: array[0..2, 0..3] of Char = ('ab', 'cde', 'f');
  KA2: array[1..2, 0..2] of AnsiChar = ('g', 'hi');

var
  C5: TC5;
  C5b: TC5b;
  A5: TA5;
  A5b: TA5b;
  W3: TW3;
  CE: TCE;
  AB: TAB;

procedure ShowC(const Name: string; const A: array of Char);
var
  I: Integer;
begin
  Write(Name, ':');
  for I := 0 to High(A) do Write(' ', Ord(A[I]));
  WriteLn;
end;

procedure ShowA(const Name: string; const A: array of AnsiChar);
var
  I: Integer;
begin
  Write(Name, ':');
  for I := 0 to High(A) do Write(' ', Ord(A[I]));
  WriteLn;
end;

procedure TakeC5(const X: TC5);
begin
  ShowC('TakeC5', X);
end;

procedure TakeA5(X: TA5);
begin
  ShowA('TakeA5', X);
end;

procedure Fill;
begin
  FillChar(C5, SizeOf(C5), $41);
  FillChar(A5, SizeOf(A5), $42);
  FillChar(CE, SizeOf(CE), $43);
  FillChar(AB, SizeOf(AB), $44);
end;

begin
  Fill; C5 := 'abcd'; ShowC('C5 abcd', C5);
  Fill; C5 := 'abcde'; ShowC('C5 abcde', C5);
  Fill; C5 := 'abc'; ShowC('C5 abc', C5);
  Fill; C5 := ''; ShowC('C5 empty', C5);
  Fill; C5 := 'a'; ShowC('C5 a', C5);
  Fill; C5 := S3; ShowC('C5 S3', C5);
  Fill; C5 := 'a'#128; ShowC('C5 a#128', C5);
  Fill; C5 := #233; ShowC('C5 #233', C5);
  Fill; C5 := 'x'#$20AC; ShowC('C5 x#$20AC', C5);
  C5b := 'abcde'; ShowC('C5b', C5b);
  Fill; A5 := 'abcd'; ShowA('A5 abcd', A5);
  Fill; A5 := 'ab'; ShowA('A5 ab', A5);
  Fill; A5 := 'a'#128; ShowA('A5 a#128', A5);
  Fill; A5 := #128; ShowA('A5 #128', A5);
  Fill; A5 := 'x'#$20AC; ShowA('A5 x#$20AC', A5);
  A5b := 'abcde'; ShowA('A5b', A5b);
  W3 := 'pq'; ShowC('W3', W3);
  Fill; CE := 'ab'; ShowC('CE', CE);
  Fill; AB := 'xyz'; WriteLn('AB ', Ord(AB[0]), ' ', Ord(AB[2]), ' ', Ord(AB[3]), ' ', Ord(AB[255]));
  ShowC('KC5', KC5);
  ShowA('KA5', KA5);
  ShowC('KC5b', KC5b);
  ShowC('KE', KE);
  ShowC('KOne', KOne);
  ShowC('K2[0]', K2[0]); ShowC('K2[1]', K2[1]); ShowC('K2[2]', K2[2]);
  ShowA('KA2[1]', KA2[1]); ShowA('KA2[2]', KA2[2]);
  TakeC5('pq');
  TakeA5('rst');
end.

(* Output:
C5 abcd: 97 98 99 100 0
C5 abcde: 97 98 99 100 101
C5 abc: 97 98 99 0 0
C5 empty: 0 0 0 0 0
C5 a: 97 0 0 0 0
C5 S3: 97 98 99 0 0
C5 a#128: 97 8364 0 0 0
C5 #233: 233 0 0 0 0
C5 x#$20AC: 120 8364 0 0 0
C5b: 97 98 99 100 101
A5 abcd: 97 98 99 100 0
A5 ab: 97 98 0 0 0
A5 a#128: 97 128 0 0 0
A5 #128: 128 0 0 0 0
A5 x#$20AC: 120 128 0 0 0
A5b: 97 98 99 100 101
W3: 112 113 0
CE: 97 98 0 0 0
AB 120 122 0 0
KC5: 97 98 99 0 0
KA5: 120 121 0 0 0
KC5b: 118 119 120 121 122
KE: 0 0 0 0 0
KOne: 113 0 0 0 0
K2[0]: 97 98 0 0
K2[1]: 99 100 101 0
K2[2]: 102 0 0 0
KA2[1]: 103 0 0
KA2[2]: 104 105 0
TakeC5: 112 113 0 0 0
TakeA5: 114 115 116 0 0
*)
