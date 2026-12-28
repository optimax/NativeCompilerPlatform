program RecordClassVarAfterVirtual;

{$APPTYPE CONSOLE}

// A class var section right after a record's virtual method (E2379), whose class dcc64 37.0 takes away (TO-DO-PAS
// "Native Pascal: Constructors and Destructors Implemented as Class Ones, and Methods After E2379, as dcc64", its
// probes): the record ends at var ("'END' expected but 'VAR' found"), the section the program's, the record's end
// ending the program's block ("'.' expected but ';' found"), the rest still bound. dcc64's lines. Written for these
// checks.

type
  TR = record
    procedure A; virtual;
    class var X: Integer;
  end;

procedure TR.A; begin end;

var
  Z: Integer;
begin
  Z := Gone;
end.
