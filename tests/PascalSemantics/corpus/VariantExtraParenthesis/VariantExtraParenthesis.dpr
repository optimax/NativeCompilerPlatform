program VariantExtraParenthesis;

{ A field's type in a record's variant part whose last name a parenthesis follows, a second closing parenthesis after the
  one that ends the variant's fields, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Is Left of an Extra
  Argument in Brackets and a Variant's Field Type, as dcc64", its probes): "'END' expected" at the second, the tokens
  skipped up to a name, the record's end missing; that name read in the hints' place, "';' expected" at the colon after
  it, the tokens skipped up to the next name, which starts the next type's declaration, its "'=' expected" at the colon,
  the colon skipped and the type read, "';' expected" at the parenthesis, skipped up to the semicolon; the record's end
  the program's ("'.' expected"), the declarations after it read on. Written for these checks; the lines are dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record
    case Integer of
      0: (F: Integer
        (
        5
        )
        )
        ;
      Lbl
      :
      (
      H
      :
      Byte
      )
      ;
  end;
  TQ = Integer;

var
  I: Integer;

begin
  I := 'z';
end.
