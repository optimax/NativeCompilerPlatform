program FieldAbsolute;

{ absolute written on a field, and a field's or a variable's names without their colon, read on as dcc64 37.0 reads them
  (TO-DO-PAS "Native Pascal: The Second Error After absolute on a Field"): E2029 "';' expected" at absolute, which is then
  the next field's name; "',' or ':' expected" at the token after a name that is neither, each identifier after it another
  name, each other token skipped, up to the colon, a type, or a word that ends the names; there "Type expected" at end, a
  variant's closing parenthesis, a section's word or begin. An error on the line of the one before, up to 10 columns
  after it, is left out, as dcc64 leaves it out. A field after a semicolon joins the names, a visibility's word too, so
  that TJoined has a field Z. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
    Y: Integer absolute X;
  end;

  TClass = class
    X: Integer;
    Y: Integer absolute
      X;
  end;

  TObj = object
    X: Integer;
    Y: Integer absolute X Q;
  end;

  TJoined = record
    X: Integer;
    Y: Integer absolute X;
    Z: Byte;
  end;

  TNoColon = record
    X: Integer;
    Y: Integer absolute X;
    Z Byte;
  end;

  TVariant = record
    case Integer of
      0: (A: Byte;
          B: Byte absolute A;
         );
  end;

  TLast = record
    X: Integer;
    Y: Integer absolute X
  end;

  TTwice = record
    X: Integer;
    Y: Integer absolute X;
    Z: Integer absolute X;
  end;

  TVisibility = class
    X: Integer;
    Z;
  public
    W: Integer;
  end;

procedure Locals;
var
  V Integer;
  W;
begin
end;

var
  J: TJoined;

begin
  J.Z := 1;
  WriteLn(J.Z);
end.
