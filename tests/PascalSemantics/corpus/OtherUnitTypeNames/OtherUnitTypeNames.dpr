program OtherUnitTypeNames;

{ A type of another unit than System named in E2010 after that unit's name, as dcc64 37.0 names it (TO-DO-PAS "Native
  Pascal: Another Unit's Unnamed Type Named as dcc64"): one of no name of its own ('OtherUnitTypeNamesUnit.:3'), in a
  record or a class it declares ('OtherUnitTypeNamesUnit.:TB.:1'), an element type ('array of
  OtherUnitTypeNamesUnit.:5'), and a named one too ('OtherUnitTypeNamesUnit.TRec', 'System.Classes.TStringList',
  'System.Types.TPoint'), an alias's of one, where System's types and a generic type's instances ('TArray<Byte>',
  'TList<Integer>') keep their names. E2014 names them without the unit; a routine's path in E2014 names an overload's
  parameters' types as E2010 does. Written for these checks. }

{$APPTYPE CONSOLE}

uses System.Classes, System.SysUtils, System.Types, System.Generics.Collections, OtherUnitTypeNamesUnit,
  OtherUnitTypeNames.Second;

type
  TMyRec = TRec;
  TMyArr = array of TRec;

var
  I: Integer;
  S: string;
  O: TObject;
  Pt: TPoint;
  E: Exception;
  B: TBytes;
  D: TDateTime;
  SL: TStringList;
  AI: TArray<Integer>;
  AR: TArray<TRec>;
  LI: TList<Integer>;
  M: TMyRec;
  MA: TMyArr;
  G: TGUID;
  C: TClass;
  P: ^TRec;
  DI: array of Integer;

procedure Take(A: Integer);
begin
end;

procedure TakeRec(R: TRec);
begin
end;

function F: Integer;
begin
  Result := VRec;
  Exit(VEnum);
end;

procedure Ov(A: TRec; B: TList; C: TEnum; D: array of TRec); overload;
type
  T1 = record X: Integer; end;
var
  V1: T1;
begin
  V1;
end;

procedure Ov; overload;
begin
end;

begin
  I := VRec;
  I := VEnum;
  I := VSet;
  I := VPtr;
  I := VCls;
  I := VCR;
  I := VDyn;
  I := VSta;
  S := VSub;
  S := VDist;
  I := VSS;
  I := VIntf;
  I := VDA;
  VRec := I;
  VDyn := I;
  I := UE;
  I := UR;
  UE := I;
  I := UD;
  I := UD[0];
  I := UA;
  I := UA[0];
  I := UB.F;
  I := UB.G;
  I := UC.F;
  I := UBA;
  I := UBA[0];
  I := KE;
  I := uea;
  S := UE;
  I := DE;
  UE := DE;
  I := O;
  I := Pt;
  I := E;
  I := B;
  I := SL;
  I := AI;
  I := AR;
  I := LI;
  I := M;
  I := MA;
  I := G;
  I := C;
  I := P;
  I := D;
  Pt := I;
  Take(VRec);
  Take(VEnum);
  I := WRec;
  I := WOther;
  VSet := [1];
  VRec := WOther;
  case VEnum of
    1: ;
  end;
  case I of
    ea: ;
  end;
  TakeRec(I);
  TakeRec(WOther);
  DI := [VRec];
  VSet := [uea];
  VDyn := UD;
  VRec;
  VDyn;
  UE;
  UD;
  UB.F;
  DE;
end.
