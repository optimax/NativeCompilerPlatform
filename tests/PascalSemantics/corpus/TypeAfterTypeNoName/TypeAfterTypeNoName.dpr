program TypeAfterTypeNoName;
{ A type after type that is no type's name, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Type Declaration's Last
  Errors, as dcc64"): "Identifier expected" at its first token, the tokens up to a name or the semicolon skipped, a name
  there the type's (an enumeration's first name, a pointer's or an array's element), the token after it "';' expected"
  by the rule for errors close together and skipped up to the next name, the next declaration's. Written for these
  checks; dcc64 37.0's lines. }
{$APPTYPE CONSOLE}

type
  TA = type (aa, bb);
  TB = type 1..5;
  TC = type set of Byte;
  TD = type ^Integer;
  TE = type array of Integer;
  TF = type 'x';
  TG = type array[0..1] of Integer;
  TH = type 5;
  TI = type -1..1;
  TJ = type ;
  TK = type
    (cc,
    dd)
    ;
  TL = type
    set
    of
    Byte
    ;
  TM = type
    1
    ..
    5
    ;
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;

begin
  I := 'a';
  X := 'b';
end.
