unit CapturedInitializationOnly;

{ The unit of RecordMethodCapturedInitializationOnly.dpr. }

interface

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefOpen = reference to procedure(const L: array of TRec);

var
  G: TRefProc;
  V: TRefOpen;

implementation

procedure TRec.Show;
begin
  WriteLn(A);
end;

initialization
  V := procedure(const L: array of TRec)
    begin
      G := L[0].Show;
    end;
  WriteLn(1);
end.
