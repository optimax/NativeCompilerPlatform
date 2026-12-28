program WindowsCommCtrlPointerFields;

{$APPTYPE CONSOLE}

{ Winapi.CommCtrl's pointer fields of the types Delphi's unit gives them (TO-DO-PAS "Compile VCL: Winapi.CommCtrl's
  Pointer Fields of the Types the VCL Names"): a list view's tile and item columns a PUINT, a month calendar's day states
  a PMonthDayState, each given its pointer type's variable and read back through it, the day states indexed as the
  unit's pointer arithmetic allows. The output is dcc64's, built with Delphi's units. }

uses
  Winapi.Windows, Winapi.CommCtrl;

var
  Columns: array[0..2] of UINT;
  States: array[0..2] of TMonthDayState;
  Tile: TLVTileInfo;
  Item: TLVItemW;
  Day: TNMDayState;
  Column: PUINT;
  State: PMonthDayState;
begin
  Columns[0] := 3;
  Columns[1] := 1;
  Columns[2] := 4;
  Column := @Columns[0];
  Tile.cColumns := Length(Columns);
  Tile.puColumns := Column;
  Item.cColumns := 2;
  Item.puColumns := Column;
  Inc(Column);
  Writeln('tile ', Tile.puColumns^, ' ', Item.puColumns = Tile.puColumns, ' ', Column^);
  States[0] := $1;
  States[1] := $80000001;
  States[2] := $7FFF;
  Day.cDayState := Length(States);
  Day.prgDayState := @States[0];
  State := Day.prgDayState;
  Writeln('days ', State^, ' ', State[1], ' ', Day.prgDayState[2]);
  Writeln('sizes ', SizeOf(Tile), ' ', SizeOf(Day), ' ', SizeOf(TMonthDayState));
end.

(* Output:
tile 3 TRUE 1
days 1 2147483649 32767
sizes 32 56 4
*)
