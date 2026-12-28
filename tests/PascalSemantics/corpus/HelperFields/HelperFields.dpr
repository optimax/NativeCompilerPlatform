program HelperFields;
{ Fields in a record or a class helper (TO-DO-PAS "Native Pascal: E2599 for a Field in a Helper Type"), on dcc64 37.0's
  lines and with its codes: E2599 for each field's declaration, wherever it is (first, after a method, after a
  visibility section; one for several names), the field declared all the same; a class var section's fields are taken,
  the fields after it its own. A var section ends a helper: "'END' expected but 'VAR' found", the type ending there, so
  that the var section is the program's and its end; the program's, "'.' expected but ';' found", after which dcc64
  reads nothing. dcc64 takes the class away from a class method or a class var section right after a helper's field,
  which npas does not, and that is left out here, as is a field's initializer. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
  end;

  TObj = class
  end;

  TRecHelper = record helper for TRec
    F: Integer;
    G, H: Byte;
    function Twice: Integer;
    I: Integer;
  public
    J: string;
  public
  class var
    CV: Integer;
    CW: Integer;
  end;

  TObjHelper = class helper for TObj
    procedure Show;
    F: Integer;
  private
    P: Integer;
  protected
    Q: Integer;
  end;

  TVarHelper = record helper for TRec
    procedure M;
  var
    V: Integer;
  end;

function TRecHelper.Twice: Integer; begin Result := X * 2; end;
procedure TObjHelper.Show; begin end;
procedure TVarHelper.M; begin end;

begin
end.
