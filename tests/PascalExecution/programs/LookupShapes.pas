unit LookupShapes;
{ The unit WindowsLookups.dpr uses (TO-DO-PAS "Native Pascal: Delphi's Windows Units' Assignments, Pointers and Lookups"):
  a class whose private class constructor is named Create (TEngine, as Vcl.Themes' TCustomStyleEngine), so that
  TEngine.Create is TObject's constructor; a class with a class constructor and destructor beside its constructor and
  destructor of the same names (TPanel, as Vcl.Forms' TScrollBox), and a private field State that a with statement in
  another unit passes over (as TCanvas' of Vcl.Graphics); a class with a protected member that a descendant's method
  reaches in a with statement over another object (TJob, as TThread's Terminated); a class whose property a descendant
  redeclares with another writer (TControl, as Vcl.Controls' TControl.ClientHeight); a class with protected methods that
  a with statement in another unit passes over (TGraphic, as Vcl.Graphics' TBitmap.Draw in Vcl.ImgList); a class that
  redeclares a public property in its protected section, which stays public (TWindow, as Vcl.Forms' TCustomForm.Width),
  with protected overloads that another unit's calls pass over (as TGraphic.Equals and TThread.Synchronize). }

interface

type
  TEngine = class
  private
    class constructor Create;
  public
    class function Starts: Integer;
  end;

  TPanel = class
  private
    FName: string;
    State: Integer;
    class constructor Create;
    class destructor Destroy;
  public
    constructor Create(const AName: string);
    destructor Destroy; override;
    property Name: string read FName;
  end;

  TJob = class
  protected
    Stopped: Boolean;
  end;

  TControl = class
  private
    FHeight: Integer;
  protected
    procedure SetHeight(Value: Integer);
  public
    property Height: Integer read FHeight write SetHeight;
  end;

  TWindow = class(TControl)
  protected
    property Height;
    procedure Sync(Value: Integer); overload;
    function Equals(Window: TWindow): Boolean; reintroduce; overload;
  public
    class procedure Sync(Window: TWindow; Value: Integer); overload; static;
  end;

  TGraphic = class
  protected
    procedure Draw(X: Integer);
    function Height: Integer;
  end;

implementation

var
  EngineStarts: Integer;

class constructor TEngine.Create;
begin
  Inc(EngineStarts);
end;

class function TEngine.Starts: Integer;
begin
  Result := EngineStarts;
end;

class constructor TPanel.Create;
begin
  WriteLn('panels started');
end;

class destructor TPanel.Destroy;
begin
  WriteLn('panels finished');
end;

constructor TPanel.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
  State := 1;
end;

destructor TPanel.Destroy;
begin
  WriteLn('panel ', FName, ' destroyed');
  inherited;
end;

procedure TWindow.Sync(Value: Integer);
begin
  WriteLn('protected sync ', Value);
end;

function TWindow.Equals(Window: TWindow): Boolean;
begin
  WriteLn('protected equals');
  Result := True;
end;

class procedure TWindow.Sync(Window: TWindow; Value: Integer);
begin
  WriteLn('class sync ', Value, ' ', Window = nil);
end;

procedure TGraphic.Draw(X: Integer);
begin
  WriteLn('graphic draw ', X);
end;

function TGraphic.Height: Integer;
begin
  Result := 99;
end;

procedure TControl.SetHeight(Value: Integer);
begin
  FHeight := Value;
end;

end.
