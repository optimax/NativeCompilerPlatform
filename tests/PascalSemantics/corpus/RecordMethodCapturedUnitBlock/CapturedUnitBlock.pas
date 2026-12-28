unit CapturedUnitBlock;

{ The unit of RecordMethodCapturedUnitBlock.dpr. }

interface

type
  TRefProc = reference to procedure;

  TRec = record
    A: Integer;
    procedure Show;
  end;

  TRefUntyped = reference to procedure(const X);

var
  G: TRefProc;
  V: TRefUntyped;

implementation

procedure TRec.Show;
begin
  WriteLn(A);
end;

begin
  V := procedure(const X)
    begin
      G := TRec(X).Show;
    end;
  WriteLn(1);
end.
