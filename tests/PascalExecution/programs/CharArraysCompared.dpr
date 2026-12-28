program CharArraysCompared;

{$APPTYPE CONSOLE}

// Arrays of characters compared as dcc64 37.0 compares them (TO-DO-PAS "Native Pascal: Character Arrays Compared With
// Pointers and Each Other"): on the left beside a static array of its size, element by element of the left one's
// characters, unsigned, all of them, #0 among them (an array of Char beside an array of AnsiChar, of Byte, of Word or of
// Integer of its size by words), and a zero-based one beside a pointer or nil by its address, in a routine, a method and
// the main block. The output is dcc64's.

(* Output:
A = A2 FALSE
A = A3 TRUE
A < A2 TRUE
A > A2 FALSE
A <> A3 FALSE
wide A > A2 TRUE A < A2 FALSE
AA4 < AB4 TRUE AA4 >= AB4 FALSE
AA4 > AB4 TRUE
AA = B8 TRUE
A = AA FALSE
A = W4 FALSE
C1 = C1 TRUE
PC = A TRUE A = PC TRUE
P = A TRUE A = nil FALSE
AA = PA TRUE PA = AA TRUE
A = PA FALSE
A = PI TRUE
A <> nil TRUE
A = AA TRUE AA = A TRUE
A = W4 TRUE A = B8 TRUE
A < AA2 FALSE A > AA2 TRUE
A < W4 FALSE A > W4 TRUE
A < B8 FALSE A > B8 TRUE
AA < AA2 TRUE AA > AA2 FALSE
AA < B8 TRUE AA > B8 FALSE
C1 < C2 TRUE C1 = C2 FALSE
X1 = AA FALSE
A = I2 FALSE
method TRUE FALSE TRUE
*)

type
  TCA = array[0..3] of Char;
  TCA2 = array[0..3] of Char;
  TAA = array[0..7] of AnsiChar;
  TAA4 = array[0..3] of AnsiChar;
  TB8 = array[0..7] of Byte;
  TC1 = array[1..4] of Char;
  TW4 = array[0..3] of Word;
  TA1 = array[1..8] of AnsiChar;
  TI2 = array[0..1] of Integer;
  THolder = class
    Chars: TCA;
    procedure Compare(const Other: TCA; P: PChar);
  end;

procedure THolder.Compare(const Other: TCA; P: PChar);
begin
  WriteLn('method ', Chars = Other, ' ', Chars < Other, ' ', Chars = P);
end;

procedure Elements;
var
  A, A2: TCA; A3: TCA2; AA: TAA; AA4, AB4: TAA4; B8: TB8; C1: TC1; W4: TW4;
  P: Pointer; PC: PChar; PA: PAnsiChar; PI: PInteger;
begin
  A := 'ab'#0'x'; A2 := 'ab'#0'y'; A3 := 'ab'#0'x';
  WriteLn('A = A2 ', A = A2);
  WriteLn('A = A3 ', A = A3);
  WriteLn('A < A2 ', A < A2);
  WriteLn('A > A2 ', A > A2);
  WriteLn('A <> A3 ', A <> A3);
  A[0] := #$0100; A2[0] := #$00FF;
  WriteLn('wide A > A2 ', A > A2, ' A < A2 ', A < A2);
  AA4 := 'abc'#0; AB4 := 'abd'#0;
  WriteLn('AA4 < AB4 ', AA4 < AB4, ' AA4 >= AB4 ', AA4 >= AB4);
  AA4[0] := #$80; AB4[0] := #$7F;
  WriteLn('AA4 > AB4 ', AA4 > AB4);
  FillChar(AA, SizeOf(AA), 0); FillChar(B8, SizeOf(B8), 0); FillChar(W4, SizeOf(W4), 0);
  WriteLn('AA = B8 ', AA = B8);
  WriteLn('A = AA ', A = AA);
  WriteLn('A = W4 ', A = W4);
  C1 := 'abcd';
  WriteLn('C1 = C1 ', C1 = C1);
  PC := @A[0]; P := @A; PA := @AA[0];
  WriteLn('PC = A ', PC = A, ' A = PC ', A = PC);
  WriteLn('P = A ', P = A, ' A = nil ', A = nil);
  WriteLn('AA = PA ', AA = PA, ' PA = AA ', PA = AA);
  WriteLn('A = PA ', A = PA);
  PI := @A;
  WriteLn('A = PI ', A = PI);
  WriteLn('A <> nil ', A <> nil);
end;

var
  A: TCA; AA, AA2: TAA; B8: TB8; W4: TW4; C1, C2: TC1; X1: TA1; I2: TI2; Holder: THolder;
begin
  Elements;
  A := 'abcd';
  Move(A, AA, 8);
  Move(A, W4, 8);
  Move(A, B8, 8);
  WriteLn('A = AA ', A = AA, ' AA = A ', AA = A);
  WriteLn('A = W4 ', A = W4, ' A = B8 ', A = B8);
  A[0] := #$0100;
  Move(A, AA, 8);
  AA2 := AA; AA2[0] := #$FF; AA2[1] := #$00;
  WriteLn('A < AA2 ', A < AA2, ' A > AA2 ', A > AA2);
  Move(AA2, W4, 8);
  WriteLn('A < W4 ', A < W4, ' A > W4 ', A > W4);
  Move(AA2, B8, 8);
  WriteLn('A < B8 ', A < B8, ' A > B8 ', A > B8);
  WriteLn('AA < AA2 ', AA < AA2, ' AA > AA2 ', AA > AA2);
  WriteLn('AA < B8 ', AA < B8, ' AA > B8 ', AA > B8);
  C1 := 'abcd'; C2 := 'abce';
  WriteLn('C1 < C2 ', C1 < C2, ' C1 = C2 ', C1 = C2);
  X1 := 'abcdefgh';
  WriteLn('X1 = AA ', X1 = AA);
  FillChar(I2, SizeOf(I2), 0);
  WriteLn('A = I2 ', A = I2);
  Holder := THolder.Create;
  Holder.Chars := 'abcd';
  Holder.Compare('abcd', @Holder.Chars[0]);
  Holder.Free;
end.
