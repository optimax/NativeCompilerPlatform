unit RecordVirtualClassOperatorU;

interface

type
  TR = record
    procedure A; dynamic;
    class operator Implicit(X: Integer): TR;
    procedure B;
  end;

implementation

procedure TR.A; begin end;
procedure TR.B; begin end;

end.
