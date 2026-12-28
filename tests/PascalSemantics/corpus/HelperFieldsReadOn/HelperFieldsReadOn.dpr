program HelperFieldsReadOn;

{$APPTYPE CONSOLE}

// A helper's fields read on as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: A Helper's Field Left Undeclared and
// Field Initializers Refused, as dcc64", its probes): a name that a semicolon follows is a field (E2599, "'END'
// expected" at the semicolon by its rule for errors close together), the method after it a method; a parenthesis after
// a name "'END' expected", skipped, the names after it another field; an identifier after a name the next field's name;
// after a field, a class constructor a constructor (E2394 in a record helper), a class operator fields' names. dcc64's
// lines. Written for these checks.

type
  TR = record
    X: Integer;
  end;
  TH1 = record helper for TR
    F;
    procedure M;
  end;
  TH2 = record helper for TR
    F
      (A, B: Integer);
  end;
  TH3 = record helper for TR
    F
      G;
  end;
  TH4 = record helper for TR
    F: Integer;
    class constructor Create;
  end;
  TH5 = record helper for TR
    F: Integer;
    class operator Add(A, B: TR): TR;
  end;

procedure TH1.M;
begin
end;

constructor TH4.Create;
begin
end;

var
  Z: Integer;
begin
  Z := Gone;
end.
