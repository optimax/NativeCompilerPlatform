program ListElementNames;

{ in of a bracketed list of values that are not all constants, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal:
  AnsiChar Named in E2010 of in of Non-Constant Characters"): E2010 where the value is not of a type compatible with the
  list's elements, a character type named AnsiChar (I in [C], E in [C, 'a'], I in [C] + ['a']), another its own name
  (C in [I], C in [E]); E2010 at an element of a type not compatible with the first's ([C, I], [J, C]). }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TChars = 'a'..'z';

var
  I, J: Integer;
  E: TColor;
  C: Char;
  A: AnsiChar;
  W: WideChar;
  Sub: TChars;
  B: Boolean;
begin
  I := 1; J := 2; E := Red; C := 'c'; A := 'a'; W := 'w'; Sub := 'b';
  B := I in [C];
  B := E in [C, 'a'];
  B := I in ['a', C];
  B := I in [A];
  B := I in [W];
  B := I in [C..'z'];
  B := I in ['a'..C];
  B := I in [Succ(C)];
  B := I in [Sub];
  B := Red in [C];
  B := 1 in [C];
  B := I in [C] + ['a'];
  B := not (I in [C]);
  B := C in [I];
  B := C in [E];
  B := E in [I];
  B := I in [E..Blue];
  B := I in [C, I];
  B := I in [J, C];
  B := I in [J];
  B := A in [A, 'b'];
  Writeln(B);
end.
