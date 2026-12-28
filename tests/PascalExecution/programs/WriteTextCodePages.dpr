program WriteTextCodePages;

// Write of byte strings, short strings, AnsiChars, arrays and pointers of them, strings, WideStrings, Chars, variants and
// character constants to a text file of each code page, and to Output, as dcc64 37.0 writes them (TO-DO-PAS "Native
// Pascal: WriteLn of an AnsiString's Non-ASCII Bytes", its probes), the file's bytes shown: each value's text converted
// to the file's code page (an AnsiString's #200 the byte $C8 in a file of the ANSI code page, C3 88 in UTF-8's, the best
// fit 'E' in 1251's); an AnsiChar, and a constant #128 to #255 written in decimal or in one or two hexadecimal digits,
// the character the ANSI code page makes of its byte (#128 and AnsiChar(#$8A) the euro sign and S with caron of 1252),
// #$0080 a Char; a width counting the bytes a string's or an AnsiChar's text takes in the file's code page (A:4 of #200'a'
// one space in UTF-8), a Char's the one character; and Write without a file in the code page SetTextCodePage gives
// Output (1251's 'E' for #200). npas's Output is UTF-8 where dcc64's is the console's code page (Language Reference,
// section 9, item 1), so the program gives Output a code page before it writes a character from #128 there.
// dcc64 37.0 prints the same, in a program built with {$O-} and with {$O+}.

{$APPTYPE CONSOLE}

uses System.SysUtils;

type
  TA1251 = type AnsiString(1251);
  TAA = array[0..2] of AnsiChar;
  TCA = array[0..2] of Char;

const
  K1 = #200;
  K2 = #$C8;
  K3 = #$00C8;
  K5: AnsiChar = #200;
  K6: Char = #200;
  K7 = #128;
  K8 = #$80;
  K9 = #$0080;
  Pages: array[0..3] of Integer = (0, 65001, 1251, 437);

var
  A: AnsiString; A51: TA1251; U: UTF8String; R: RawByteString;
  SS: ShortString; AC: AnsiChar; AA: TAA; CA: TCA; PA: PAnsiChar; PC: PChar; S, S2: string; W: WideString; C: Char;
  V: Variant;
  I: Integer;

procedure Dump(const Name: string; CodePage: Integer);
var
  F: Text;
  B: file of Byte;
  X: Byte;
  T: string;
