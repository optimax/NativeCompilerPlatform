unit CapturedFinalizationError;

{ The unit of RecordMethodCapturedFinalizationError.dpr. }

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
  J: Integer;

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
finalization
  J := 'x';
end.
