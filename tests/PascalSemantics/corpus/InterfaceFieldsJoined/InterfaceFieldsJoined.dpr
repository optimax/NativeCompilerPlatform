program InterfaceFieldsJoined;

{$APPTYPE CONSOLE}

// An interface's field (a property's hint after its semicolon, E2209) and the names joined after it, each without its
// colon, as dcc64 37.0 reads them (TO-DO-PAS "Native Pascal: An Interface's inline, a Dispinterface's Untyped Parameter and Two Ancestors, as
// dcc64", its probes): "',' or ':' expected" at their semicolons and E2004 for a name
// declared before, by dcc64's rule for errors close together, which leaves out an error at most 10 columns after the
// last reported on its line, the parser's and the binder's alike; each name H2219 at the program's end. dcc64's lines.
// Written for these checks.

type
  I1 = interface
    function GetP: Integer;
    property P: Integer read GetP; deprecated; A; B; A; C; D: Integer;
  end;
  I2 = interface
    function GetP: Integer;
    property P: Integer read GetP; deprecated;
    A;
    GetP;
    B;
    C: Integer;
  end;
  I3 = interface
    function GetP: Integer;
    property P: Integer read GetP; deprecated; GetP; A; B; C;
  end;

begin
end.
