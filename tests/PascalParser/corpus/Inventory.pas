unit Corpus.Inventory;
{ A small inventory, written as a unit of a real program is (TO-DO-PAS "Aster: The Parser Corpus and Checks"): the
  constructs of the other corpus files used together. Written for these checks. }

interface

uses
  System.SysUtils, System.Classes, System.Generics.Collections, System.Generics.Defaults;

type
  EInventoryError = class(Exception);
  EOutOfStock = class(EInventoryError)
  private
    FSku: string;
  public
    constructor Create(const ASku: string; Wanted, Available: Integer);
    property Sku: string read FSku;
  end;

  TCategory = (cTools, cParts, cSupplies);
  TCategories = set of TCategory;

  TMoney = record
  strict private
    FCents: Int64;
  public
    class function FromCents(Cents: Int64): TMoney; static; inline;
    class operator Add(const A, B: TMoney): TMoney;
    class operator Multiply(const A: TMoney; Count: Integer): TMoney;
    class operator GreaterThan(const A, B: TMoney): Boolean;
    function ToString: string;
    property Cents: Int64 read FCents;
  end;

  TItem = class
  private
    FSku: string;
    FName: string;
    FCategory: TCategory;
    FPrice: TMoney;
    FQuantity: Integer;
  public
    constructor Create(const ASku, AName: string; ACategory: TCategory; APrice: TMoney);
    function Value: TMoney;
    property Sku: string read FSku;
    property Name: string read FName;
    property Category: TCategory read FCategory;
    property Price: TMoney read FPrice;
    property Quantity: Integer read FQuantity write FQuantity;
  end;

  TStockEvent = procedure(Sender: TObject; Item: TItem; Delta: Integer) of object;

  TInventory = class
  private
    FItems: TObjectDictionary<string, TItem>;
    FOnChange: TStockEvent;
    function GetItem(const Sku: string): TItem;
    function GetCount: Integer;
  protected
    procedure Changed(Item: TItem; Delta: Integer); virtual;
  public
    constructor Create;
    destructor Destroy; override;
    procedure Add(Item: TItem);
    procedure Receive(const Sku: string; Count: Integer);
    procedure Ship(const Sku: string; Count: Integer);
    function Find(const Match: TPredicate<TItem>): TArray<TItem>;
    function Total(Categories: TCategories = [cTools..cSupplies]): TMoney;
    function Report: TStrings;
    property Items[const Sku: string]: TItem read GetItem; default;
    property Count: Integer read GetCount;
    property OnChange: TStockEvent read FOnChange write FOnChange;
  end;

const
  CategoryNames: array[TCategory] of string = ('Tools', 'Parts', 'Supplies');
  LowStock = 5;

implementation

{ EOutOfStock }

constructor EOutOfStock.Create(const ASku: string; Wanted, Available: Integer);
begin
  inherited CreateFmt('%s: %d wanted, %d available', [ASku, Wanted, Available]);
  FSku := ASku;
end;

{ TMoney }

class function TMoney.FromCents(Cents: Int64): TMoney;
begin
  Result.FCents := Cents;
end;

class operator TMoney.Add(const A, B: TMoney): TMoney;
begin
  Result := TMoney.FromCents(A.Cents + B.Cents);
end;

class operator TMoney.Multiply(const A: TMoney; Count: Integer): TMoney;
begin
  Result := TMoney.FromCents(A.Cents * Count);
end;

class operator TMoney.GreaterThan(const A, B: TMoney): Boolean;
begin
  Result := A.Cents > B.Cents;
end;

function TMoney.ToString: string;
begin
  Result := Format('%d.%.2d', [FCents div 100, Abs(FCents mod 100)]);
  if FCents < 0 then
    Result := '-' + Result;
end;

{ TItem }

constructor TItem.Create(const ASku, AName: string; ACategory: TCategory; APrice: TMoney);
begin
  inherited Create;
  FSku := ASku;
  FName := AName;
  FCategory := ACategory;
  FPrice := APrice;
end;

function TItem.Value: TMoney;
begin
  Result := FPrice * FQuantity;
end;

{ TInventory }

constructor TInventory.Create;
begin
  inherited;
  FItems := TObjectDictionary<string, TItem>.Create([doOwnsValues]);
end;

destructor TInventory.Destroy;
begin
  FItems.Free;
  inherited;
end;

function TInventory.GetItem(const Sku: string): TItem;
begin
  if not FItems.TryGetValue(Sku, Result) then
    raise EInventoryError.CreateFmt('Unknown item %s', [Sku]);
end;

function TInventory.GetCount: Integer;
begin
  Result := FItems.Count;
end;

procedure TInventory.Changed(Item: TItem; Delta: Integer);
begin
  if Assigned(FOnChange) then
    FOnChange(Self, Item, Delta);
end;

procedure TInventory.Add(Item: TItem);
begin
  if FItems.ContainsKey(Item.Sku) then
    raise EInventoryError.Create('Duplicate ' + Item.Sku);
  FItems.Add(Item.Sku, Item);
  Changed(Item, Item.Quantity);
end;

procedure TInventory.Receive(const Sku: string; Count: Integer);
var
  Item: TItem;
begin
  Assert(Count > 0, 'nothing received');
  Item := Items[Sku];
  Item.Quantity := Item.Quantity + Count;
  Changed(Item, Count);
end;

procedure TInventory.Ship(const Sku: string; Count: Integer);
begin
  var Item := Items[Sku];
  if Item.Quantity < Count then
    raise EOutOfStock.Create(Sku, Count, Item.Quantity);
  Item.Quantity := Item.Quantity - Count;
  Changed(Item, -Count);
end;

function TInventory.Find(const Match: TPredicate<TItem>): TArray<TItem>;
var
  Found: TList<TItem>;
begin
  Found := TList<TItem>.Create;
  try
    for var Item in FItems.Values do
      if Match(Item) then
        Found.Add(Item);
    Found.Sort(TComparer<TItem>.Construct(
      function(const Left, Right: TItem): Integer
      begin
        Result := CompareText(Left.Name, Right.Name);
      end));
    Result := Found.ToArray;
  finally
    Found.Free;
  end;
end;

function TInventory.Total(Categories: TCategories): TMoney;
var
  Item: TItem;
begin
  Result := TMoney.FromCents(0);
  for Item in FItems.Values do
    if Item.Category in Categories then
      Result := Result + Item.Value;
end;

function TInventory.Report: TStrings;
var
  Item: TItem;
  Line: string;
begin
  Result := TStringList.Create;
  try
    for Item in Find(function(const I: TItem): Boolean begin Result := True end) do
    begin
      Line := Format('%-8s %-20s %-8s %5d %10s', [Item.Sku, Item.Name, CategoryNames[Item.Category],
        Item.Quantity, Item.Value.ToString]);
      if Item.Quantity < LowStock then
        Line := Line + ' (low)';
      Result.Add(Line);
    end;
    Result.Add(Format('%46s %10s', ['Total', Total.ToString]));
  except
    Result.Free;
    raise;
  end;
end;

end.
