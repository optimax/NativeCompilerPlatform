program PCharDifference;
{ The difference of two PChars (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's: their distance in
  characters, not in bytes; a PAnsiChar's in bytes, which are its characters. }
var
  S, Token: string;
  P, Q, Start: PChar;
  Bytes: array[0..7] of AnsiChar;
  U, V: PAnsiChar;
begin
  S := 'Hello, wide world';
  P := PChar(S);
  Q := P + 7;
  WriteLn(Q - P, ' ', P - Q, ' ', Q^);
  { The words of a string, as a scanner of PChars finds them. }
  P := PChar(S);
  while P^ <> #0 do
  begin
    while P^ = ' ' do
      Inc(P);
    Start := P;
    while (P^ <> ' ') and (P^ <> #0) do
      Inc(P);
    SetString(Token, Start, P - Start);
    WriteLn(Start - PChar(S), ' ', P - Start, ' ', Token);
  end;
  U := @Bytes[1];
  V := @Bytes[6];
  WriteLn(V - U);
end.
(* Output:
7 -7 w
0 6 Hello,
7 4 wide
12 5 world
5
*)
