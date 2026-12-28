program PublishedProperties;

{$APPTYPE CONSOLE}

{ A class's type information and its published properties (TO-DO-PAS "Native Pascal: TObject.ClassInfo and Published
  Properties' Type Information"): every class's ClassInfo, TypeInfo of a class the same; GetTypeData's class data (its
  class, its ancestor's information, its unit, its published properties with its ancestors'); GetPropList's properties
  with their types, index specifiers, defaults, NameIndex and accessors, all or of some kinds, sorted or not; a property
  an ancestor declares and a class redeclares (published from protected, given another default), at its ancestor's place;
  stored False, a stored method; each property read and written by its name (System.TypInfo's GetOrdProp, SetEnumProp,
  GetSetProp, SetStrProp, SetFloatProp, SetObjectProp, GetPropValue and the others), through a setter and an index
  specifier's getter; and the error of a property that is not there. }

uses
  System.SysUtils, System.Classes, System.TypInfo;

type
  TColorKind = (ckRed, ckGreen, ckBlue);
  TKinds = set of TColorKind;
  TPlain = class
  end;
  TPlainPublished = class
  published
    procedure Nothing;
  end;
  TBase = class(TPersistent)
  private
    FCount: Integer;
    FName: string;
    FOnChange: TNotifyEvent;
    FLevel: Integer;
    procedure SetCount(Value: Integer);
  protected
    property Level: Integer read FLevel write FLevel default 2;
  published
    property Count: Integer read FCount write SetCount default 5;
    property Name: string read FName write FName;
    property OnChange: TNotifyEvent read FOnChange write FOnChange;
  end;
  TDerived = class(TBase)
  private
    FKind: TColorKind;
    FKinds: TKinds;
    FRatio: Double;
    FFlag: Boolean;
    FChild: TBase;
    FLetter: Char;
    FBig: Int64;
    FSmall: ShortInt;
    FWord: Word;
    function GetTwice(Index: Integer): Integer;
  public
    property Hidden: Integer read FCount;
    procedure Changed(Sender: TObject);
  published
    property Kind: TColorKind read FKind write FKind default ckGreen;
    property Kinds: TKinds read FKinds write FKinds;
    property Ratio: Double read FRatio write FRatio;
    property Flag: Boolean read FFlag write FFlag stored False;
    property Child: TBase read FChild write FChild;
    property Letter: Char read FLetter write FLetter;
    property Big: Int64 read FBig write FBig;
    property Small: ShortInt read FSmall write FSmall;
    property AWord: Word read FWord write FWord nodefault;
    property Twice: Integer index 3 read GetTwice;
  end;
  TPromoted = class(TDerived)
  private
    FActive: Boolean;
    function ActiveStored: Boolean;
  published
    property Level;
    property Count default 8;
    property Active: Boolean read FActive write FActive stored ActiveStored;
  end;

procedure TPlainPublished.Nothing; begin end;
procedure TBase.SetCount(Value: Integer); begin WriteLn('SetCount ', Value); FCount := Value; end;
function TDerived.GetTwice(Index: Integer): Integer; begin Result := Index * 2 + FCount; end;
procedure TDerived.Changed(Sender: TObject); begin WriteLn('Changed'); end;
function TPromoted.ActiveStored: Boolean; begin Result := FActive; end;

procedure ListProperties(Info: Pointer);
var
  List: PPropList;
  N, I: Integer;
begin
  N := GetPropList(Info, List);
  WriteLn('GetPropList ', N);
  for I := 0 to N - 1 do
    WriteLn('  ', List^[I]^.Name, ' ', List^[I]^.PropType^^.Name, ' kind ', Ord(List^[I]^.PropType^^.Kind), ' index ', List^[I]^.Index,
      ' default ', List^[I]^.Default, ' nameindex ', List^[I]^.NameIndex, ' get ', List^[I]^.GetProc <> nil, ' set ', List^[I]^.SetProc <> nil);
  FreeMem(List);
end;

var
  D: TDerived;
  P: TPromoted;
  List: PPropList;
  N, I: Integer;
  Info: PPropInfo;
  Data: PTypeData;
