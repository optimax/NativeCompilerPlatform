program CharArrayCopies;

// Copy of an array of characters of one index, as dcc64 37.0 copies it (TO-DO-PAS "Native Pascal: Copy of an Array of
// Characters"): of its characters as a string (from 0 up to its first #0, else all of them, #0 among them), from the
// string's index 1 whatever the array's bounds; an array of Char's a string, an array of AnsiChar's an AnsiString in the
// system's code page, which an overload of AnsiString takes and a Variant holds as a varString.

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TE = (eA, eB, eC);
  TMyAnsi = type AnsiChar;

const
  K: array[1..3] of Char = 'abc';
  KA: array[1..3] of AnsiChar = 'xyz';

var
  F1: array[1..4] of Char;
  F0: array[0..3] of Char;
  FE: array[TE] of Char;
  FN: array[-1..1] of Char;
  A1: array[1..4] of AnsiChar;
  A0: array[0..3] of AnsiChar;
  MA: array[1..3] of TMyAnsi;
  S: string;
  AStr: AnsiString;
  U8: UTF8String;
  SS: ShortString;
  V: Variant;

procedure Which(const X: string); overload;
begin
  WriteLn('string ', X, ' ', Length(X));
end;

procedure Which(const X: AnsiString); overload;
begin
  WriteLn('AnsiString ', X, ' ', Length(X), ' ', StringCodePage(X));
end;

procedure Show(const Title, X: string);
var
  I: Integer;
begin
  Write(Title, ' ', Length(X), ':');
  for I := 1 to Length(X) do Write(' ', Ord(X[I]));
  WriteLn;
end;

procedure ShowA(const Title: string; const X: AnsiString);
var
  I: Integer;
begin
  Write(Title, ' ', Length(X), ' ', StringCodePage(X), ':');
  for I := 1 to Length(X) do Write(' ', Ord(X[I]));
  WriteLn;
end;

begin
  F1[1] := 'a'; F1[2] := 'b'; F1[3] := #0; F1[4] := 'd';
  F0[0] := 'p'; F0[1] := 'q'; F0[2] := #0; F0[3] := 's';
  FE[eA] := 'x'; FE[eB] := 'y'; FE[eC] := 'z';
  FN[-1] := 'u'; FN[0] := 'v'; FN[1] := 'w';
  A1[1] := 'A'; A1[2] := 'B'; A1[3] := #0; A1[4] := 'D';
  A0[0] := 'P'; A0[1] := 'Q'; A0[2] := #0; A0[3] := 'S';
  MA[1] := 'm'; MA[2] := 'n'; MA[3] := 'o';
  Which(Copy(F1, 1, 2));
  Which(Copy(A1, 1, 2));
  Which(Copy(MA, 2, 2));
  Which(Copy(K, 2, 5));
  Which(Copy(KA, 2));
  Which(Copy(FN, 1, 2));
  Show('F1 1 4', Copy(F1, 1, 4));
  Show('F1 2 9', Copy(F1, 2, 9));
  Show('F1 3', Copy(F1, 3));
  Show('F0 1 4', Copy(F0, 1, 4));
  Show('F0 2', Copy(F0, 2));
  Show('F0 0 2', Copy(F0, 0, 2));
  Show('FE 2 2', Copy(FE, 2, 2));
  Show('FN 2', Copy(FN, 2));
  Show('F1 -1 2', Copy(F1, -1, 2));
  Show('F1 5 2', Copy(F1, 5, 2));
  Show('F1 2 -1', Copy(F1, 2, -1));
  ShowA('A1 1 4', Copy(A1, 1, 4));
  ShowA('A1 2', Copy(A1, 2));
  ShowA('A0 1 4', Copy(A0, 1, 4));
  ShowA('A0 2', Copy(A0, 2));
  S := Copy(A1, 1, 2);
  Show('S of A1', S);
  AStr := Copy(F1, 1, 2);
  ShowA('AStr of F1', AStr);
  U8 := Copy(A1, 2, 1);
  WriteLn('U8 ', Length(U8), ' ', StringCodePage(U8), ' ', U8);
  SS := Copy(A1, 1, 4);
  WriteLn('SS ', Length(SS), ' ', Ord(SS[3]), ' ', Ord(SS[4]));
  V := Copy(A1, 1, 2);
  WriteLn('V ', VarType(V), ' ', V);
  V := Copy(F1, 1, 2);
  WriteLn('V ', VarType(V), ' ', V);
  WriteLn(Copy(F1, 1, 2), Copy(A1, 1, 1), Copy(K, 1, 3), Length(Copy(A0, 1, 4)));
end.

(* Output:
string ab 2
AnsiString AB 2 1252
AnsiString no 2 1252
string bc 2
AnsiString yz 2 1252
string uv 2
F1 1 4 4: 97 98 0 100
F1 2 9 3: 98 0 100
F1 3 2: 0 100
F0 1 4 2: 112 113
F0 2 1: 113
F0 0 2 2: 112 113
FE 2 2 2: 121 122
FN 2 2: 118 119
F1 -1 2 2: 97 98
F1 5 2 0:
F1 2 -1 0:
A1 1 4 4 1252: 65 66 0 68
A1 2 3 1252: 66 0 68
A0 1 4 2 1252: 80 81
A0 2 1 1252: 81
S of A1 2: 65 66
AStr of F1 2 1252: 97 98
U8 1 65001 B
SS 4 0 68
V 256 AB
V 258 ab
abAabc2
*)
