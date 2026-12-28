partial unit PartialClassUnit;

interface

{$M+}

uses
  System.SysUtils;

type
  TagAttr = class(TCustomAttribute)
  private
    FName: string;
  public
    constructor Create(const AName: string);
    property Name: string read FName;
  end;

  IAlpha = interface
    ['{D7E6F5A4-3B2C-1D0E-9F8A-7B6C5D4E3F21}']
    function GetAlpha: Integer;
  end;

  IBeta = interface
    ['{D7E6F5A4-3B2C-1D0E-9F8A-7B6C5D4E3F22}']
    function GetBeta: Integer;
  end;

  TBaseWidget = class(TInterfacedObject)
  public
    function Describe: string; virtual;
  end;

  [TagAttr('part1')]
  TWidget = partial class(TBaseWidget, IAlpha)
  strict private
    FBaseValue: Integer;
    FLabelText: string;
  public
    SideEffects: Integer;
    constructor Create(AValue: Integer);
    function Describe: string; override;
    function GetAlpha: Integer;
    function BumpSideEffect: Integer;
    partial procedure OnCreated;
    partial procedure OnUnused(X: Integer);
    partial class procedure OnStaticHook;
  published
    property LabelText: string read FLabelText write FLabelText;
  end;

  TBox<T> = partial class
  private
    FPrefix: string;
  public
    constructor Create(const APrefix: string; const AItem: T);
    function Prefix: string;
  end;

implementation

constructor TagAttr.Create(const AName: string);
begin
  inherited Create;
  FName := AName;
end;

function TBaseWidget.Describe: string;
begin
  Result := 'base';
end;

constructor TWidget.Create(AValue: Integer);
begin
  inherited Create;
  FBaseValue := AValue;
  FLabelText := 'widget';
  InitializeParts;
end;

function TWidget.Describe: string;
begin
  Result := 'widget:' + FDesignerTag + ':' + IntToStr(FBaseValue);
end;

function TWidget.GetAlpha: Integer;
begin
  Result := FBaseValue + 1;
end;

function TWidget.BumpSideEffect: Integer;
begin
  Inc(SideEffects);
  Result := SideEffects;
end;

constructor TBox<T>.Create(const APrefix: string; const AItem: T);
begin
  inherited Create;
  FPrefix := APrefix;
  FItem := AItem;
end;

function TBox<T>.Prefix: string;
begin
  Result := FPrefix;
end;

initialization
  WriteLn('init:part1');

finalization
  WriteLn('fin:part1');

end.
