program HelperTypeSectionAfterField;

{$APPTYPE CONSOLE}

// type right after a record helper's field (X: Integer;, its colon "'END' expected"), read as dcc64 37.0 reads it (TO-DO-PAS
// "Native Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its
// probes): "';' expected", the helper's end missing, the section the program's, the end after it the program block's,
// "'.' expected" at its semicolon, the declarations and the block after it read on. dcc64's lines. Written for these checks.

type
  TR = record
    J: Integer;
  end;
  TH = record helper for TR
    procedure A;
    X: Integer;
    type
    TB = Integer;
  end;

procedure TH.A; begin end;
procedure TH.B; begin end;

var
  J: Integer;
begin
  J := 'a';
end.
