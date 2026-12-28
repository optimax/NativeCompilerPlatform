program CharacterConstantsBeyondType;
{ Character constants beyond their type as dcc64 37.0 compiles them (TO-DO-PAS "Native Pascal: Character Constants Beyond
  Their Type as dcc64 Reports Them"). A WideChar constant above #$FF given to an AnsiChar is narrowed to Windows' ANSI code
  page's byte for it, or the byte that fits it best, with W1061 where that byte is another character: assigned, a typed
  constant's value, an argument, a typecast's, a case label, a set's element, Include's, a for loop's bound, an index of an
  array of AnsiChar and a comparison with an AnsiChar; a constant's name, its low byte. The values are those of code page
  1252, Windows' ANSI code page here, the compiling machine's for npas and dcc64 alike. A code beyond #$FFFF is a surrogate
  pair, two characters; Chr of an integer beyond a Char's codes wraps to 16 bits. }

{$APPTYPE CONSOLE}

const
  KC = #300;
  KE = #$20AC;
  KD = Succ(#300);
  KA: AnsiChar = #300;

type
  TAS = set of AnsiChar;

var
  A: AnsiChar;
  C: Char;
  S: TAS;
  W: string;
  Arr: array[AnsiChar] of Integer;

procedure TakeA(X: AnsiChar);
begin
  Writeln('TakeA ', Ord(X));
end;

procedure Show;
var
  I: Integer;
begin
  for I := 0 to 255 do
    if AnsiChar(I) in S then Write(I, ' ');
  Writeln;
end;

begin
  A := #300;
  Write(Ord(A), ' ');
  A := #$20AC;
  Write(Ord(A), ' ');
  A := #$100;
  Write(Ord(A), ' ');
  A := #$3A9;
  Write(Ord(A), ' ');
  A := #$2019;
  Write(Ord(A), ' ');
  A := #$80;
  Write(Ord(A), ' ');
  A := #$FFFF;
  Write(Ord(A), ' ');
  A := #$D800;
  Writeln(Ord(A));
  A := KC;
  Write(Ord(A), ' ');
  A := KE;
  Write(Ord(A), ' ');
  A := KD;
  Write(Ord(A), ' ');
  A := (KC);
  Write(Ord(A), ' ');
  Writeln(Ord(KA));
  A := Succ(#300);
  Write(Ord(A), ' ');
  A := Succ(KC);
  Write(Ord(A), ' ');
  A := Chr(300);
  Write(Ord(A), ' ');
  A := Char(300);
  Write(Ord(A), ' ');
  A := High(Char);
  Writeln(Ord(A));
  TakeA(#300);
  TakeA(#$20AC);
  TakeA(KC);
  TakeA(KE);
  Writeln(Ord(AnsiChar(#300)), ' ', Ord(AnsiChar(#$20AC)), ' ', Ord(AnsiChar(KC)), ' ', Ord(AnsiChar(KE)), ' ', Ord(AnsiChar(Succ(#300))));
  A := 'I';
  case A of
    #300: Writeln('case #300');
  else
    Writeln('case else');
  end;
  case A of
    KC: Writeln('case KC');
  else
    Writeln('case else');
  end;
  A := ',';
  case A of
    KC: Writeln('case KC');
  else
    Writeln('case else');
  end;
  A := #$80;
  case A of
    #$20AC: Writeln('case #$20AC');
  else
    Writeln('case else');
  end;
  S := [#$100, #300];
  Show;
  S := [KC];
  Show;
  S := [#$3A9..#$3A9, 'a'..#$20AC];
  Show;
  S := [];
  Include(S, #300);
  Show;
  A := 'I';
  C := 'I';
  Writeln(A in [#300], ' ', C in [#300]);
  A := #$80;
  Writeln(A = #$20AC, ' ', A = KE, ' ', #$20AC = A, ' ', A <> #$20AC);
  Arr[#$20AC] := 5;
  Arr[KE] := 6;
  Writeln(Arr[#$80], ' ', Arr[#$AC]);
  for A := #300 to 'K' do
    Write(Ord(A), ' ');
  Writeln;
  W := #70000;
  Writeln(Length(W), ' ', Ord(W[1]), ' ', Ord(W[2]));
  W := 'a'#$10FFFF'b';
  Writeln(Length(W), ' ', Ord(W[2]), ' ', Ord(W[3]));
  W := #$10000;
  Writeln(Length(W), ' ', Ord(W[1]), ' ', Ord(W[2]));
  W := #$100000041;
  Writeln(W);
  C := Chr(70000);
  Write(Ord(C), ' ');
  C := Chr(-1);
  Write(Ord(C), ' ');
  C := Chr(65536);
  Writeln(Ord(C));
end.
(* Output:
73 128 65 79 146 128 63 63
44 172 45 44 73
105 105 73 73 63
TakeA 73
TakeA 128
TakeA 44
TakeA 172
73 128 44 172 105
case #300
case else
case KC
case #$20AC
65 73 
44 
79 97 98 99 100 101 102 103 104 105 106 107 108 109 110 111 112 113 114 115 116 117 118 119 120 121 122 123 124 125 126 127 128 
73 
TRUE TRUE
TRUE FALSE TRUE FALSE
5 6
73 74 75 
2 55300 56688
4 56319 57343
2 55296 56320
A
4464 65535 0
*)
