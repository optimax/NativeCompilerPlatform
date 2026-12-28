program PropertyAddresses;
{ What the VCL takes the address of, and the overloads it names bare (TO-DO-PAS "Native Pascal: Addresses of Properties
  and Ancestors' Overloads of Bare Names"): @ of a property that reads a field, the field's address; @ of a property of a
  method pointer type, read by a field or a getter, compared with nil and with another of the same method on the same
  object (Vcl.Menus' @FClient.OnClick = @Action.OnExecute); a method named bare in a method of a class that declares an
  overload of it beside its ancestor's (Vcl.ComCtrls' TToolBar.Perform). Delphi's dcc64 37.0 prints the same. }

type
  TNotify = procedure(Sender: TObject) of object;

  TButtonInfo = record
    Index: Integer;
  end;

  TControl = class
  private
    FTag: Integer;
    FOnClick: TNotify;
    function GetOnOther: TNotify;
  public
    procedure Clicked(Sender: TObject);
    function Perform(Msg: Cardinal; WParam: NativeUInt; LParam: NativeInt): NativeInt; overload;
    property Tag: Integer read FTag write FTag;
    property OnClick: TNotify read FOnClick write FOnClick;
    property OnOther: TNotify read GetOnOther;
  end;

  TToolBar = class(TControl)
  public
    function Perform(Msg: Cardinal; WParam: NativeUInt; var LParam: TButtonInfo): NativeInt; overload;
    procedure Run;
  end;

function TControl.GetOnOther: TNotify;
begin
  Result := FOnClick;
end;

procedure TControl.Clicked(Sender: TObject);
begin
  WriteLn('clicked');
end;

function TControl.Perform(Msg: Cardinal; WParam: NativeUInt; LParam: NativeInt): NativeInt;
begin
  Result := Msg + WParam + LParam;
end;

function TToolBar.Perform(Msg: Cardinal; WParam: NativeUInt; var LParam: TButtonInfo): NativeInt;
begin
  LParam.Index := LParam.Index * 10;
  Result := Msg + WParam;
end;

procedure TToolBar.Run;
var
  Info: TButtonInfo;
begin
  WriteLn('perform: ', Perform(1, 2, 3));
  Info.Index := 4;
  WriteLn('perform a button: ', Perform(1, 2, Info), ' ', Info.Index);
end;

var
  Control, Other: TControl;
  Tag: PInteger;
  Bar: TToolBar;

begin
  Control := TControl.Create;
  Tag := @Control.Tag;
  Tag^ := 5;
  WriteLn('tag: ', Control.Tag);
  WriteLn('none: ', @Control.OnClick = nil, ' ', @Control.OnOther = nil);
  Control.OnClick := Control.Clicked;
  WriteLn('set: ', @Control.OnClick <> nil, ' ', @Control.OnOther <> nil);
  Other := TControl.Create;
  Other.OnClick := Control.Clicked;
  WriteLn('same: ', @Control.OnClick = @Other.OnClick);
  Other.OnClick(nil);
  Bar := TToolBar.Create;
  Bar.Run;
  Bar.Free;
  Other.Free;
  Control.Free;
end.

(* Output:
tag: 5
none: TRUE TRUE
set: TRUE TRUE
same: TRUE
clicked
perform: 6
perform a button: 3 40
*)
