program HelperVarSectionEnd;

{$APPTYPE CONSOLE}

// A helper's var section ends it ("'END' expected but 'VAR' found"), the section the program's, and the helper's end is
// the next block's, without its begin, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: A Helper's Field Left
// Undeclared and Field Initializers Refused, as dcc64", its probes): a method's heading after the section a routine's,
// whose block that end is, nothing reported there. dcc64's lines. Written for these checks.

type
  TR = record
    X: Integer;
  end;
  TH = record helper for TR
  var
    F: Integer;
    procedure M;
  end;

var
  Z: Integer;
begin
  Z := Gone;
end.
