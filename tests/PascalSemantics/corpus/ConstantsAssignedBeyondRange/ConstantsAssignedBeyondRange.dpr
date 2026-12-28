program ConstantsAssignedBeyondRange;

{ An integer constant assigned beyond the range of its integer type (TO-DO-PAS "Native Pascal: W1012 for an Integer
  Constant Assigned Beyond Its Type"), as dcc64 37.0 reports it: W1012 for an assignment, Result, Exit, a typed
  constant, an initialized variable, a default parameter and a for loop's bounds, a subrange's too; under range checks a
  typed constant's, an initialized variable's and a default parameter's W1012 then E2026, the value being converted when
  the program runs; a character's or an enumeration's beyond its subrange E1012 still; nothing for a value within the
  type, a typed constant, which is a variable to the program, or a typecast's constant of the type itself. dcc64 warns
  at times twice of a for loop's first bound beyond an integer subrange's (not of these), npas once. Each on dcc64's
  line. tests\PascalExecution's ConstantsAssignedBeyondRange runs them. }

{$APPTYPE CONSOLE}

type
  TSmall = 1..10;
  TColor = (Red, Green, Blue);
  TRedGreen = Red..Green;
  TLetters = 'a'..'z';

const
  K = 10000000000;
  TK: Integer = 300;
  CB: Byte = 300;
  CS: TSmall = 20;
  CW: Word = 65535;

var
  VB: Byte = 300;
  VS: TSmall = 0;
  VI: Integer = 10000000000;
  B: Byte;
  W: Word;
  I: Integer;
  C: Cardinal;
  U: UInt64;
  S: TSmall;
  RG: TRedGreen;
  L: TLetters;

function ResultByte: Byte;
begin
  Result := 300;
end;

function ExitWord: Word;
begin
  Exit(-1);
end;

procedure Defaulted(X: Byte = 256; Y: TSmall = 11; Z: Byte = 255);
begin
end;

{$R+}

const
  RB: Byte = 300;
  RW: Word = 65535;

var
  RV: TSmall = 20;

procedure Checked(X: Byte = 300);
begin
  B := 300;
end;

{$R-}

begin
  B := 300;
  B := -1;
  B := 200 + 100;
  B := Word(300);
  B := Byte(300);
  B := TK;
  B := 255;
  W := 70000;
  I := 10000000000;
  I := K;
  I := High(Int64);
  C := -1;
  U := -1;
  S := 20;
  S := TSmall(20);
  S := 5;
  for B := 0 to 300 do ;
  for B := 300 downto 0 do ;
  for S := 2 to 20 do ;
  for S := 0 to 5 do ;
  for I := 0 to 10000000000 do ;
  RG := Blue;
  L := 'A';
  B := Ord(300);
  B := High(Word);
  B := Succ(255);
  B := Pred(0);
  S := Succ(High(TSmall));
end.
