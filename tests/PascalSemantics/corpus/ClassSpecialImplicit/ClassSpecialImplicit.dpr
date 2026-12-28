program ClassSpecialImplicit;

{$APPTYPE CONSOLE}

// A class constructor's or a class destructor's implementation that its class does not declare by its name (TO-DO-PAS
// "Native Pascal: Constructors and Destructors Implemented as Class Ones, and Methods After E2379, as dcc64", its
// probes): where the class declares a class constructor and no class destructor, dcc64 37.0 has a class destructor
// Destroy of its own, and where a class destructor and no class constructor, a class constructor Create; implementing it
// is E2004 'TA.Destroy@' at the body, which is bound with the type's members in scope (an instance field E2124), with
// parameters E2037, its body bound as no member's; another name is E2003, a class destructor of another name declared
// included. dcc64's lines. Written for these checks.

type
  TA = class
    F: Integer;
    destructor Destroy; override;
    class constructor Create;
  end;
  TB = class
    F: Integer;
    class destructor Done;
  end;
  TC = class
    class constructor Init;
    class destructor Done;
  end;
  TD = class
    F: Integer;
    class destructor Done;
  end;

class constructor TA.Create;
begin
end;

class destructor TA.destroy;
var
  Q: Integer;
begin
  Q := Gone2;
  F := 1;
end;

destructor TA.Destroy;
begin
end;

class constructor TB.Create;
begin
  Exit(5);
end;

class destructor TB.Done;
begin
end;

class destructor TC.Destroy;
begin
end;

class constructor TC.Init;
begin
end;

class destructor TC.Done;
begin
end;

class constructor TD.Create(X: Integer);
begin
  F := X;
end;

class destructor TD.Done;
begin
end;

var
  Z: Integer;
begin
  Z := Gone;
end.
