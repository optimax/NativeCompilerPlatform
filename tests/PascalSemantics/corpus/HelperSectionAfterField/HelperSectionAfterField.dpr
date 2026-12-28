program HelperSectionAfterField;

{$APPTYPE CONSOLE}

// A record helper whose end is missing before a type and a var section, read as dcc64 37.0 reads them (TO-DO-PAS "Native
// Pascal: A Record Helper's Missing end Before a Type, and an Enumeration Among a Field's Names, as dcc64", its probes):
// var right after a helper's field is "';' expected", the helper's end missing, the section the program's; a routine's
// heading right after var is "Identifier expected", skipped up to its semicolon, the section read on after it; the end
// after it the program block's, its begin missing without a diagnostic, "'.' expected" at its semicolon; the declarations
// and the block after it read on, the method's implementation E2003. dcc64's lines. Written for these checks.

type
  TR = record
    J: Integer;
  end;
  TH = record helper for TR
    procedure A;
    TBar = Integer;
    var
    procedure B;
  end;

procedure TH.A; begin end;
procedure TH.B; begin end;

var
  J: Integer;
begin
  J := 'a';
end.
