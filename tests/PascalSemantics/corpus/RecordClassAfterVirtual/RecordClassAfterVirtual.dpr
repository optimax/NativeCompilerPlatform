program RecordClassAfterVirtual;

{$APPTYPE CONSOLE}

// After virtual, dynamic or message on a record's method (E2379), dcc64 37.0 takes class away from the member right
// after it (TO-DO-PAS "Native Pascal: Constructors and Destructors Implemented as Class Ones, and Methods After E2379,
// as dcc64", its probes): a class procedure is a method, without E2398, its implementation with class E2037, without
// it taken; a class property a property; a class constructor a constructor,
// E2394 for its parameters none, its implementation with class E2003; the member after it read as written. dcc64's
// lines. Written for these checks.

type
  TR = record
    procedure A; dynamic;
    class procedure C;
    class procedure D;
  end;
  TS = record
    function GetI: Integer;
    procedure A; virtual;
    class property P: Integer read GetI;
  end;
  TU = record
    procedure A; message 1;
    class function F: Integer;
  end;
  TV = record
    procedure A; virtual;
    class constructor Create;
  end;

procedure TR.A; begin end;
class procedure TR.C; begin end;
class procedure TR.D; begin end;
function TS.GetI: Integer; begin Result := 0; end;
procedure TS.A; begin end;
procedure TU.A; begin end;
function TU.F: Integer; begin Result := 0; end;
procedure TV.A; begin end;
class constructor TV.Create; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
