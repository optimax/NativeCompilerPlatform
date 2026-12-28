unit CapturedInitialization;

{ The unit of RecordMethodCapturedInitialization.dpr. }

interface

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefVar = reference to procedure(var R: TRec);
  TRefOut = reference to procedure(out Q: TRec);

var
  G: TRefProc;
  V: TRefVar;
  W: TRefOut;

implementation

procedure TRec.Show;
begin
  WriteLn(A);
end;

initialization
  V := procedure(var R: TRec)
    begin
      G := R.Show;
    end;
  WriteLn(1);
finalization
  W := procedure(out Q: TRec)
    begin
      G := Q.Show;
    end;
  WriteLn(2);
end.
