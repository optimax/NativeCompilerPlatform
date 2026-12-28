program VariantExtraParenthesisBeforeEnd;

{ 0: (F: Integer (5)); as a record's last variant, read as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: What Is Left of
  an Extra Argument in Brackets and a Variant's Field Type, as dcc64", its probes): the record's end missing before its
  end, "';' expected" at that end, which ends the program's block (its "'.' expected" left out by dcc64's rule for errors
  close together), the type declared after it never read (E2003 at its name). Written for these checks; the lines are
  dcc64 37.0's. }

{$APPTYPE CONSOLE}

type
  TR = record
    case Integer of
      0: (F: Integer (5));
  end;
  TQ = Integer;

var
  I: Integer;
  Q: TQ;

begin
  I := 'z';
  Q := 'a';
end.
