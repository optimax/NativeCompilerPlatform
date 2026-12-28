program RecordVirtualClassVarSection;

{$APPTYPE CONSOLE}

// A class var section after a record's virtual method, as dcc64 37.0 reads it after E2379: the record ended at var
// ("'END' expected"), the class method after it E2003, the next type "Declaration expected", the methods'
// implementations E2003.

type
  TR = record
    procedure A; virtual;
    class var X: Integer;
    class procedure C; static;
    procedure D;
  end;
  TS = record
    J: Integer;
  end;

procedure TR.A; begin end;
class procedure TR.C; begin end;
procedure TR.D; begin end;

var
  Z: Integer;
  S: TS;
begin
  Z := Gone;
end.
