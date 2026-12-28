program RecordConstructorParameterless;

{$APPTYPE CONSOLE}

// A record's or a record helper's constructor without parameters, E2394 at its heading's semicolon, and one whose
// parameters all have default values, E2471, before the directives' errors, as dcc64 37.0 reports them (TO-DO-PAS
// "Native Pascal: Constructors and Destructors Implemented as Class Ones, and Methods After E2379, as dcc64", its
// probes); a class constructor and one with a parameter without a default value taken. dcc64's lines. Written for
// these checks.

type
  TR = record
    X: Integer;
    constructor
      Create
      ;
    constructor Make();
    constructor Init(A: Integer = 0;
      B: Integer = 1);
    constructor Load(A: Integer; B: Integer = 1);
    constructor Fill; virtual;
    procedure Q; Gone: Integer;
    class constructor Setup;
  end;
  TH = record helper for TR
    constructor Start;
  end;

constructor TR.Create; begin end;
constructor TR.Make(); begin end;
constructor TR.Init(A, B: Integer); begin end;
constructor TR.Load(A, B: Integer); begin end;
constructor TR.Fill; begin end;
procedure TR.Q; begin end;
class constructor TR.Setup; begin end;
constructor TH.Start; begin end;

var
  Z: Integer;
begin
  Z := Gone2;
end.
