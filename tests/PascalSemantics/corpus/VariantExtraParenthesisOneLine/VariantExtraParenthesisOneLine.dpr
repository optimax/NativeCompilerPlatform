program VariantExtraParenthesisOneLine;

{ 0: (F: Integer (5)); in a record's variant part, a variant after it, read as dcc64 37.0 reads it (TO-DO-PAS "Native
  Pascal: What Is Left of an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes): "';' expected"
  at the parenthesis, the "'END' expected" at the second closing parenthesis left out by dcc64's rule for errors close
  together; the next variant's name read in the type's hints' place, "';' expected" at its colon; Byte and K the next
  types' names, their errors by that rule ("';' expected" at the parenthesis after Integer), the semicolon after it taken;
  then "Declaration expected" at the next label, the record's end the program's. Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record
    case Integer of
      0: (F: Integer (5));
      1: (H: Byte; K: Integer);
      2: (L: Byte);
  end;
  TQ = Integer;

var
  I: Integer;
  R: TR;

begin
  I := 'z';
  R.F := 'a';
end.
