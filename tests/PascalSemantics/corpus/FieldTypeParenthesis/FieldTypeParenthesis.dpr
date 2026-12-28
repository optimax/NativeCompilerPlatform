program FieldTypeParenthesis;

{ A field's type whose last name a parenthesis follows, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A
  Variable's or a Field's Type Followed by a Parenthesis, as dcc64", its probes): the type ends at the name, "';'
  expected but '(' found" there; the tokens from there skipped up to the semicolon or the next name, which starts the
  next field, its names ending at a closing parenthesis (G of no type); a class var section ending there, the next field
  an instance's (E2096 through the class). A record's, a class's, an object type's. Written for these checks; the lines
  are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (A, B);
  TR1 = record
    F: Integer (5);
    G: Integer;
  end;
  TR2 = record
    F: Integer (G);
    H: Integer;
  end;
  TR3 = record
    F: Integer (5) G: Integer;
  end;
  TR4 = record
    F: TE (A);
  end;
  TR5 = record
    F: Integer (5)
  end;
  TR6 = record
    F: Integer (G); H: Integer;
    K: Integer;
  end;
  TC = class
    F: Integer (5);
    G: Integer;
  end;
  TV = class
  class var
    F: Integer (5);
    G: Integer;
  end;
  TObj = object
    F: Integer (5);
    G: Integer;
  end;

var
  R1: TR1; R2: TR2; R3: TR3; R4: TR4; R5: TR5; R6: TR6; C: TC; O: TObj;

begin
  R1.G := 'a';
  R2.H := 'a';
  R2.G := nil;
  R3.G := 'a';
  R4.F := 1;
  R5.F := 'a';
  R6.G := nil;
  R6.H := nil;
  R6.K := nil;
  C.G := 'a';
  TV.G := 'a';
  O.G := 'a';
end.
