program ConstructorOnSelf;

{ A class's or a record's constructor called on Self (TO-DO-PAS "Native Pascal: A Constructor Named Bare in a Class
  Method"): E2382 named bare, as Self.Create or in a with statement on Self, in an instance method, a destructor, a static
  class method and a routine nested in a constructor or an instance method, as dcc64 37.0 reports it; nothing in a
  constructor itself, in a class method or a routine nested in one, on another object (O.Create), nor by inherited. }

{$APPTYPE CONSOLE}

type
  TA = class
    Name: string;
    constructor Create; overload;
    constructor Create(const N: string); overload;
    constructor CreateBoth;
    constructor CreateNested;
    destructor Destroy; override;
    procedure M1;
    procedure M2;
    procedure M3;
    function M4: TA;
    procedure M5(O: TA);
    procedure M6;
    procedure M7;
    class function C1: TA;
    class procedure C2;
    class function C3: TA; static;
  end;

  TB = class(TA)
    procedure M8;
  end;

  TR = record
    X: Integer;
    constructor Create(AX: Integer);
    procedure Again;
    class function Make: TR; static;
  end;

constructor TA.Create;
begin
  Name := 'plain';
end;

constructor TA.Create(const N: string);
begin
  Name := N;
end;

constructor TA.CreateBoth;
var
  X: TA;
begin
  Create('both');
  X := Create('x');
  Writeln(X = Self);
end;

constructor TA.CreateNested;

  procedure Inner;
  begin
    Create('x');
  end;

begin
  Inner;
end;

destructor TA.Destroy;
begin
  Create;
  inherited;
end;

procedure TA.M1;
begin
  Self.Create;
end;

procedure TA.M2;
begin
  Create;
end;

procedure TA.M3;
begin
  with Self do Create;
end;

function TA.M4: TA;
begin
  Result := Self.Create('a');
end;

procedure TA.M5(O: TA);
begin
  O.Create;
end;

procedure TA.M6;

  procedure Inner;
  begin
    Create;
  end;

begin
  Inner;
end;

procedure TA.M7;
begin
  Create('re');
end;

class function TA.C1: TA;
begin
  Result := Create;
end;

class procedure TA.C2;

  procedure Inner;
  begin
    Create.Free;
  end;

begin
  Inner;
end;

class function TA.C3: TA;
begin
  Result := Create;
end;

procedure TB.M8;
begin
  inherited Create;
end;

constructor TR.Create(AX: Integer);
begin
  X := AX;
end;

procedure TR.Again;
begin
  Create(5);
end;

class function TR.Make: TR;
begin
  Result := Create(3);
end;

var
  O: TA;
begin
  O := TA.Create;
  O.Create;
  O.Create('z');
  O := O.Create;
end.
