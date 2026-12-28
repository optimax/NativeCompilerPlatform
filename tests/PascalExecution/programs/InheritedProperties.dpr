program InheritedProperties;
{ Writing and reading inherited properties: non-virtual accessors, virtual accessors (dispatched virtually as dcc64
  37.0 dispatches them), array properties, index specifiers, field-backed properties, class properties, inside a with
  statement over another object, and inside an anonymous method capturing Self. }
uses
  System.SysUtils;

type
  TGrand = class
  private
    FV: Integer;
    FVirt: Integer;
    FArr: array[0..3] of Integer;
    FField: Integer;
    FIndexed: Integer;
    class var FCV: Integer;
  protected
    function GetV: Integer;
    procedure SetV(Val: Integer);
    function GetVirt: Integer; virtual;
    procedure SetVirt(Val: Integer); virtual;
    function GetItem(I: Integer): Integer; virtual;
    procedure SetItem(I: Integer; Val: Integer); virtual;
    function GetIdx(Index: Integer): Integer; virtual;
    procedure SetIdx(Index: Integer; Val: Integer); virtual;
    class function GetCP: Integer; static;
    class procedure SetCP(Val: Integer); static;
  public
    property V: Integer read GetV write SetV;
    property Virt: Integer read GetVirt write SetVirt;
    property Items[I: Integer]: Integer read GetItem write SetItem;
    property Idx1: Integer index 1 read GetIdx write SetIdx;
    property FieldProp: Integer read FField write FField;
    class property CP: Integer read GetCP write SetCP;
  end;

  TMid = class(TGrand)
  protected
    function GetVirt: Integer; override;
    procedure SetVirt(Val: Integer); override;
    function GetItem(I: Integer): Integer; override;
    procedure SetItem(I: Integer; Val: Integer); override;
  end;

  TLeaf = class(TMid)
  private
    FV2: Integer;
    FField2: Integer;
    function GetV2: Integer;
    procedure SetV2(Val: Integer);
    function GetVirt2: Integer;
    procedure SetVirt2(Val: Integer);
    function GetItem2(I: Integer): Integer;
    procedure SetItem2(I: Integer; Val: Integer);
  protected
    function GetVirt: Integer; override;
    procedure SetVirt(Val: Integer); override;
    function GetItem(I: Integer): Integer; override;
    procedure SetItem(I: Integer; Val: Integer); override;
    function GetIdx(Index: Integer): Integer; override;
    procedure SetIdx(Index: Integer; Val: Integer); override;
  public
    property V: Integer read GetV2 write SetV2;
    property Virt: Integer read GetVirt2 write SetVirt2;
    property Items[I: Integer]: Integer read GetItem2 write SetItem2;
    property FieldProp: Integer read FField2 write FField2;
    procedure Run;
  end;

  TOther = class
  public
    V: Integer;
  end;

function TGrand.GetV: Integer;
begin
  WriteLn('Grand.GetV');
  Result := FV;
end;

procedure TGrand.SetV(Val: Integer);
begin
  WriteLn('Grand.SetV ', Val);
  FV := Val;
end;

function TGrand.GetVirt: Integer;
begin
  WriteLn('Grand.GetVirt');
  Result := FVirt;
end;

procedure TGrand.SetVirt(Val: Integer);
begin
  WriteLn('Grand.SetVirt ', Val);
  FVirt := Val;
end;

function TGrand.GetItem(I: Integer): Integer;
begin
  WriteLn('Grand.GetItem ', I);
  Result := FArr[I];
end;

procedure TGrand.SetItem(I: Integer; Val: Integer);
begin
  WriteLn('Grand.SetItem ', I, '=', Val);
  FArr[I] := Val;
end;

function TGrand.GetIdx(Index: Integer): Integer;
begin
  WriteLn('Grand.GetIdx ', Index);
  Result := FIndexed + Index;
end;

procedure TGrand.SetIdx(Index: Integer; Val: Integer);
begin
  WriteLn('Grand.SetIdx ', Index, '=', Val);
  FIndexed := Val;
end;

class function TGrand.GetCP: Integer;
begin
  WriteLn('Grand.GetCP');
  Result := FCV;
end;

class procedure TGrand.SetCP(Val: Integer);
begin
  WriteLn('Grand.SetCP ', Val);
  FCV := Val;
end;

function TMid.GetVirt: Integer;
begin
  WriteLn('Mid.GetVirt');
  Result := inherited GetVirt + 100;
end;

procedure TMid.SetVirt(Val: Integer);
begin
  WriteLn('Mid.SetVirt ', Val);
  inherited SetVirt(Val + 10);
end;

