program DispidValueBeforeEnd;

{$APPTYPE CONSOLE}

// A dispid outside an automated section, read as a field's name (E2185, E2169), with its value before the type's end
// without a semicolon (TO-DO-PAS "Native Pascal: A dispid's Value Before end and an Object's message Without Its
// Semicolon, as dcc64", its probes): dcc64 37.0 reads the value as a subrange's first bound, "'..' expected but 'END'
// found", in a record and a class; in a helper (E2599) nothing at the end. dcc64's lines. Written for these checks.

type
  TR = record
    procedure A; dispid 5
  end;
  TC = class
    procedure A; dispid 5 + 1
  end;
  TH = class helper for TObject
    procedure A; dispid 5
  end;

procedure TR.A; begin end;
procedure TC.A; begin end;
procedure TH.A; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
