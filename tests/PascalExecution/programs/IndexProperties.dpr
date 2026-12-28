program IndexProperties;
{ A property's index specifier (TO-DO-PAS "Native Pascal: The Reference's Smaller Gaps"), as Delphi's: its reader and
  writer are given its constant after the property's own indexes and before the value, so that several properties
  share them; a class's, a record's and an array property's. }
const
  DepthIndex = 2;
type
  TBox = class
  private
    FSizes: array[0..2] of Integer;
    function GetSize(Index: Integer): Integer;
    procedure SetSize(Index: Integer; Value: Integer);
  public
    property Width: Integer index 0 read GetSize write SetSize;
    property Height: Integer index 1 read GetSize write SetSize;
    property Depth: Integer index DepthIndex read GetSize write SetSize;
  end;

  TColor = record
  private
    FParts: array[0..2] of Byte;
    function GetPart(Index: Integer): Byte;
    procedure SetPart(Index: Integer; Value: Byte);
  public
    property Red: Byte index 0 read GetPart write SetPart;
    property Green: Byte index 1 read GetPart write SetPart;
    property Blue: Byte index 2 read GetPart write SetPart;
  end;

  TGrid = class
  private
    FCells: array[0..1, 0..3] of string;
    function GetCell(Column, Layer: Integer): string;
    procedure SetCell(Column, Layer: Integer; const Value: string);
  public
    property Top[Column: Integer]: string index 0 read GetCell write SetCell;
    property Bottom[Column: Integer]: string index 1 read GetCell write SetCell;
  end;

function TBox.GetSize(Index: Integer): Integer;
begin
  Result := FSizes[Index];
end;

procedure TBox.SetSize(Index: Integer; Value: Integer);
begin
  WriteLn('size ', Index, ' := ', Value);
  FSizes[Index] := Value;
end;

function TColor.GetPart(Index: Integer): Byte;
begin
  Result := FParts[Index];
end;

procedure TColor.SetPart(Index: Integer; Value: Byte);
begin
  FParts[Index] := Value;
end;

function TGrid.GetCell(Column, Layer: Integer): string;
begin
  Result := FCells[Layer, Column];
end;

procedure TGrid.SetCell(Column, Layer: Integer; const Value: string);
begin
  FCells[Layer, Column] := Value;
end;

var
  Box: TBox;
  Color: TColor;
  Grid: TGrid;
begin
  Box := TBox.Create;
  Box.Width := 3;
  Box.Height := 4;
  Box.Depth := 5;
  Box.Height := Box.Height + 1;
  WriteLn('volume ', Box.Width * Box.Height * Box.Depth);
  Box.Free;
  Color.Red := 255;
  Color.Green := 128;
  Color.Blue := Color.Green div 2;
  WriteLn('color ', Color.Red, ' ', Color.Green, ' ', Color.Blue);
  Grid := TGrid.Create;
  Grid.Top[0] := 'a';
  Grid.Top[3] := 'b';
  Grid.Bottom[3] := Grid.Top[3] + Grid.Top[0];
  WriteLn('grid ', Grid.Top[0], Grid.Top[3], ' ', Grid.Bottom[3], ' [', Grid.Bottom[0], ']');
  Grid.Free;
end.
(* Output:
size 0 := 3
size 1 := 4
size 2 := 5
size 1 := 5
volume 75
color 255 128 64
grid ab ba []
*)
