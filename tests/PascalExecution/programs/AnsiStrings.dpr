program AnsiStrings;
{ AnsiString, UTF8String, RawByteString and AnsiString(1252): converted to and from string in their code pages, joined,
  compared (as bytes in one code page, as strings across two), indexed (a character changed in one copy and not the
  other), Length, Copy, Pos, Delete, Insert, SetLength, SetString, Concat, PAnsiChar, Pointer, StringCodePage,
  SetCodePage, UTF8Encode, UTF8ToString, for-in, case and Write; and Move and FillChar. }
type
  Latin1String = type AnsiString(1252);

var
  A, B: AnsiString;
  L, M: Latin1String;
  U: UTF8String;
  R: RawByteString;
  S: string;
  C: AnsiChar;
  I, K: Integer;
  P: PAnsiChar;
  Buffer: array[0..7] of Byte;

procedure ShowBytes(const X: RawByteString);
var
  Ch: AnsiChar;
begin
  Write(StringCodePage(X), ':');
  for Ch in X do
    Write(' ', Ord(Ch));
  WriteLn;
end;

function Kind(const Word: AnsiString): string;
begin
  case Word of
    'apple': Result := 'fruit';
    'carrot': Result := 'vegetable';
  else
    Result := 'other';
  end;
end;

begin
  A := 'Hello';
  B := A + ', World!';
  WriteLn(B, ' ', Length(B), ' ', Length(A + B));
  L := 'caf' + #$E9;
  U := 'caf' + #$E9;
  WriteLn(Length(L), ' ', Length(U), ' ', Ord(L[4]), ' ', Ord(U[4]), ' ', Ord(U[5]));
  ShowBytes(L);
  ShowBytes(U);
  S := U;
  WriteLn(Length(S), ' ', Ord(S[4]), ' ', S = L, ' ', L = U, ' ', U = 'caf' + #$E9);
  M := L;
  M[1] := 'C';
  WriteLn(Copy(M, 1, 3), ' ', Copy(L, 1, 3), ' ', M = L, ' ', M > L, ' ', Ord(M[4]));
  A := 'abc';
  B := 'abd';
  WriteLn(A < B, ' ', A = 'abc', ' ', 'abc' = A, ' ', A <> B, ' ', B >= A, ' ', A = '', ' ', '' = B);
  A := '';
  WriteLn(Length(A), ' ', A = '', ' ', Pointer(A) = nil);
  A := 'Hello, World!';
  WriteLn(Pos('World', A), ' ', Pos('xyz', A), ' ', Pos('l', A, 5), ' ', Copy(A, 8, 5), '|', Copy(A, 20, 2), '|');
  Delete(A, 1, 7);
  WriteLn(A, ' ', Length(A));
  Insert('Big ', A, 1);
  WriteLn(A);
  SetLength(A, 3);
  WriteLn(A, ' ', Length(A));
  SetLength(A, 5);
  WriteLn(Length(A), ' ', Ord(A[5]));
  A := 'Pascal';
  P := PAnsiChar(A);
  WriteLn(P[0], P[5], ' ', Ord(P[6]), ' ', AnsiString(P));
  SetString(B, P + 1, 3);
  WriteLn(B);
  K := 0;
  for C in A do
    if C = 'a' then
      Inc(K);
  WriteLn(K);
  WriteLn(Kind('apple'), ' ', Kind('carrot'), ' ', Kind('nut'));
  R := U;
  ShowBytes(R);
  R := L;
  WriteLn(StringCodePage(R), ' ', StringCodePage(U), ' ', StringCodePage(L));
  S := UTF8ToString(UTF8Encode('x' + #$E9));
  WriteLn(Length(S), ' ', Ord(S[2]), ' ', Length(UTF8Encode(S)));
  R := L;
  SetCodePage(R, 65001, True);
  ShowBytes(R);
  SetCodePage(R, 1252, False);
  WriteLn(Length(R), ' ', StringCodePage(R));
  L := U + '!';
  WriteLn(Length(L), ' ', Ord(L[4]));
  S := 'n' + L;
  WriteLn(Length(S), ' ', Concat(A, '-', A));
  S := L + S;
  WriteLn(Length(S));
  FillChar(Buffer, SizeOf(Buffer), 7);
  Move(A[1], Buffer[2], 3);
  for I := 0 to 7 do
    Write(' ', Buffer[I]);
  WriteLn;
  WriteLn(A, ' ', L = 'caf' + #$E9 + '!');
  U := 'x' + #$3A9;
  L := U;
  WriteLn(L = U, ' ', Length(L), ' ', Length(U));
end.

(* Output:
Hello, World! 13 18
4 5 233 195 169
1252: 99 97 102 233
65001: 99 97 102 195 169
4 233 TRUE TRUE TRUE
Caf caf FALSE FALSE 233
TRUE TRUE TRUE TRUE TRUE FALSE FALSE
0 TRUE TRUE
8 0 11 World||
World! 6
Big World!
Big 3
5 0
Pl 0 Pascal
asc
2
fruit vegetable other
65001: 99 97 102 195 169
1252 65001 1252
2 233 3
65001: 99 97 102 195 169
5 1252
5 233
6 Pascal-Pascal
11
 7 7 80 97 115 7 7 7
Pascal TRUE
FALSE 2 3
*)
