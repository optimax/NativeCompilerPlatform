unit FormResourcesData;

(* The data module of FormResources (TO-DO-PAS "npas: Resources of {$R} Directives"): its form, FormResourcesData.dfm in
  text, is linked by the directive below as a resource of its class's name, and read when it is made. *)

interface

uses
  System.SysUtils, System.Classes;

type
  TShade = (shRed, shGreen, shBlue);
  TShades = set of TShade;

  TPart = class(TCollectionItem)
  private
    FCaption: string;
    FWeight: Integer;
  published
    property Caption: string read FCaption write FCaption;
    property Weight: Integer read FWeight write FWeight default 0;
  end;

  TGadget = class(TComponent)
  private
    FCount: Integer;
    FTitle: string;
    FShade: TShade;
    FShades: TShades;
    FEnabled: Boolean;
    FRatio: Double;
    FBig: Int64;
    FLines: TStrings;
    FParts: TOwnedCollection;
    FBuddy: TGadget;
    FOnPing: TNotifyEvent;
    procedure SetLines(Value: TStrings);
    procedure SetParts(Value: TOwnedCollection);
  protected
    procedure Loaded; override;
  public
    constructor Create(AOwner: TComponent); override;
    destructor Destroy; override;
  published
    property Count: Integer read FCount write FCount default 3;
    property Title: string read FTitle write FTitle;
    property Shade: TShade read FShade write FShade default shRed;
    property Shades: TShades read FShades write FShades;
    property Enabled: Boolean read FEnabled write FEnabled default True;
    property Ratio: Double read FRatio write FRatio;
    property Big: Int64 read FBig write FBig;
    property Lines: TStrings read FLines write SetLines;
    property Parts: TOwnedCollection read FParts write SetParts;
    property Buddy: TGadget read FBuddy write FBuddy;
    property OnPing: TNotifyEvent read FOnPing write FOnPing;
  end;

  TStore = class(TDataModule)
    First: TGadget;
    Second: TGadget;
    procedure StoreCreate(Sender: TObject);
    procedure Ping(Sender: TObject);
  end;

implementation

{$R *.dfm}

constructor TGadget.Create(AOwner: TComponent);
begin
  inherited Create(AOwner);
  FCount := 3;
  FEnabled := True;
  FLines := TStringList.Create;
  FParts := TOwnedCollection.Create(Self, TPart);
end;

destructor TGadget.Destroy;
begin
  FParts.Free;
  FLines.Free;
  inherited Destroy;
end;

procedure TGadget.SetLines(Value: TStrings);
begin
  FLines.Assign(Value);
end;

procedure TGadget.SetParts(Value: TOwnedCollection);
begin
  FParts.Assign(Value);
end;

procedure TGadget.Loaded;
begin
  Writeln('loaded ', Name);
  inherited Loaded;
end;

procedure TStore.StoreCreate(Sender: TObject);
begin
  Writeln('created ', TComponent(Sender).Name, ' with ', ComponentCount, ' components');
end;

procedure TStore.Ping(Sender: TObject);
begin
  Writeln('ping from ', TComponent(Sender).Name);
end;

end.
