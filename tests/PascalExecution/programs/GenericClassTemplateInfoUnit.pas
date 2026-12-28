unit GenericClassTemplateInfoUnit;
{ Companion unit for GenericClassTemplateInfo.dpr (TO-DO-PAS "Native Pascal: Generic Classes as Templates, Step 4: The Rest
  of the Information"): generic classes declared in a unit's interface so that System.Rtti's QualifiedName and FindType
  behave identically in npas and dcc64 37.0. }

interface

uses
  System.SysUtils, System.Classes;

type
  TagAttribute = class(TCustomAttribute)
  private
    FText: string;
    FLevel: Integer;
  public
    constructor Create(const AText: string; ALevel: Integer = 1);
    property Text: string read FText;
    property Level: Integer read FLevel;
  end;

  TColor = (clRed, clGreen, clBlue);
  TColors = set of TColor;

  TPartner = class
  public
    Code: Integer;
    constructor Create(ACode: Integer);
  end;

  TPingMsg = record
    Msg: Cardinal;
    Value: Integer;
  end;

  TCustomMsg = record
    Msg: Cardinal;
    Payload: Integer;
  end;

  {$M+}
  [Tag('box', 2)]
  TBox<T> = class
  private
    [Tag('valfield')]
    FValue: T;
    FCount: Integer;
    FName: string;
    FColor: TColor;
    FColors: TColors;
    FFlag: Boolean;
    FOnNotify: TNotifyEvent;
    FSecret: Integer;
    FItems: TArray<T>;
    procedure SetCount(AValue: Integer);
    function GetIndexed(Index: Integer): Integer;
    function IsNameStored: Boolean;
  protected
    property Secret: Integer read FSecret write FSecret default 3;
  public
    FPartner: TPartner;
    constructor Create(const AValue: T; ACount: Integer); virtual;
    destructor Destroy; override;
    function Kind: string; dynamic;
    [Tag('getmethod', 5)]
    function Get: T;
    procedure Put(const AValue: T);
    procedure Bump(var Delta: Integer);
    class function ItemSize: Integer;
    class function FixedTag: Integer; static;
    property Items: TArray<T> read FItems write FItems;
    [Tag('valprop')]
    property Value: T read FValue write FValue;
  published
    FPublishedPartner: TPartner;
    procedure OnPing(Sender: TObject);
    property Count: Integer read FCount write SetCount default 10;
    property Name: string read FName write FName stored IsNameStored;
    property Color: TColor read FColor write FColor default clGreen;
    property Colors: TColors read FColors write FColors;
    property Flag: Boolean read FFlag write FFlag stored False;
    property Partner: TPartner read FPartner write FPartner;
    property OnNotify: TNotifyEvent read FOnNotify write FOnNotify;
    property Twice: Integer index 4 read GetIndexed;
  end;

  TSubBox<T> = class(TBox<T>)
  public
    function Kind: string; override;
  published
    property Secret;
    property Count default 20;
  end;

  TIntBox = class(TBox<Integer>)
  public
    function Kind: string; override;
  end;

  TDoubleBox = TBox<Double>;

  {$M+}
  TValBox<T> = class
  private
    FVal: T;
  public
    constructor Create(const AVal: T);
    function Get: T;
  published
    property Val: T read FVal write FVal;
  end;

  TMsgBase<T> = class
  public
    FLast: T;
    FLog: string;
    procedure DefaultHandler(var Message); override;
    procedure HandlePing(var M: TPingMsg); message 101;
    procedure HandleRaw(var M); message 102;
  end;

  TSubMsg<T> = class(TMsgBase<T>)
  public
    procedure HandlePing(var M: TPingMsg); message 101;
  end;

  TClosedMsg = class(TMsgBase<Integer>)
  public
    procedure HandlePing(var M: TPingMsg); message 101;
  end;

  TMsgTyped<T> = class
  public
    FReceived: T;
    procedure HandleTyped(var M: T); message 103;
  end;

implementation

constructor TagAttribute.Create(const AText: string; ALevel: Integer);
begin
  inherited Create;
  FText := AText;
  FLevel := ALevel;
end;

constructor TPartner.Create(ACode: Integer);
begin
  inherited Create;
  Code := ACode;
end;

constructor TBox<T>.Create(const AValue: T; ACount: Integer);
begin
  inherited Create;
  FValue := AValue;
  FCount := ACount;
  FSecret := 3;
end;

destructor TBox<T>.Destroy;
begin
  WriteLn('destroy ', ClassName, ' ', FCount);
  inherited;
end;

procedure TBox<T>.SetCount(AValue: Integer);
begin
  FCount := AValue;
end;

function TBox<T>.GetIndexed(Index: Integer): Integer;
begin
  Result := FCount + Index * 2;
end;

function TBox<T>.IsNameStored: Boolean;
begin
  Result := FName <> '';
end;

function TBox<T>.Kind: string;
begin
  Result := 'box:' + ClassName;
end;

function TBox<T>.Get: T;
begin
  Result := FValue;
end;

procedure TBox<T>.Put(const AValue: T);
begin
  FValue := AValue;
end;

procedure TBox<T>.Bump(var Delta: Integer);
begin
  Inc(FCount, Delta);
  Delta := FCount;
end;

class function TBox<T>.ItemSize: Integer;
begin
  Result := SizeOf(T);
end;

class function TBox<T>.FixedTag: Integer;
begin
  Result := 99;
end;

procedure TBox<T>.OnPing(Sender: TObject);
begin
  WriteLn('OnPing ', ClassName, ' count=', FCount, ' sender=', Sender = Self);
end;

function TSubBox<T>.Kind: string;
begin
  Result := 'sub>' + inherited Kind;
end;

function TIntBox.Kind: string;
begin
  Result := 'int>' + inherited Kind;
end;

constructor TValBox<T>.Create(const AVal: T);
begin
  inherited Create;
  FVal := AVal;
end;

function TValBox<T>.Get: T;
begin
  Result := FVal;
end;

procedure TMsgBase<T>.DefaultHandler(var Message);
begin
  FLog := FLog + 'default(' + IntToStr(PWord(@Message)^) + ');';
end;

procedure TMsgBase<T>.HandlePing(var M: TPingMsg);
begin
  FLog := FLog + 'base101(' + IntToStr(M.Value) + ',' + IntToStr(SizeOf(T)) + ');';
end;

procedure TMsgBase<T>.HandleRaw(var M);
begin
  FLog := FLog + 'raw102(' + IntToStr(TPingMsg(M).Value) + ');';
  inherited;
end;

procedure TSubMsg<T>.HandlePing(var M: TPingMsg);
begin
  FLog := FLog + 'sub101(' + IntToStr(M.Value) + ');';
  inherited;
end;

procedure TClosedMsg.HandlePing(var M: TPingMsg);
begin
  FLog := FLog + 'closed101(' + IntToStr(M.Value) + ');';
  inherited;
end;

procedure TMsgTyped<T>.HandleTyped(var M: T);
begin
  FReceived := M;
end;

end.
