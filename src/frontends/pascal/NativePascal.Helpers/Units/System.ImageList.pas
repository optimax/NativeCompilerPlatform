unit System.ImageList;

{ Delphi's System.ImageList (TO-DO-PAS "Compile VCL: System.ImageList"): TBaseImageList, the base of the user interfaces'
  image lists (Vcl.ImgList's TCustomImageList), and TImageLink, through which an object hears of an image list's
  changes. A list holds its links, each once; AddLink makes a link's Images the list and DeleteLink makes it nil, the
  link held or not, as Delphi 13's do. A link set to another list or index calls its Change, unless IgnoreImages or
  IgnoreIndex says not to, and Change calls OnChange with the link's list (nil for none). A list's Change calls DoChange
  at once, or, while the list is loaded, updated (BeginUpdate to the last EndUpdate) or destroyed, after its loading or
  update ends, and not at all once it is destroyed. A link freed leaves its list without a change; a list freed sets
  each of its links' Images to nil, which calls their Change. A list's links in Links are numbered from 0 (EListError
  past them). Written for Native Pascal from the unit's interface and dcc64 37.0's behaviour: nothing in it is copied
  from Delphi's run-time library. }

interface

uses
  System.Classes, System.UITypes;

type
  TImageLink = class;

  TBaseImageList = class(TComponent)
  strict private
    FUpdateCount: Integer;
    FLinks: array of TImageLink;
    FLinkCount: Integer;
    FChanged: Boolean;
  private
    function GetLinkCount: Integer;
    function GetLinks(const Index: Integer): TImageLink;
    function IndexOfLink(Link: TImageLink): Integer;
  protected
    procedure AddLink(Link: TImageLink);
    procedure DeleteLink(Link: TImageLink);
    property LinkCount: Integer read GetLinkCount;
    property Links[const Index: Integer]: TImageLink read GetLinks;
    function LinkContains(const Link: TImageLink; const StartIndex: Integer = -1): Boolean;
    procedure DoChange; virtual; abstract;
    function GetCount: Integer; virtual; abstract;
    procedure Updated; override;
    procedure Loaded; override;
  public
    procedure BeforeDestruction; override;
    procedure Change; virtual;
    procedure BeginUpdate;
    procedure EndUpdate;
    property Count: Integer read GetCount;
  end;

  TImageLink = class
  private
    FImages: TBaseImageList;
    FImageIndex: TImageIndex;
    FIgnoreIndex: Boolean;
    FOnChange: TNotifyEvent;
    FIgnoreImages: Boolean;
    procedure SetImageList(const Value: TBaseImageList);
    procedure SetImageIndex(const Value: TImageIndex);
  public
    constructor Create; virtual;
    destructor Destroy; override;
    procedure Change; virtual;
    property Images: TBaseImageList read FImages write SetImageList;
    property ImageIndex: TImageIndex read FImageIndex write SetImageIndex;
    property IgnoreIndex: Boolean read FIgnoreIndex write FIgnoreIndex;
    property IgnoreImages: Boolean read FIgnoreImages write FIgnoreImages;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
  end;

implementation

uses
  System.SysUtils;

{ TBaseImageList }

function TBaseImageList.GetLinkCount: Integer;
begin
  Result := FLinkCount;
end;

function TBaseImageList.GetLinks(const Index: Integer): TImageLink;
begin
  if (Index < 0) or (Index >= FLinkCount) then
    ListIndexError(Index, FLinkCount - 1, Self);
  Result := FLinks[Index];
end;

function TBaseImageList.IndexOfLink(Link: TImageLink): Integer;
var
  I: Integer;
begin
  for I := 0 to FLinkCount - 1 do
    if FLinks[I] = Link then
      Exit(I);
  Result := -1;
end;

procedure TBaseImageList.AddLink(Link: TImageLink);
begin
  if Link = nil then
    Exit;
  if IndexOfLink(Link) < 0 then
  begin
    if FLinkCount = Length(FLinks) then
      SetLength(FLinks, FLinkCount * 2 + 4);
    FLinks[FLinkCount] := Link;
    Inc(FLinkCount);
  end;
  Link.FImages := Self;
end;

procedure TBaseImageList.DeleteLink(Link: TImageLink);
var
  Index, I: Integer;
begin
  if Link = nil then
    Exit;
  Index := IndexOfLink(Link);
  if Index >= 0 then
  begin
    Dec(FLinkCount);
    for I := Index to FLinkCount - 1 do
      FLinks[I] := FLinks[I + 1];
    FLinks[FLinkCount] := nil;
  end;
  Link.FImages := nil;
end;

function TBaseImageList.LinkContains(const Link: TImageLink; const StartIndex: Integer): Boolean;
begin
  // The link at StartIndex is looked at first, then all of them.
  if (StartIndex >= 0) and (StartIndex < FLinkCount) and (FLinks[StartIndex] = Link) then
    Result := Link <> nil
  else
    Result := (Link <> nil) and (IndexOfLink(Link) >= 0);
end;

procedure TBaseImageList.Change;
begin
  if ComponentState * [csLoading, csDestroying, csUpdating] <> [] then
    FChanged := True
  else
  begin
    FChanged := False;
    DoChange;
  end;
end;

procedure TBaseImageList.BeginUpdate;
begin
  if FUpdateCount = 0 then
    Updating;
  Inc(FUpdateCount);
end;

procedure TBaseImageList.EndUpdate;
begin
  if FUpdateCount = 0 then
    Exit;
  Dec(FUpdateCount);
  if FUpdateCount = 0 then
    Updated;
end;

procedure TBaseImageList.Updated;
begin
  inherited;
  if FChanged then
    Change;
end;

procedure TBaseImageList.Loaded;
begin
  inherited;
  if FChanged then
    Change;
end;

procedure TBaseImageList.BeforeDestruction;
var
  I: Integer;
begin
  inherited;
  // Each link is set to no list, from the last; one whose Images names another list leaves that one.
  for I := FLinkCount - 1 downto 0 do
    if I < FLinkCount then
      FLinks[I].Images := nil;
  FLinks := nil;
  FLinkCount := 0;
end;

{ TImageLink }

constructor TImageLink.Create;
begin
  inherited Create;
  FImageIndex := -1;
end;

destructor TImageLink.Destroy;
begin
  if FImages <> nil then
    FImages.DeleteLink(Self);
  inherited;
end;

procedure TImageLink.SetImageList(const Value: TBaseImageList);
begin
  if Value = FImages then
    Exit;
  if FImages <> nil then
    FImages.DeleteLink(Self);
  if Value <> nil then
    Value.AddLink(Self);
  if not FIgnoreImages then
    Change;
end;

procedure TImageLink.SetImageIndex(const Value: TImageIndex);
begin
  if Value = FImageIndex then
    Exit;
  FImageIndex := Value;
  if not FIgnoreIndex then
    Change;
end;

procedure TImageLink.Change;
begin
  if Assigned(FOnChange) then
    FOnChange(FImages);
end;

end.
