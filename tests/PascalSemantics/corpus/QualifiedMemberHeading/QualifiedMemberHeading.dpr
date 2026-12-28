program QualifiedMemberHeading;

{$APPTYPE CONSOLE}

{ A routine's heading with a qualified name among a type's members, an old-style object's, a class's, a record's: E2003
  for the name before the first dot, whatever declares it (the type itself, another type, System), and nothing declared,
  its directives read and the members after it read on, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Qualified
  Method Heading Among a Type's Members, as dcc64", its probes); an implementation of what it names E2003 for the
  method's name, its body bound without the type's members. A body after such a heading is the program's (begin ends the
  type, "'END' expected"), as in the corpus's QualifiedMemberBody. dcc64's lines. Written for these checks. }

type
  TOther = class
    procedure B;
  end;
  TO1 = object
    procedure A;
    procedure TO1.B;
    procedure C;
  end;
  TC = class
    X: Integer;
    procedure Nope.B(var M);
    function TC.F: Integer;
    procedure TOther.Z; virtual;
    function System.G(A: Integer): Integer; overload;
    procedure TOther.C.D;
    class procedure TOther.E;
    constructor TOther.Create;
    procedure H;
    property P: Integer read X;
  end;
  TR = record
    procedure TR.H;
    procedure K;
  end;

procedure TOther.B; begin end;
procedure TO1.A; begin end;
procedure TO1.B; begin end;
procedure TO1.C; begin end;
procedure TC.B(var M); begin end;
function TC.F: Integer; begin Result := 0; end;
procedure TC.H; begin end;
procedure TR.H; begin end;
procedure TR.K; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
