program WideCharSetWarnings;

{ W1050 where dcc64 37.0 gives it, in its words (TO-DO-PAS "Native Pascal: W1050 as dcc64 Gives It"): a set type of Char,
  WideChar, a type declared as one, or a subrange of Char from #127 or below, which is laid out over 0..255; not one from
  #128, nor of AnsiChar. A Char's value before in, a constant's too, whatever the set: a set of Char's, of AnsiChar's, a
  bracketed list of constants or of variables; an AnsiChar's not. }

{$APPTYPE CONSOLE}

type
  TMyChar = type Char;
  TCh = Char;
  TLetters = 'a'..'z';
  TCharSet = set of Char;
  TWideSet = set of WideChar;
  TMySet = set of TMyChar;
  TChSet = set of TCh;
  TLetterSet = set of 'a'..'z';
  TNamedSet = set of TLetters;
  TOneSet = set of #0..#0;
  TStraddleSet = set of #127..#128;
  THighSet = set of #128..#255;
  TAnsiSet = set of AnsiChar;

const
  KW: Char = 'w';

var
  S: TCharSet;
  L: TLetterSet;
  AnsiS: TAnsiSet;
  C: Char;
  A: AnsiChar;
  Sub: TLetters;
  B: Boolean;
  Declared: set of Char;
  H: THighSet;
begin
  C := 'c'; A := 'a'; Sub := 'b';
  S := ['a']; L := []; AnsiS := []; Declared := []; H := [];
  B := 'a' in S;
  B := C in S;
  B := C in AnsiS;
  B := C in L;
  B := C in ['a', 'b'];
  B := 'a' in ['a', 'b'];
  B := C in [C];
  B := C in [C, 'a'];
  B := C in [C] + ['z'];
  B := not (C in S);
  B := C in S + ['x'];
  B := Sub in S;
  B := KW in S;
  B := #300 in S;
  B := A in S;
  B := A in AnsiS;
  B := A in ['a', 'b'];
  B := A in [A];
  Writeln(B, SizeOf(TWideSet), SizeOf(TMySet), SizeOf(TChSet), SizeOf(TNamedSet), SizeOf(TOneSet), SizeOf(TStraddleSet), SizeOf(H));
end.
