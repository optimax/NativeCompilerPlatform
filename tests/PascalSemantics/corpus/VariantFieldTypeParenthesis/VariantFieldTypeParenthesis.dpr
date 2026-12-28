program VariantFieldTypeParenthesis;

{ A field's type in a record's variant part whose last name a parenthesis follows, read as dcc64 37.0 reads it (TO-DO-PAS
  "Native Pascal: An Extra Argument in Brackets, a Variant Part's Field Type Before a Parenthesis, and E2005 or E2124, as
  dcc64", its probes): the type ends at the name, "';' expected but '(' found" there; the tokens from there skipped up to
  the closing parenthesis after it, which ends the variant's fields, the names after it the next variant's labels (G
  undeclared, held as 0: E2027 at its colon), "'(' expected" at the name after the colon, which is a field's name, the
  parenthesis after it "',' or ':' expected"; on one line, by dcc64's rule for errors close together. Written for these
  checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TE = (A, B);
  TSpread = record
    case Integer of
      0: (F: Integer
        (
        5
        )
        ;
        G
        :
        Integer
        )
        ;
      1: (H: Byte);
  end;
  TOneLine = record
    case Integer of
      0: (F: Integer (5); G: Integer);
      1: (H: Byte);
  end;
  TMore = record
    K: Integer;
    case Integer of
      0: (F: TE (A); G: Integer);
      1: (H: Byte);
      2: (P: Integer (1, 2); Q: Integer);
      3: (S: Byte);
  end;
  TNextLine = record
    case Byte of
      0: (F: Integer
        (5); G: Integer);
      3: (H: Byte);
  end;

var
  R: TMore;
  I: Integer;

begin
  R.H := 'a';
  R.G := 'a';
  R.S := 'a';
  I := 'z';
end.
