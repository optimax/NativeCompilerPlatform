program WindowsShapes;
{ What Delphi's Windows units and the VCL need of assignments, pointers and lookups (TO-DO-PAS "Native Pascal: Delphi's
  Windows Units' Assignments, Pointers and Lookups"), and what Delphi refuses beside it, on the lines dcc64 37.0 does. }
uses
  ShapesUnit;

type
  TPlain = function(A: Integer): Integer;
  TMethod = procedure of object;
  TCallback = reference to procedure;
{$POINTERMATH ON}
  PCounts = ^Word;
{$POINTERMATH OFF}
  PSizes = ^Word;
  IShape = interface
    ['{12345678-9ABC-4DEF-8123-456789ABCDEF}']
  end;

  TWorker = class(TThread)
    procedure Execute(Canvas: TCanvas; State: string);
  end;

  TForm = class(TControl)
  private
    procedure SetFormHeight(Value: Integer);
  public
    property Height write SetFormHeight;
    property Width;
  end;

resourcestring
  SNo = 'No';

const
  Answers: array[0..1] of string = (SNo, SYes);
  Addresses: array[0..1] of Pointer = (@SNo, @SYes);
  Doubled = SNo + SNo; { E2026 }
  IShapeID = IShape;

var
  Address: Pointer;
  Plain: TPlain;
  Method: TMethod;
  Callback: TCallback;
  Counts: PCounts;
  Sizes: PSizes;
  Number: PInteger;
  Rec: PResStringRec;
  Guid: TGUID;
  Count: Integer;
  Form: TForm;
  Canvas: TCanvas;

procedure TWorker.Execute(Canvas: TCanvas; State: string);
begin
  with Canvas do
  begin
    State := 'drawn';
    Pen := 1;
    while not Terminated do
      Terminated := True;
  end;
end;

procedure TForm.SetFormHeight(Value: Integer);
begin
  Width := Value;
end;

begin
  Plain := Address;
  Method := Address; { E2010 }
  Callback := Address; { E2010 }
  Plain := Number; { E2010 }

  Counts := Counts + 1;
  Count := Counts - PCounts(Address);
  Sizes := Sizes + 1; { E2015 }
  Sizes := PSizes(PByte(Sizes) + 2);

  Rec := @SNo;
  Address := @SYes;
  Number := @SNo;
  Rec := Addresses[1];

  Guid := IShapeID;
  Count := IShapeID; { E2010 }

  Form := TForm.Create;
  Form.Height := Form.Height + 1;
  Count := Form.Width; { E2130: still written only }
  Canvas := TCanvas.Create;
  Canvas.State := 1; { E2361 }
end.
