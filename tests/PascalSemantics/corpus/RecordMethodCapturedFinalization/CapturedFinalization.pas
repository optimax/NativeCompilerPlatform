unit CapturedFinalization;

{ The unit of RecordMethodCapturedFinalization.dpr. }

interface

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefVar = reference to procedure(var R: TRec);

var
  G: TRefProc;
  V: TRefVar;

implementation

procedure TRec.Show;
begin
  WriteLn(A);
end;

initialization
  WriteLn(1);
finalization
  V := procedure(var R: TRec)
    begin
      G := R.Show;
    end;
  WriteLn(2);
end.