begin
  AssignFile(F, ParamStr(0) + '.txt');
  Rewrite(F);
  if CodePage <> 0 then SetTextCodePage(F, CodePage);
  case Name[1] of
    'A': Write(F, A, '|', A51, '|', U, '|', R, '|', SS, '|', AC, '|', AA, '|', PA);
    'S': Write(F, S, '|', W, '|', C, '|', CA, '|', PC, '|', V);
    'K': Write(F, AnsiString(#200), '|', TA1251(#$0418), '|', UTF8String(#$00E9), '|', #200, '|', #$00E9, '|', #128, '|', AnsiChar(#$8A));
    'a': Write(F, A:4, '|', A51:4, '|', U:4, '|', SS:4, '|', AC:3, '|', AA:4, '|', PA:4);
    's': Write(F, S:5, '|', W:5, '|', C:3, '|', CA:4, '|', PC:5, '|', V:4, '|', #$00E9:3, '|', #200:3);
    'l': Write(F, #200:3, '|', #$C8:3, '|', #$00C8:3, '|', K1:3, '|', K2:3, '|', K3:3);
    't': Write(F, K5:3, '|', K6:3, '|', K7:3, '|', K8:3, '|', K9:3, '|', #128:3, '|', #$80:3, '|', #$0080:3);
    'c': Write(F, Chr(200):3, '|', AnsiChar(200):3, '|', Char(200):3, '|', #200#201:3, '|', #127:3, '|', #255:3);
    'j': Write(F, #$C8#$C9:3, '|', #$00C8#$00C9:3, '|', #128#129:4, '|', #$0080'a':4, '|', 'a'#200:4);
  end;
  CloseFile(F);
  AssignFile(B, ParamStr(0) + '.txt');
  Reset(B);
  T := '';
  while not Eof(B) do
  begin
    Read(B, X);
    T := T + ' ' + IntToHex(X, 2);
  end;
  CloseFile(B);
  Erase(B);
  WriteLn(Name, ' ', CodePage, ':', T);
end;

begin
  A := #200'a';
  A51 := TA1251(#$0418'c');
  U := UTF8String(#$00E9'f');
  R := A51;
  SS := #200'g';
  AC := #202;
  AA := #203'i'#0;
  CA := #$0418'i'#0;
  PA := PAnsiChar(A);
  S := #$00E9#$0418'j';
  PC := PChar(S);
  W := #$00E9#$0418'k';
  C := #$0418;
  V := A51;
  for I := 0 to 3 do
  begin
    Dump('A', Pages[I]);
    Dump('S', Pages[I]);
    Dump('K', Pages[I]);
    Dump('a', Pages[I]);
    Dump('s', Pages[I]);
  end;
  { Character constants and casts, in UTF-8: the AnsiChars' widths count their bytes, the Chars' one character. }
  Dump('l', 65001);
  Dump('t', 65001);
  Dump('c', 65001);
  Dump('j', 65001);
  Dump('t', 1251);
  { Write without a file, in the code page given Output: 1251's best fits, ASCII, then UTF-8. }
  S2 := #$00E9#$0160'j';
  SetTextCodePage(Output, 1251);
  WriteLn('1251: [', A, '|', S2, '|', #200, '|', #200:3, '|', AnsiChar(#$8A), '|', #$00E9:3, '|', S2:5, ']');
  Write(Output, '1251 to Output: [', A, '|', S2, '|', #200:3, ']');
  WriteLn;
  SetTextCodePage(Output, 65001);
  WriteLn('65001: [', A:4, '|', A51:4, '|', U:4, '|', SS:4, '|', AC:3, '|', S:5, '|', C:3, '|', #200:3, '|', #128, ']');
end.

(* Output:
A 0: C8 61 7C 3F 63 7C E9 66 7C 3F 63 7C C8 67 7C CA 7C CB 69 7C C8 61
S 0: E9 3F 6A 7C E9 3F 6B 7C 3F 7C 3F 69 7C E9 3F 6A 7C 3F 63
K 0: C8 7C 3F 7C E9 7C C8 7C E9 7C 80 7C 8A
a 0: 20 20 C8 61 7C 20 20 3F 63 7C 20 20 E9 66 7C 20 20 C8 67 7C 20 20 CA 7C 20 20 CB 69 7C 20 20 C8 61
s 0: 20 20 E9 3F 6A 7C 20 20 E9 3F 6B 7C 20 20 3F 7C 20 20 3F 69 7C 20 20 E9 3F 6A 7C 20 20 3F 63 7C 20 20 E9 7C 20 20 C8
A 65001: C3 88 61 7C D0 98 63 7C C3 A9 66 7C D0 98 63 7C C3 88 67 7C C3 8A 7C C3 8B 69 7C C3 88 61
S 65001: C3 A9 D0 98 6A 7C C3 A9 D0 98 6B 7C D0 98 7C D0 98 69 7C C3 A9 D0 98 6A 7C D0 98 63
K 65001: C3 88 7C D0 98 7C C3 A9 7C C3 88 7C C3 A9 7C E2 82 AC 7C C5 A0
a 65001: 20 C3 88 61 7C 20 D0 98 63 7C 20 C3 A9 66 7C 20 C3 88 67 7C 20 C3 8A 7C 20 C3 8B 69 7C 20 C3 88 61
s 65001: C3 A9 D0 98 6A 7C C3 A9 D0 98 6B 7C 20 20 D0 98 7C 20 D0 98 69 7C C3 A9 D0 98 6A 7C 20 D0 98 63 7C 20 20 C3 A9 7C 20 C3 88
A 1251: 45 61 7C C8 63 7C 65 66 7C C8 63 7C 45 67 7C 45 7C 45 69 7C 45 61
S 1251: 65 C8 6A 7C 65 C8 6B 7C C8 7C C8 69 7C 65 C8 6A 7C C8 63
K 1251: 45 7C C8 7C 65 7C 45 7C 65 7C 88 7C 53
a 1251: 20 20 45 61 7C 20 20 C8 63 7C 20 20 65 66 7C 20 20 45 67 7C 20 20 45 7C 20 20 45 69 7C 20 20 45 61
s 1251: 20 20 65 C8 6A 7C 20 20 65 C8 6B 7C 20 20 C8 7C 20 20 C8 69 7C 20 20 65 C8 6A 7C 20 20 C8 63 7C 20 20 65 7C 20 20 45
A 437: 45 61 7C 3F 63 7C 82 66 7C 3F 63 7C 45 67 7C 45 7C 45 69 7C 45 61
S 437: 82 3F 6A 7C 82 3F 6B 7C 3F 7C 3F 69 7C 82 3F 6A 7C 3F 63
K 437: 45 7C 3F 7C 82 7C 45 7C 82 7C 3F 7C 53
a 437: 20 20 45 61 7C 20 20 3F 63 7C 20 20 82 66 7C 20 20 45 67 7C 20 20 45 7C 20 20 45 69 7C 20 20 45 61
s 437: 20 20 82 3F 6A 7C 20 20 82 3F 6B 7C 20 20 3F 7C 20 20 3F 69 7C 20 20 82 3F 6A 7C 20 20 3F 63 7C 20 20 82 7C 20 20 45
l 65001: 20 C3 88 7C 20 C3 88 7C 20 20 C3 88 7C 20 C3 88 7C 20 C3 88 7C 20 20 C3 88
t 65001: 20 C3 88 7C 20 20 C3 88 7C E2 82 AC 7C E2 82 AC 7C 20 20 C2 80 7C E2 82 AC 7C E2 82 AC 7C 20 20 C2 80
c 65001: 20 20 C3 88 7C 20 C3 88 7C 20 20 C3 88 7C C3 88 C3 89 7C 20 20 7F 7C 20 C3 BF
j 65001: C3 88 C3 89 7C C3 88 C3 89 7C E2 82 AC C2 81 7C 20 C2 80 61 7C 20 61 C3 88
t 1251: 20 20 45 7C 20 20 45 7C 20 20 88 7C 20 20 88 7C 20 20 3F 7C 20 20 88 7C 20 20 88 7C 20 20 3F
1251: [Ea|eSj|E|  E|S|  e|  eSj]
1251 to Output: [Ea|eSj|  E]
65001: [ Èa| Иc| éf| Èg| Ê|éИj|  И| È|€]
*)
