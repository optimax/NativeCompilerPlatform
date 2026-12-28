program ForUndeclaredVariableBounds;

{ A for loop whose variable is a name no scope declares and a dot after it, as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: The Statements After an Undeclared for-in Variable Skipped, as dcc64"), as in the corpus's
  ForInUndeclaredVariable: a for statement as the word, a set, a for loop's bounds after the name, a cut in the first
  bound, a method and the main block. Written for these checks. }

type
  TThing = class
    procedure M;
  end;

var
  I, J: Integer;
  B: Boolean;
  A: array of Integer;
  S: set of Byte;

procedure ForWord;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  for J := 1 to 2 do
    I := 'b';
  I := 'c';
end;

{ The word right after the do. }
procedure AfterDo;
begin
  I := 1;
  for Gone.X in A do while B do I := 'c';
  I := 'd';
  I := 'g';
end;

{ A set: "'TO' expected" at the do, left out within 10 columns of E2029. }
procedure InSet;
begin
  I := 1;
  for Gone.X in S do
    I := 'a';
  I := 'b';
  begin
    I := 'f';
  end;
end;

{ A for loop's first bound after the name: skipped up to to. }
procedure ForTo;
begin
  I := 1;
  for Gone.X := 1 to 2 do
    I := 'a';
  I := 'b';
end;

procedure ForToLongName;
begin
  I := 1;
  for Gone.VeryLongNameHere := 1 to 2 do
    I := 'a';
  I := 'b';
end;

procedure DottedTwice;
begin
  I := 1;
  for Gone.X.Y in A do
    I := 'a';
  I := 'b';
end;

{ A cut in the first bound, skipped up to a word: the word's statement in the last bound's place too. }
procedure CutInFirstBound;
var
  L: Integer;
begin
  Lost := 1;
  for L := Lost.Y do
    I := 'a';
  while B do I := 'c';
  I := 'd';
  begin
    I := 'f';
  end;
  I := 'g';
end;

procedure TThing.M;
begin
  I := 1;
  for Gone.X in A do
    I := 'a';
  I := 'b';
end;

{ In the main block: no W1019, E2029 left out within 10 columns of E2003, E2015 or "'TO' expected" at the do. }
begin
  for Gone.X in A do
    I := 'a';
  I := 'b';
  begin
    I := 'c';
  end;
  for Missing.X in [1, 2] do
    I := 'd';
  I := 'e';
end.
