program CharArrayOperatorErrors;
{ Arrays of characters among operators, as dcc64 37.0 refuses them (TO-DO-PAS "Native Pascal: Character Arrays Among
  Operators", its probes): an array of more than 255 AnsiChars compared with or joined to a character constant, a
  character or a short string E2008, with a string constant or a byte string compared; an array of characters beside
  an arithmetic or a logical operator other than + E2015, whatever the other operand (A1 - 'x', 'x' - A1, A1 - V, A1
  div 2, A0 - A0, A0 * 2). Written for these checks. }
{$APPTYPE CONSOLE}

uses
  System.Variants;

type
  TA1 = array[1..5] of AnsiChar;
  TW1 = array[1..5] of Char;
  TA0 = array[0..4] of AnsiChar;
  TBig = array[0..299] of AnsiChar;
  TBig1 = array[1..300] of AnsiChar;
  TBigW = array[0..299] of Char;
  T255 = array[1..255] of AnsiChar;
  T256 = array[1..256] of AnsiChar;

var
  A1: TA1;
  W1: TW1;
  A0: TA0;
  Big: TBig;
  Big1: TBig1;
  BigW: TBigW;
  A255: T255;
  A256: T256;
  B: Boolean;
  S: string;
  AStr: AnsiString;
  SS: ShortString;
  C: AnsiChar;
  WC: Char;
  V: Variant;
  D: Double;
  I: Integer;

begin
  B := Big = 'x';
  B := 'x' <> Big;
  B := Big < 'x';
  B := Big1 = 'x';
  B := Big = 'xy';
  B := Big = AStr;
  B := Big = C;
  B := Big = WC;
  B := Big = #300;
  B := Big = SS;
  B := BigW = 'x';
  B := A255 = 'x';
  B := A256 = 'x';
  B := A256 = 'xy';
  S := Big + 'x';
  S := Big + WC;
  S := A1 - 'x';
  S := A1 - 'xy';
  S := W1 - 'x';
  S := A0 - 'x';
  S := A1 * 'x';
  S := W1 - S;
  S := A1 - A1;
  S := 'x' - A1;
  I := A1 - 1;
  V := A1 - V;
  D := A1 - 1.5;
  D := A1 / 'x';
  I := A1 div 2;
  I := A1 mod 2;
  I := A1 and 1;
  I := A1 shl 1;
  I := A0 - A0;
  I := A0 * 2;
  Writeln(B, S, I, D);
end.
