program CharNilOperands;

{ A character, a real, a Boolean or an enumeration beside nil, a constant too, as dcc64 37.0 reports it (TO-DO-PAS
  "Native Pascal: W1058 Before E2008 of a Char Beside nil"): beside + or compared E2008, after W1058 for a Char or a
  WideChar that is no constant on the left (an AnsiChar none), after W1062 for a constant on the left that the ANSI code
  page does not hold (#300, not #200 nor #$20AC), as beside a value of another kind; beside another operator E2015; an
  integer E2015, a string E2010. }

{$APPTYPE CONSOLE}

type
  TSubC = 'a'..'z';
  TColor = (Red, Green, Blue);

const
  KC: Char = 'x';
  KK = 'y';
  KW = #300;
  KE = #$20AC;
  KH = #200;
  KA = AnsiChar('z');

var
  C: Char;
  W: WideChar;
  A: AnsiChar;
  SC: TSubC;
  B: Boolean;
  S: string;
  P: Pointer;
  R: Double;
  E: TColor;
  I: Integer;

begin
  B := C = nil;
  B := C < nil;
  S := C + nil;
  B := W = nil;
  S := W + nil;
  B := A = nil;
  S := A + nil;
  B := nil = C;
  S := nil + C;
  S := nil + W;
  S := SC + nil;
  S := KC + nil;
  B := KK = nil;
  S := KK + nil;
  B := 'a' = nil;
  S := 'a' + nil;
  P := C - nil;
  P := C * nil;
  P := C div nil;
  P := C and nil;
  B := Char(65) = nil;
  S := Chr(65) + nil;
  S := C + nil + C;
  B := (C + nil) = S;
  S := R + nil;
  S := B + nil;
  S := E + nil;
  B := nil = KK;
  S := nil + KK;
  B := KW = nil;
  S := KW + nil;
  B := KA = nil;
  S := KA + nil;
  B := nil = 'a';
  B := 'ab' = nil;
  B := #65 = nil;
  B := I = nil;
  B := R = nil;
  S := I + nil;
  B := 1 = nil;
  B := 1.5 = nil;
  S := 1 + nil;
  B := True = nil;
  B := Red = nil;
  S := Red + nil;
  P := 'a' - nil;
  P := 1.5 * nil;
  P := True and nil;
  P := Red - nil;
  P := nil - 'a';
  P := 1 - nil;
  B := nil = #300;
  S := nil + KW;
  B := KW < nil;
  P := KW - nil;
  B := #300 = nil;
  S := #300 + nil;
  B := KE = nil;
  B := KH = nil;
  B := WideChar(300) = nil;
  B := KW = 1;
  S := KW + 1;
  B := KW = 1.5;
  B := KW = Red;
  B := KH = 1;
  B := KE = 1;
  B := KW = I;
  S := KW + I;
  S := KW + 'a';
  B := KW = 'a';
  S := KW - 1;
  B := KW = [1];
  B := #$100 = 1;
  B := KW = Missing;
end.