function TMid.GetItem(I: Integer): Integer;
begin
  WriteLn('Mid.GetItem ', I);
  Result := inherited GetItem(I) + 1000;
end;

procedure TMid.SetItem(I: Integer; Val: Integer);
begin
  WriteLn('Mid.SetItem ', I, '=', Val);
  inherited SetItem(I, Val + 1);
end;

function TLeaf.GetV2: Integer;
begin
  WriteLn('Leaf.GetV2');
  Result := FV2;
end;

procedure TLeaf.SetV2(Val: Integer);
begin
  WriteLn('Leaf.SetV2 ', Val);
  FV2 := Val;
end;

function TLeaf.GetVirt2: Integer;
begin
  WriteLn('Leaf.GetVirt2');
  Result := inherited Virt + 1;
end;

procedure TLeaf.SetVirt2(Val: Integer);
begin
  WriteLn('Leaf.SetVirt2 ', Val);
  inherited Virt := Val + 2;
end;

function TLeaf.GetItem2(I: Integer): Integer;
begin
  WriteLn('Leaf.GetItem2 ', I);
  Result := inherited Items[I] + 3;
end;

procedure TLeaf.SetItem2(I: Integer; Val: Integer);
begin
  WriteLn('Leaf.SetItem2 ', I, '=', Val);
  inherited Items[I] := Val + 4;
end;

function TLeaf.GetVirt: Integer;
begin
  WriteLn('Leaf.GetVirt');
  Result := inherited GetVirt;
end;

procedure TLeaf.SetVirt(Val: Integer);
begin
  WriteLn('Leaf.SetVirt ', Val);
  inherited SetVirt(Val);
end;

function TLeaf.GetItem(I: Integer): Integer;
begin
  WriteLn('Leaf.GetItem ', I);
  Result := inherited GetItem(I);
end;

procedure TLeaf.SetItem(I: Integer; Val: Integer);
begin
  WriteLn('Leaf.SetItem ', I, '=', Val);
  inherited SetItem(I, Val);
end;

function TLeaf.GetIdx(Index: Integer): Integer;
begin
  WriteLn('Leaf.GetIdx ', Index);
  Result := inherited GetIdx(Index);
end;

procedure TLeaf.SetIdx(Index: Integer; Val: Integer);
begin
  WriteLn('Leaf.SetIdx ', Index, '=', Val);
  inherited SetIdx(Index, Val);
end;

procedure TLeaf.Run;
var
  O: TOther;
  P: TProc;
begin
  V := 1;
  inherited V := 2;
  WriteLn('V=', V, ' inhV=', inherited V);

  Virt := 5;
  WriteLn('Virt=', Virt);

  Items[2] := 7;
  WriteLn('Items[2]=', Items[2]);

  inherited Idx1 := 30;
  WriteLn('inhIdx1=', inherited Idx1);

  FieldProp := 11;
  inherited FieldProp := 22;
  WriteLn('F=', FieldProp, ' inhF=', inherited FieldProp);

  inherited CP := 44;
  WriteLn('inhCP=', inherited CP);

  O := TOther.Create;
  try
    O.V := 99;
    with O do
    begin
      inherited V := 3;
      WriteLn('with O: V=', V, ' inhV=', inherited V);
    end;
  finally
    O.Free;
  end;

  P := procedure
  begin
    inherited V := 88;
    WriteLn('anon inhV=', inherited V);
  end;
  P();
end;

var
  L: TLeaf;
begin
  L := TLeaf.Create;
  try
    L.Run;
  finally
    L.Free;
  end;
end.

(* Output:
Leaf.SetV2 1
Grand.SetV 2
V=Leaf.GetV2
1 inhV=Grand.GetV
2
Leaf.SetVirt2 5
Leaf.SetVirt 7
Mid.SetVirt 7
Grand.SetVirt 17
Virt=Leaf.GetVirt2
Leaf.GetVirt
Mid.GetVirt
Grand.GetVirt
118
Leaf.SetItem2 2=7
Leaf.SetItem 2=11
Mid.SetItem 2=11
Grand.SetItem 2=12
Items[2]=Leaf.GetItem2 2
Leaf.GetItem 2
Mid.GetItem 2
Grand.GetItem 2
1015
Leaf.SetIdx 1=30
Grand.SetIdx 1=30
inhIdx1=Leaf.GetIdx 1
Grand.GetIdx 1
31
F=11 inhF=22
Grand.SetCP 44
inhCP=Grand.GetCP
44
Grand.SetV 3
with O: V=99 inhV=Grand.GetV
3
Grand.SetV 88
anon inhV=Grand.GetV
88
*)
