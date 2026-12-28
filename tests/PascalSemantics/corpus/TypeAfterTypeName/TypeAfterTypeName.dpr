program TypeAfterTypeName;
{ A type after type, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Type Declaration's Last Errors, as dcc64"): a
  type's name alone, string or file, the token after it "';' expected" there (a string's length, a subrange's .., a
  file's of), skipped up to the next name, the next declaration's; a generic type's instance E2574 at the token after
  it; a name of no type E2005 (a System routine's, a constant's, a variable's). Written for these checks; dcc64 37.0's
  lines. }
{$APPTYPE CONSOLE}

const
  N = 5;

var
  V: Integer;

type
  TA = type string[5];
  TB = type TArray<Integer>;
  TC = type TArray<Byte> Foo;
  TD = type System.TArray<Integer>;
  TE = type Low;
  TF = type N;
  TG = type V;
  TH = type High(Byte);
  TI = type Integer(5);
  TJ = type string;
  TK = type file;
  TL = type Byte..Word;
  TM = type file of Byte;
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
