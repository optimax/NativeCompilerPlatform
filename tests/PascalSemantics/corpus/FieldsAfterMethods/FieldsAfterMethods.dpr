program FieldsAfterMethods;
{ A field declared right after a method or a property of an old-style object type, a class or a record (TO-DO-PAS
  "Native Pascal: E2169 for a Field After Methods in an Object Type"), on dcc64 37.0's lines and with its codes: E2169 at
  its first name, after a procedure, a constructor, a destructor, a class operator or a property, twice on a line where
  the second is far enough from the first for dcc64's flood control; the fields after it are taken, as are fields after
  a visibility section, in a var section and in a class var section, which dcc64 reads on as the section's. A directive
  of an object type's method that dcc64 takes for a field's name (override) is that field's E2169, and the field after
  it is taken, as is a field after inline not taken there (E2029). The fields are declared all the same. Written for
  these checks. }

{$APPTYPE CONSOLE}

type
  TObj = object
    A: Integer;
    procedure M1;
    B: Integer;
    C: Integer;
    procedure M2;
    D,
      E: Integer;
    property P: Integer read A;
    F: Integer;
  public
    G: Integer;
    procedure M3;
  var
    H: Integer;
    procedure M4;
    class var I: Integer;
    J: Integer;
  private
    procedure M5;
  strict private
    K: Integer;
  end;

  TBase = object
    procedure V; virtual;
  end;

  TDirectives = object(TBase)
    procedure V; override;
    L: Integer;
    procedure W; virtual; abstract; inline;
    N: Integer;
    procedure Y;
  end;

  TClass = class
    procedure M1;
    B: Integer;
    C: Integer;
  public
    D: Integer;
    procedure M2;
    property P: Integer read D;
    E: Integer;
    var F: Integer;
    constructor Create;
    G: Integer; H: Integer; procedure M3; I: Integer;
    destructor Destroy; override;
    J: Integer;
  end;

  TRec = record
    A: Integer;
    procedure M1;
    B: Integer;
    property P: Integer read B;
    C: Integer;
  private
    D: Integer;
    class operator Add(const X, Y: TRec): TRec;
    E: Integer;
  end;

procedure TObj.M1; begin end;
procedure TObj.M2; begin end;
procedure TObj.M3; begin end;
procedure TObj.M4; begin end;
procedure TObj.M5; begin end;
procedure TBase.V; begin end;
procedure TDirectives.V; begin end;
procedure TDirectives.Y; begin end;
procedure TClass.M1; begin end;
procedure TClass.M2; begin end;
constructor TClass.Create; begin end;
procedure TClass.M3; begin end;
destructor TClass.Destroy; begin end;
procedure TRec.M1; begin end;
class operator TRec.Add(const X, Y: TRec): TRec; begin Result := X; end;

var
  O: TObj;
  R: TRec;
begin
  O.B := 1;
  O.E := 2;
  O.F := 3;
  R.C := 4;
  R.E := 5;
end.
