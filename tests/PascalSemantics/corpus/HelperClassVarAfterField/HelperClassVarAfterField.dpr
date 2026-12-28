program HelperClassVarAfterField;

{$APPTYPE CONSOLE}

// A class var section right after a helper's field, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Helper's Field
// Before a Class Method and With an Initializer, as dcc64"): dcc64 takes class away, and var is "';' expected but 'VAR'
// found", the helper ending there as at a var section (the corpus's HelperFields), so that the section is the program's,
// its fields variables, and the helper's end the program's: "'.' expected but ';' found", the text after it W1011. dcc64's
// lines. Written for these checks.

type
  TRec = record
    X: Integer;
  end;

  TH = record helper for TRec
    F: Integer;
    class var
      CV: Integer;
      CW: Integer;
  end;

  TAfter = record
    Y: Integer;
  end;

begin
end.
