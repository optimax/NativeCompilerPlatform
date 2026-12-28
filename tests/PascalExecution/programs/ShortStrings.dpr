program ShortStrings;
{ ShortString and string[N]: assigned (cut to N), copied as values, converted to and from string and AnsiString,
  indexed (the length at 0), compared, joined, Length, High, SizeOf, Copy, Pos, Delete, Insert, SetLength, for-in, a
  typed constant, a var parameter and a function's result. }
type
  TName = string[5];

var
  S, T: ShortString;
  N: TName;
  A: AnsiString;
  U: string;
  C: AnsiChar;
  I: Integer;

const
  Greeting: string[10] = 'Hi there';

function Twice(const X: TName): ShortString;
begin
  Result := X + X;
end;

procedure Fill(var X: ShortString; Count: Integer);
var
  I: Integer;
begin
  X := '';
  for I := 1 to Count do
    X := X + Chr(Ord('a') + I - 1);
end;

begin
  S := 'Hello';
  T := S;
  T[1] := 'J';
  WriteLn(S, ' ', T, ' ', Length(S), ' ', Ord(S[0]), ' ', High(S), ' ', SizeOf(S));
  N := 'abcdefgh';
  WriteLn(N, ' ', Length(N), ' ', High(N), ' ', SizeOf(N), ' ', SizeOf(TName));
  N := S;
  WriteLn(N, ' ', N = S, ' ', N < T, ' ', S <> T, ' ', S = 'Hello');
  U := S + ', ' + T;
  WriteLn(U, ' ', Length(U));
  A := S;
  S := A + '!';
  WriteLn(S, ' ', Length(S));
  WriteLn(Copy(S, 2, 3), ' ', Pos('lo', S), ' ', Pos('x', S));
  Delete(S, 2, 2);
  WriteLn(S);
  Insert('el', S, 2);
  WriteLn(S);
  N := 'abc';
  Insert('XYZ', N, 2);
  WriteLn(N);
  SetLength(S, 4);
  WriteLn(S, ' ', Length(S));
  I := 0;
  for C in S do
    if C = 'l' then
      Inc(I);
  WriteLn(I);
  WriteLn(Greeting, ' ', Length(Greeting));
  WriteLn(Twice('ab'), ' ', Twice(N));
  Fill(T, 7);
  WriteLn(T);
  S[0] := #3;
  WriteLn(S);
  U := S;
  WriteLn(U = 'Hel', ' ', S = U);
end.

(* Output:
Hello Jello 5 5 255 256
abcde 5 5 6 6
Hello TRUE TRUE TRUE TRUE
Hello, Jello 12
Hello! 6
ell 4 0
Hlo!
Hello!
aXYZb
Hell 4
2
Hi there 8
abab aXYZbaXYZb
abcdefg
Hel
TRUE TRUE
*)
