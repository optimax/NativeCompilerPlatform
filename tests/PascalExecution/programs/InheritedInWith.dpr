program InheritedInWith;
{ inherited inside a with statement, as dcc64 37.0 calls it (TO-DO-PAS "Compile VCL: The Run-Time Library's Names the VCL Uses
  That npas's Units Lack", Vcl.Controls' THintWindow descendants' SetHintSize and PaintHint): the method's ancestor's
  method, inherited X(...) and a bare inherited, where the with statement's object has a method of the name; the with
  statement's object's other methods still found bare. }
{$APPTYPE CONSOLE}

type
  THintWin = class
    Caption: string;
    procedure Show; virtual;
    procedure SetSize(W: THintWin); virtual;
    procedure Paint(W: THintWin); virtual;
  end;

  THint = class
    procedure SetSize(W: THintWin); virtual;
    procedure Paint(W: THintWin); virtual;
  end;

  TBalloon = class(THint)
    procedure SetSize(W: THintWin); override;
    procedure Paint(W: THintWin); override;
  end;

procedure THintWin.Show;
begin
  WriteLn('THintWin.Show ', Caption);
end;

procedure THintWin.SetSize(W: THintWin);
begin
  WriteLn('THintWin.SetSize');
end;

procedure THintWin.Paint(W: THintWin);
begin
  WriteLn('THintWin.Paint');
end;

procedure THint.SetSize(W: THintWin);
begin
  WriteLn('THint.SetSize ', W.Caption);
end;

procedure THint.Paint(W: THintWin);
begin
  WriteLn('THint.Paint ', W.Caption);
end;

procedure TBalloon.SetSize(W: THintWin);
begin
  with W do
  begin
    Show;
    inherited SetSize(W);
    inherited;
    SetSize(W);
  end;
end;

procedure TBalloon.Paint(W: THintWin);
begin
  with W do
  begin
    inherited Paint(W);
    inherited;
    Paint(W);
  end;
end;

var
  B: TBalloon;
  W: THintWin;
begin
  W := THintWin.Create;
  W.Caption := 'w';
  B := TBalloon.Create;
  B.SetSize(W);
  B.Paint(W);
  B.Free;
  W.Free;
end.

(* Output:
THintWin.Show w
THint.SetSize w
THint.SetSize w
THintWin.SetSize
THint.Paint w
THint.Paint w
THintWin.Paint
*)