begin
  WriteLn('TObject ', TObject.ClassInfo <> nil, ' TPlain ', TPlain.ClassInfo <> nil, ' TPlainPublished ', TPlainPublished.ClassInfo <> nil,
    ' TPersistent ', TPersistent.ClassInfo <> nil, ' TBase ', TBase.ClassInfo <> nil);
  WriteLn(PTypeInfo(TDerived.ClassInfo)^.Name, ' ', Ord(PTypeInfo(TDerived.ClassInfo)^.Kind), ' ', TypeInfo(TDerived) = TDerived.ClassInfo);
  Data := GetTypeData(TDerived.ClassInfo);
  WriteLn('PropCount ', Data^.PropCount, ' ClassType ', Data^.ClassType.ClassName, ' Parent ', Data^.ParentInfo^^.Name, ' Unit ', Data^.UnitName);
  WriteLn('Base PropCount ', GetTypeData(TBase.ClassInfo)^.PropCount, ' Persistent PropCount ', GetTypeData(TPersistent.ClassInfo)^.PropCount);
  ListProperties(TDerived.ClassInfo);
  N := GetPropList(TDerived.ClassInfo, [tkInteger, tkEnumeration], nil);
  WriteLn('ordinal count ', N);
  GetMem(List, N * SizeOf(PPropInfo));
  N := GetPropList(TDerived.ClassInfo, [tkInteger, tkEnumeration], List, True);
  for I := 0 to N - 1 do
    Write(List^[I]^.Name, ' ');
  WriteLn;
  FreeMem(List);
  N := GetPropList(TDerived.ClassInfo, [tkInteger, tkEnumeration], nil);
  GetMem(List, N * SizeOf(PPropInfo));
  N := GetPropList(TDerived.ClassInfo, [tkInteger, tkEnumeration], List, False);
  for I := 0 to N - 1 do
    Write(List^[I]^.Name, ' ');
  WriteLn;
  FreeMem(List);

  WriteLn('Promoted PropCount ', GetTypeData(TPromoted.ClassInfo)^.PropCount);
  ListProperties(TPromoted.ClassInfo);
  P := TPromoted.Create;
  WriteLn('stored Active ', IsStoredProp(P, 'Active'));
  P.FActive := True;
  WriteLn('stored Active ', IsStoredProp(P, 'Active'));
  SetOrdProp(P, 'Level', 4);
  WriteLn('Level ', GetOrdProp(P, 'Level'), ' Count ', GetOrdProp(P, 'Count'));
  P.Free;

  D := TDerived.Create;
  WriteLn('stored Flag ', IsStoredProp(D, 'Flag'), ' Count ', IsStoredProp(D, 'Count'));
  WriteLn('published Hidden ', IsPublishedProp(D, 'Hidden'), ' Count ', IsPublishedProp(D, 'Count'), ' Level ', IsPublishedProp(D, 'Level'),
    ' missing ', GetPropInfo(D, 'Missing') = nil);
  SetOrdProp(D, 'Count', 7);
  WriteLn('Count ', GetOrdProp(D, 'Count'), ' Twice ', GetOrdProp(D, 'Twice'));
  SetOrdProp(D, 'Kind', Ord(ckBlue));
  WriteLn('Kind ', GetOrdProp(D, 'Kind'), ' ', GetEnumProp(D, 'Kind'));
  SetEnumProp(D, 'Kind', 'ckRed');
  WriteLn('Kind ', Ord(D.Kind));
  SetOrdProp(D, 'Kinds', 5);
  WriteLn('Kinds ', GetOrdProp(D, 'Kinds'), ' ', GetSetProp(D, 'Kinds'), ' ', GetSetProp(D, 'Kinds', True));
  SetSetProp(D, 'Kinds', '[ckGreen]');
  WriteLn('Kinds ', GetOrdProp(D, 'Kinds'));
  SetOrdProp(D, 'Flag', 1);
  WriteLn('Flag ', GetOrdProp(D, 'Flag'), ' ', D.Flag);
  SetOrdProp(D, 'Letter', Ord('Q'));
  WriteLn('Letter ', GetOrdProp(D, 'Letter'), ' ', D.Letter);
  SetOrdProp(D, 'Small', -3);
  WriteLn('Small ', GetOrdProp(D, 'Small'));
  SetOrdProp(D, 'AWord', 65535);
  WriteLn('AWord ', GetOrdProp(D, 'AWord'));
  SetInt64Prop(D, 'Big', 1234567890123);
  WriteLn('Big ', GetInt64Prop(D, 'Big'));
  SetStrProp(D, 'Name', 'Hello');
  WriteLn('Name ', GetStrProp(D, 'Name'), ' ', D.Name);
  SetFloatProp(D, 'Ratio', 2.5);
  WriteLn('Ratio ', GetFloatProp(D, 'Ratio'):0:2);
  SetObjectProp(D, 'Child', D);
  WriteLn('Child ', GetObjectProp(D, 'Child') = D);
  WriteLn('PropType ', Ord(PropType(D, 'Kind')), ' ', PropIsType(D, 'Kind', tkEnumeration), ' ', PropIsType(D, 'Kind', tkInteger));
  WriteLn('Value ', GetPropValue(D, 'Count'), ' ', GetPropValue(D, 'Name'), ' ', GetPropValue(D, 'Kind'), ' ', GetPropValue(D, 'Kind', False));
  SetPropValue(D, 'Count', 9);
  SetPropValue(D, 'Name', 'World');
  SetPropValue(D, 'Kind', 'ckGreen');
  WriteLn(D.Count, ' ', D.Name, ' ', Ord(D.Kind));
  Info := GetPropInfo(TDerived, 'Ratio');
  WriteLn('class lookup ', Info^.Name, ' ', GetPropInfo(PTypeInfo(TDerived.ClassInfo), 'name')^.Name);
  try
    GetStrProp(D, 'Missing');
  except
    on E: Exception do WriteLn(E.ClassName, ': ', E.Message);
  end;
  D.Free;
