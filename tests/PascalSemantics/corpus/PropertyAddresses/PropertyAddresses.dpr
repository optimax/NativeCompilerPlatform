program PropertyAddresses;
{ The addresses of properties and the overloads named bare that Delphi's VCL needs (TO-DO-PAS "Native Pascal: Addresses
  of Properties and Ancestors' Overloads of Bare Names"), and what Delphi refuses beside them, on the lines dcc64 37.0
  does. }

type
  TNotify = procedure(Sender: TObject) of object;

  TControl = class
  private
    FTag: Integer;
    FOnClick: TNotify;
    function GetCount: Integer;
    function GetItem(Index: Integer): Integer;
  public
    function Perform(Msg: Cardinal; LParam: NativeInt): NativeInt; overload;
    property Tag: Integer read FTag write FTag;
    property Count: Integer read GetCount;
    property Items[Index: Integer]: Integer read GetItem;
    property OnClick: TNotify read FOnClick write FOnClick;
  end;

  TToolBar = class(TControl)
  public
    function Perform(Msg: Cardinal; var LParam: string): NativeInt; overload;
    procedure Run;
  end;

function TControl.GetCount: Integer;
begin
  Result := 0;
end;

function TControl.GetItem(Index: Integer): Integer;
begin
  Result := Index;
end;

function TControl.Perform(Msg: Cardinal; LParam: NativeInt): NativeInt;
begin
  Result := LParam;
end;

function TToolBar.Perform(Msg: Cardinal; var LParam: string): NativeInt;
begin
  Result := Length(LParam);
end;

procedure TToolBar.Run;
var
  Text: string;
begin
  Perform(1, 2);
  Perform(1, Text);
  Perform(1, 'text'); { E2250 }
  Perform(1); { E2250 }
end;

var
  Control: TControl;
  P: Pointer;

begin
  Control := TControl.Create;
  P := @Control.Tag;
  P := @Control.OnClick;
  P := @Control.Count; { E2036 }
  P := @Control.Items[1]; { E2036 }
  Inc(Control.Tag); { E2064 }
end.
