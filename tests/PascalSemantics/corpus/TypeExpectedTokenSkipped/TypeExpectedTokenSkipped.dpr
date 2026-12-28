program TypeExpectedTokenSkipped;
{ A token that starts no type after a type's declaration's =, as dcc64 37.0 reads on (TO-DO-PAS "Native Pascal: A Type
  Declaration's Last Errors, as dcc64"): "Type expected" at =, .., :, [, := or a real constant, the token skipped and
  the type after it read, a name after it E1030, a semicolon there the type missing without an error; after a missing =
  and the tokens skipped in its place, a semicolon the type missing so too. Written for these checks; dcc64 37.0's
  lines. }
{$APPTYPE CONSOLE}

type
  TA = = Byte          Bar;
  TB = .. Byte          Bar;
  TC = : Byte          Bar;
  TD = [ Byte          Bar;
  TE = := Byte          Bar;
  TF = 1.5 Byte          Bar;
  TG = =
    Byte;
  TH = :=
    Byte;
  TI = = = Byte;
  TJ = =
    ;
  TK
    )
    ;
  TL :
    ;
  TM          ..          ;
  TAfter = Integer;

var
  I: Integer;
  X: TAfter;
  G: TG;
  H: TH;

begin
  I := 'a';
  X := 'b';
  G := 'c';
  H := 'd';
end.