end.

(* Output:
TObject TRUE TPlain TRUE TPlainPublished TRUE TPersistent TRUE TBase TRUE
TDerived 7 TRUE
PropCount 13 ClassType TDerived Parent TBase Unit PublishedProperties
Base PropCount 3 Persistent PropCount 0
GetPropList 13
  Count Integer kind 1 index -2147483648 default 5 nameindex 0 get TRUE set TRUE
  Name string kind 18 index -2147483648 default 0 nameindex 1 get TRUE set TRUE
  OnChange TNotifyEvent kind 8 index -2147483648 default -2147483648 nameindex 2 get TRUE set TRUE
  Kind TColorKind kind 3 index -2147483648 default 1 nameindex 3 get TRUE set TRUE
  Kinds TKinds kind 6 index -2147483648 default -2147483648 nameindex 4 get TRUE set TRUE
  Ratio Double kind 4 index -2147483648 default 0 nameindex 5 get TRUE set TRUE
  Flag Boolean kind 3 index -2147483648 default -2147483648 nameindex 6 get TRUE set TRUE
  Child TBase kind 7 index -2147483648 default -2147483648 nameindex 7 get TRUE set TRUE
  Letter Char kind 9 index -2147483648 default -2147483648 nameindex 8 get TRUE set TRUE
  Big Int64 kind 16 index -2147483648 default -2147483648 nameindex 9 get TRUE set TRUE
  Small ShortInt kind 1 index -2147483648 default -2147483648 nameindex 10 get TRUE set TRUE
  AWord Word kind 1 index -2147483648 default -2147483648 nameindex 11 get TRUE set TRUE
  Twice Integer kind 1 index 3 default -2147483648 nameindex 12 get TRUE set FALSE
ordinal count 6
AWord Count Flag Kind Small Twice 
Count Kind Flag Small AWord Twice 
Promoted PropCount 15
GetPropList 15
  Count Integer kind 1 index -2147483648 default 8 nameindex 0 get TRUE set TRUE
  Name string kind 18 index -2147483648 default 0 nameindex 1 get TRUE set TRUE
  OnChange TNotifyEvent kind 8 index -2147483648 default -2147483648 nameindex 2 get TRUE set TRUE
  Kind TColorKind kind 3 index -2147483648 default 1 nameindex 3 get TRUE set TRUE
  Kinds TKinds kind 6 index -2147483648 default -2147483648 nameindex 4 get TRUE set TRUE
  Ratio Double kind 4 index -2147483648 default 0 nameindex 5 get TRUE set TRUE
  Flag Boolean kind 3 index -2147483648 default -2147483648 nameindex 6 get TRUE set TRUE
  Child TBase kind 7 index -2147483648 default -2147483648 nameindex 7 get TRUE set TRUE
  Letter Char kind 9 index -2147483648 default -2147483648 nameindex 8 get TRUE set TRUE
  Big Int64 kind 16 index -2147483648 default -2147483648 nameindex 9 get TRUE set TRUE
  Small ShortInt kind 1 index -2147483648 default -2147483648 nameindex 10 get TRUE set TRUE
  AWord Word kind 1 index -2147483648 default -2147483648 nameindex 11 get TRUE set TRUE
  Twice Integer kind 1 index 3 default -2147483648 nameindex 12 get TRUE set FALSE
  Level Integer kind 1 index -2147483648 default 2 nameindex 13 get TRUE set TRUE
  Active Boolean kind 3 index -2147483648 default -2147483648 nameindex 14 get TRUE set TRUE
stored Active FALSE
stored Active TRUE
Level 4 Count 0
stored Flag FALSE Count TRUE
published Hidden FALSE Count TRUE Level FALSE missing TRUE
SetCount 7
Count 7 Twice 13
Kind 2 ckBlue
Kind 0
Kinds 5 ckRed,ckBlue [ckRed,ckBlue]
Kinds 2
Flag 1 TRUE
Letter 81 Q
Small -3
AWord 65535
Big 1234567890123
Name Hello Hello
Ratio 2.50
Child TRUE
PropType 3 TRUE FALSE
Value 7 Hello ckRed 0
SetCount 9
9 World 1
class lookup Ratio Name
EPropertyError: Property Missing does not exist
*)
