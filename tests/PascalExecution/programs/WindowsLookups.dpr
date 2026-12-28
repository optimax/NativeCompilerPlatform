program WindowsLookups;
{ What the binder refused in Delphi's Windows units and the VCL (TO-DO-PAS "Native Pascal: Delphi's Windows Units'
  Assignments, Pointers and Lookups"), with the unit LookupShapes: class constructors and destructors that no name
  finds, beside a constructor and a destructor of their names; a with statement over an object of a type of another
  unit, in which a name of a private member of the type is the routine's parameter; a protected member of a method's
  class, seen in a with statement over an object of another type; a property redeclared with another writer and a
  stored specifier, which keeps its ancestor's reader; a with statement over an object of a type of another unit, in
  which the names of its protected methods are the method's class's own and the routine's parameter; a nested class's
  method using its enclosing class's strict members (Vcl.Forms' TFormStyleHook's hooks); a property redeclared in a
  protected section, still public; calls that pass over protected overloads. Delphi's dcc64 37.0 prints the same. }
uses
  LookupShapes;

type
  TQuickJob = class(TJob)
  public
    procedure Run(Panel: TPanel);
  end;

  TForm = class(TControl)
  private
    procedure SetFormHeight(Value: Integer);
    function HeightStored: Boolean;
  public
    property Height write SetFormHeight stored HeightStored;
  end;

  TImages = class
    procedure Draw(X: Integer);
    procedure Run(Graphic: TGraphic; Height: Integer);
  end;

  THook = class
  strict private
    FSecret: Integer;
  strict protected
    function Shown: Integer;
  public
    type
      TBarHook = class
        procedure Peek(Hook: THook);
      end;
  end;

procedure TQuickJob.Run(Panel: TPanel);
begin
  Stopped := True;
  with Panel do
    WriteLn('job on ', Name, ' stopped: ', Stopped);
end;

procedure TForm.SetFormHeight(Value: Integer);
begin
  WriteLn('form height ', Value);
  SetHeight(Value * 2);
end;

function TForm.HeightStored: Boolean;
begin
  Result := Height > 0;
end;

procedure TImages.Draw(X: Integer);
begin
  WriteLn('images draw ', X);
end;

procedure TImages.Run(Graphic: TGraphic; Height: Integer);
begin
  with Graphic do
  begin
    Draw(5);
    WriteLn('height ', Height);
  end;
end;

function THook.Shown: Integer;
begin
  Result := 7;
end;

procedure THook.TBarHook.Peek(Hook: THook);
begin
  Hook.FSecret := 3;
  WriteLn('bar hook: ', Hook.FSecret, ' ', Hook.Shown);
end;

procedure Show(Panel: TPanel; const State: string);
begin
  with Panel do
    WriteLn('shown: ', Name, ' ', State);
end;

var
  Engine: TEngine;
  Panel: TPanel;
  Job: TQuickJob;
  Form: TForm;
  Images: TImages;
  Graphic: TGraphic;
  Hook: THook;
  BarHook: THook.TBarHook;
  Window, Other: TWindow;

begin
  Engine := TEngine.Create;
  WriteLn('engine: ', Engine.ClassName, ' ', TEngine.Starts);
  Engine.Free;
  Panel := TPanel.Create('left');
  WriteLn('panel: ', Panel.Name);
  Show(Panel, 'docked');
  Job := TQuickJob.Create;
  Job.Run(Panel);
  Job.Free;
  Panel.Free;
  Form := TForm.Create;
  Form.Height := 5;
  WriteLn('height: ', Form.Height, ', stored: ', Form.HeightStored);
  Form.Free;
  Images := TImages.Create;
  Graphic := TGraphic.Create;
  Images.Run(Graphic, 4);
  Graphic.Free;
  Images.Free;
  Hook := THook.Create;
  BarHook := THook.TBarHook.Create;
  BarHook.Peek(Hook);
  BarHook.Free;
  Hook.Free;
  Window := TWindow.Create;
  Other := TWindow.Create;
  Window.Height := 8;
  WriteLn('window height: ', Window.Height);
  TWindow.Sync(nil, 3);
  WriteLn('equals: ', Window.Equals(Other), ' ', Window.Equals(Window));
  Other.Free;
  Window.Free;
end.

(* Output:
panels started
engine: TEngine 1
panel: left
shown: left docked
job on left stopped: TRUE
panel left destroyed
form height 5
height: 10, stored: TRUE
images draw 5
height 4
bar hook: 3 7
window height: 8
class sync 3 TRUE
equals: FALSE TRUE
panels finished
*)

(* Libraries: LookupShapes *)
