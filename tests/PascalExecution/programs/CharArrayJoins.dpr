program CharArrayJoins;

// + of an array of AnsiChar and a character constant or another array of AnsiChar, as dcc64 37.0 joins it (TO-DO-PAS
// "Native Pascal: An Array of AnsiChar Joined to a Constant as a ShortString"): the arrays' characters (from 0 up to the
// first #0, else all of them, #0 among them) and the constants' bytes in the ANSI code page (#200 itself, #300 and a
// constant's name of it the byte that fits best, #$20AC its byte), a ShortString where the join may hold at most 254
// characters, which an overload of ShortString takes and a Variant holds as a varString, an AnsiString beyond.

{$APPTYPE CONSOLE}

uses System.Variants;

type
  TMyAnsi = type AnsiChar;

const
  KA: array[1..3] of AnsiChar = 'xyz';
  KC = 'k';
  KW = #300;

var
  A1: array[1..4] of AnsiChar;
  A0: array[0..3] of AnsiChar;
  PA: packed array[1..4] of AnsiChar;
  MA: array[1..3] of TMyAnsi;
  Big: array[1..200] of AnsiChar;
  SS: ShortString;
  S5: string[5];
  AStr: AnsiString;
  S: string;
  V: Variant;
  I: Integer;

procedure Which(const X: AnsiString); overload;
begin
  WriteLn('AnsiString ', Length(X));
end;

procedure Which(const X: ShortString); overload;
begin
  WriteLn('ShortString ', X);
end;

procedure Show(const Title: string; const X: ShortString);
var
  I: Integer;
begin
  Write(Title, ' ', Length(X), ':');
  for I := 1 to Length(X) do Write(' ', Ord(X[I]));
  WriteLn;
end;

begin
  A1[1] := 'A'; A1[2] := 'B'; A1[3] := #0; A1[4] := 'D';
  A0[0] := 'P'; A0[1] := 'Q'; A0[2] := #0; A0[3] := 'S';
  PA[1] := 'w'; PA[2] := 'x'; PA[3] := 'y'; PA[4] := 'z';
  MA[1] := 'm'; MA[2] := 'n'; MA[3] := 'o';
  for I := 1 to 200 do Big[I] := AnsiChar(Ord('a') + I mod 26);
  Show('''x'' + A1', 'x' + A1);
  Show('A0 + ''x''', A0 + 'x');
  Show('A1 + ''x''', A1 + 'x');
  Show('A1 + A1', A1 + A1);
  Show('PA + ''x''', PA + 'x');
  Show('A1 + A0', A1 + A0);
  Show('A0 + A1', A0 + A1);
  Show('A1 + MA', A1 + MA);
  Show('KA + KC', KA + KC);
  Show('A1 + #200', A1 + #200);
  Show('A1 + #128', A1 + #128);
  Show('A1 + #$20AC', A1 + #$20AC);
  Show('A1 + #300', A1 + #300);
  Show('A1 + KW', A1 + KW);
  Show('A1 + ''x'' + ''y''', A1 + 'x' + 'y');
  Show('''x'' + A1 + ''y''', 'x' + A1 + 'y');
  Show('A1 + ''x'' + A0', A1 + 'x' + A0);
  Show('(A1 + ''x'') + ''yz''', (A1 + 'x') + 'yz');
  Show('''yz'' + (A1 + ''x'')', 'yz' + (A1 + 'x'));
  Show('(A1 + ''x'') + (A0 + ''y'')', (A1 + 'x') + (A0 + 'y'));
  Show('(A1 + ''x'') + #301', (A1 + 'x') + #301);
  WriteLn(Length(Big + 'x'), ' ', Length(Big + Big), ' ', Length('x' + Big + Big), ' ', Length((Big + Big) + 'x'));
  Show('Big + Big', Big + Big);
  SS := A1 + 'x';
  Show('SS', SS);
  S5 := PA + 'x';
  Show('S5', S5);
  AStr := A1 + 'x';
  WriteLn('AStr ', Length(AStr), ' ', StringCodePage(AStr));
  AStr := Big + Big;
  WriteLn('AStr ', Length(AStr), ' ', StringCodePage(AStr));
  S := PA + '!';
  WriteLn('S ', S, ' ', Length(S));
  S := Big + 'x' + Big;
  WriteLn('S ', Length(S));
  V := PA + 'x';
  WriteLn('V ', VarType(V), ' ', V);
  Which(PA + 'x');
  Which(A0 + A0);
  Which(Big + Big);
  WriteLn(PA + '!', ' ', (PA + '?')[5], ' ', Length(PA + PA));
  if PA + '!' = 'wxyz!' then WriteLn('equal');
  if A0 + 'S' = AStr then WriteLn('equal') else WriteLn('unequal');
end.

(* Output:
'x' + A1 5: 120 65 66 0 68
A0 + 'x' 3: 80 81 120
A1 + 'x' 5: 65 66 0 68 120
A1 + A1 8: 65 66 0 68 65 66 0 68
PA + 'x' 5: 119 120 121 122 120
A1 + A0 6: 65 66 0 68 80 81
A0 + A1 6: 80 81 65 66 0 68
A1 + MA 7: 65 66 0 68 109 110 111
KA + KC 4: 120 121 122 107
A1 + #200 5: 65 66 0 68 200
A1 + #128 5: 65 66 0 68 128
A1 + #$20AC 5: 65 66 0 68 128
A1 + #300 5: 65 66 0 68 73
A1 + KW 5: 65 66 0 68 73
A1 + 'x' + 'y' 6: 65 66 0 68 120 121
'x' + A1 + 'y' 6: 120 65 66 0 68 121
A1 + 'x' + A0 7: 65 66 0 68 120 80 81
(A1 + 'x') + 'yz' 7: 65 66 0 68 120 121 122
'yz' + (A1 + 'x') 7: 121 122 65 66 0 68 120
(A1 + 'x') + (A0 + 'y') 8: 65 66 0 68 120 80 81 121
(A1 + 'x') + #301 6: 65 66 0 68 120 105
201 400 401 401
Big + Big 255: 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 97 98 99 100
SS 5: 65 66 0 68 120
S5 5: 119 120 121 122 120
AStr 5 1252
AStr 400 1252
S wxyz! 5
S 401
V 256 wxyzx
ShortString wxyzx
ShortString PQPQ
AnsiString 400
wxyz! ? 8
equal
unequal
*)
