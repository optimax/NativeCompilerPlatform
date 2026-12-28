program OperandKindErrors;

{ A binary operator's operands of different kinds (TO-DO-PAS "Native Pascal: E2008 for a Character Plus an Integer"), as
  dcc64 37.0 reports them: of integers, reals, characters, Booleans, enumerations, sets, pointers, interfaces, class
  references and short strings, + and the comparisons E2008 ("Incompatible types"), an integer beside a pointer E2015,
  another operator E2015; + of two Booleans or two enumerations E2008; an object beside one of those E2015; a long
  string beside a value that is no string or character E2010, naming the string's type first; for constants and
  variables alike. The legal cases beside them. A long string's E2010 as the left operand of + or a comparison is
  followed by W1058 (TO-DO-PAS "Native Pascal: E2010 for a String Beside a Record's Operator"); a Char variable's E2008
  as the left operand is preceded by W1058 (TO-DO-PAS "Native Pascal: W1058 Before E2008 of a Char Compared With a
  Number"). Each error on dcc64's line. }

{$APPTYPE CONSOLE}

type
  TColor = (Red, Green, Blue);
  TSet = set of Byte;
  TClass0 = class of TObject;

var
  C: Char;
  AC: AnsiChar;
  I: Integer;
  R: Double;
  CU: Currency;
  BO: Boolean;
  E: TColor;
  S: string;
  A: AnsiString;
  SS: ShortString;
  P: Pointer;
  ST: TSet;
  O: TObject;
  N: IInterface;
  CR: TClass0;
  X: Integer;
  T: string;
  F: Boolean;

begin
  X := 'a' + 1;
  X := 1 + 'a';
  X := 1 + C;
  X := I + C;
  X := AC + 1;
  X := C - 1;
  X := C * 2;
  X := C div 2;
  X := C / 2;
  X := C and 1;
  X := C shl 1;
  X := 'a' * 2;
  X := 1.5 + 'a';
  X := E + 1;
  X := Red + 1;
  X := E - I;
  X := Red * 2;
  X := BO + 1;
  X := True + 1;
  X := BO and 1;
  X := BO + BO;
  X := E + E;
  F := True + True;
  X := Red + Green;
  X := R + BO;
  X := R * C;
  X := CU + BO;
  X := I + ST;
  X := ST * I;
  X := [1] + 1;
  X := E + P;
  X := I + O;
  X := O - I;
  X := SS + I;
  X := SS - I;
  X := N + I;
  X := CR + I;
  X := S + I;
  X := I + S;
  X := I + A;
  X := S - I;
  X := S + R;
  X := S + O;
  X := 'abc' - 1;
  X := 'a' + 'b' + 1;
  if C = 1 then ;
  if 1 = C then ;
  if C < I then ;
  if E = 1 then ;
  if BO = 1 then ;
  if True = 1 then ;
  if C = E then ;
  if BO = R then ;
  if I = ST then ;
  if E = P then ;
  if I = P then ;
  if I = O then ;
  if SS = I then ;
  if I = N then ;
  if S = I then ;
  if I = S then ;
  if S = R then ;
  if 'abc' = 1 then ;
  T := C + C;
  T := S + C;
  T := C + S;
  R := I + R;
  R := CU + I;
  F := BO and BO;
  F := E = E;
  F := C = S;
  F := Red < Blue;
  X := Ord(C) + 1;
  X := Ord(E) + Ord(BO);
  T := 'a' + 'b';
  X := I + I;
end.
