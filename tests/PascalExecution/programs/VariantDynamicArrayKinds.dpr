program VariantDynamicArrayKinds;

{ A variant cast to a dynamic array, and given to one without a typecast, of each element kind, as dcc64 37.0 converts
  it (TO-DO-PAS "Native Pascal: A Variant Cast to a Dynamic Array of Short Strings, Records, Objects, Pointers or
  Sets"): of short strings, records, old-style objects, objects, pointers, sets, procedural types, method pointers,
  static arrays, class references, Comps and subranges EVariantTypeCastError, after EVariantInvalidArgError for a
  variant that is no array, of no elements too; of Currencies, Extendeds and IInterfaces each element converted, an
  IInterface from a varUnknown or a varVariant holding one, EVariantTypeCastError for a number. dcc64 37.0 prints
  the same. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils, System.Variants;

type
  TRec = record A: Integer; end;
  TOld = object A: Integer; end;
  TEnum = (eA, eB, eC);
  TSetB = set of Byte;
  TSetE = set of TEnum;
  TProc0 = procedure;
  TMeth = procedure of object;
  TStat = array[0..1] of Integer;
  TDigit = 0..9;
  TLower = 'a'..'z';
  TEnumSub = eA..eB;
  TDynShort = array of ShortString;
  TDynStr10 = array of string[10];
  TDynRec = array of TRec;
  TDynObj = array of TObject;
  TDynOldObj = array of TOld;
  TDynPtr = array of Pointer;
  TDynPInt = array of PInteger;
  TDynPCh = array of PChar;
  TDynSetB = array of TSetB;
  TDynSetE = array of TSetE;
  TDynProc = array of TProc0;
  TDynMeth = array of TMeth;
  TDynStat = array of TStat;
  TDynClassRef = array of TClass;
  TDynComp = array of Comp;
  TDynIntSub = array of TDigit;
  TDynCharSub = array of TLower;
  TDynEnumSub = array of TEnumSub;
  TDynCur = array of Currency;
  TDynExt = array of Extended;
  TDynIntf = array of IInterface;

var
  V: Variant;
  I: IInterface;

procedure Report(const What: string; E: Exception);
begin
  WriteLn(What, ': ', E.ClassName, ' ', E.Message);
end;

procedure TryShort(const Values: string);
var
  D: TDynShort;
begin
  try
    D := TDynShort(V);
    Write('Short cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('Short cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Short of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('Short of ' + Values, E);
  end;
end;

procedure TryStr10(const Values: string);
var
  D: TDynStr10;
begin
  try
    D := TDynStr10(V);
    Write('Str10 cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('Str10 cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Str10 of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('Str10 of ' + Values, E);
  end;
end;

procedure TryRec(const Values: string);
var
  D: TDynRec;
begin
  try
    D := TDynRec(V);
    Write('Rec cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0].A);
    WriteLn;
  except
    on E: Exception do Report('Rec cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Rec of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0].A);
    WriteLn;
  except
    on E: Exception do Report('Rec of ' + Values, E);
  end;
end;

procedure TryObj(const Values: string);
var
  D: TDynObj;
begin
  try
    D := TDynObj(V);
    Write('Obj cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('Obj cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Obj of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('Obj of ' + Values, E);
  end;
end;

procedure TryOldObj(const Values: string);
var
  D: TDynOldObj;
begin
  try
    D := TDynOldObj(V);
    Write('OldObj cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0].A);
    WriteLn;
  except
    on E: Exception do Report('OldObj cast of ' + Values, E);
  end;
  try
    D := V;
    Write('OldObj of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0].A);
    WriteLn;
  except
    on E: Exception do Report('OldObj of ' + Values, E);
  end;
end;

procedure TryPtr(const Values: string);
var
  D: TDynPtr;
begin
  try
    D := TDynPtr(V);
    Write('Ptr cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('Ptr cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Ptr of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('Ptr of ' + Values, E);
  end;
end;

procedure TryPInt(const Values: string);
var
  D: TDynPInt;
begin
  try
    D := TDynPInt(V);
    Write('PInt cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('PInt cast of ' + Values, E);
  end;
  try
    D := V;
    Write('PInt of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('PInt of ' + Values, E);
  end;
end;

procedure TryPCh(const Values: string);
var
  D: TDynPCh;
begin
  try
    D := TDynPCh(V);
    Write('PCh cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('PCh cast of ' + Values, E);
  end;
  try
    D := V;
    Write('PCh of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('PCh of ' + Values, E);
  end;
end;

procedure TrySetB(const Values: string);
var
  D: TDynSetB;
begin
  try
    D := TDynSetB(V);
    Write('SetB cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(3 in D[0]));
    WriteLn;
  except
    on E: Exception do Report('SetB cast of ' + Values, E);
  end;
  try
    D := V;
    Write('SetB of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(3 in D[0]));
    WriteLn;
  except
    on E: Exception do Report('SetB of ' + Values, E);
  end;
end;

procedure TrySetE(const Values: string);
var
  D: TDynSetE;
begin
  try
    D := TDynSetE(V);
    Write('SetE cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(eB in D[0]));
    WriteLn;
  except
    on E: Exception do Report('SetE cast of ' + Values, E);
  end;
  try
    D := V;
    Write('SetE of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(eB in D[0]));
    WriteLn;
  except
    on E: Exception do Report('SetE of ' + Values, E);
  end;
end;

procedure TryProc(const Values: string);
var
  D: TDynProc;
begin
  try
    D := TDynProc(V);
    Write('Proc cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(Assigned(D[0])));
    WriteLn;
  except
    on E: Exception do Report('Proc cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Proc of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(Assigned(D[0])));
    WriteLn;
  except
    on E: Exception do Report('Proc of ' + Values, E);
  end;
end;

procedure TryMeth(const Values: string);
var
  D: TDynMeth;
begin
  try
    D := TDynMeth(V);
    Write('Meth cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(Assigned(D[0])));
    WriteLn;
  except
    on E: Exception do Report('Meth cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Meth of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(Assigned(D[0])));
    WriteLn;
  except
    on E: Exception do Report('Meth of ' + Values, E);
  end;
end;

procedure TryStat(const Values: string);
var
  D: TDynStat;
begin
  try
    D := TDynStat(V);
    Write('Stat cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0][0]);
    WriteLn;
  except
    on E: Exception do Report('Stat cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Stat of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0][0]);
    WriteLn;
  except
    on E: Exception do Report('Stat of ' + Values, E);
  end;
end;

procedure TryClassRef(const Values: string);
var
  D: TDynClassRef;
begin
  try
    D := TDynClassRef(V);
    Write('ClassRef cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('ClassRef cast of ' + Values, E);
  end;
  try
    D := V;
    Write('ClassRef of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('ClassRef of ' + Values, E);
  end;
end;

procedure TryComp(const Values: string);
var
  D: TDynComp;
begin
  try
    D := TDynComp(V);
    Write('Comp cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]:0:0);
    WriteLn;
  except
    on E: Exception do Report('Comp cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Comp of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]:0:0);
    WriteLn;
  except
    on E: Exception do Report('Comp of ' + Values, E);
  end;
end;

procedure TryIntSub(const Values: string);
var
  D: TDynIntSub;
begin
  try
    D := TDynIntSub(V);
    Write('IntSub cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('IntSub cast of ' + Values, E);
  end;
  try
    D := V;
    Write('IntSub of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('IntSub of ' + Values, E);
  end;
end;

procedure TryCharSub(const Values: string);
var
  D: TDynCharSub;
begin
  try
    D := TDynCharSub(V);
    Write('CharSub cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('CharSub cast of ' + Values, E);
  end;
  try
    D := V;
    Write('CharSub of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]);
    WriteLn;
  except
    on E: Exception do Report('CharSub of ' + Values, E);
  end;
end;

procedure TryEnumSub(const Values: string);
var
  D: TDynEnumSub;
begin
  try
    D := TDynEnumSub(V);
    Write('EnumSub cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Ord(D[0]));
    WriteLn;
  except
    on E: Exception do Report('EnumSub cast of ' + Values, E);
  end;
  try
    D := V;
    Write('EnumSub of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Ord(D[0]));
    WriteLn;
  except
    on E: Exception do Report('EnumSub of ' + Values, E);
  end;
end;

procedure TryCur(const Values: string);
var
  D: TDynCur;
begin
  try
    D := TDynCur(V);
    Write('Cur cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]:0:2);
    WriteLn;
  except
    on E: Exception do Report('Cur cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Cur of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]:0:2);
    WriteLn;
  except
    on E: Exception do Report('Cur of ' + Values, E);
  end;
end;

procedure TryExt(const Values: string);
var
  D: TDynExt;
begin
  try
    D := TDynExt(V);
    Write('Ext cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]:0:2);
    WriteLn;
  except
    on E: Exception do Report('Ext cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Ext of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', D[0]:0:2);
    WriteLn;
  except
    on E: Exception do Report('Ext of ' + Values, E);
  end;
end;

procedure TryIntf(const Values: string);
var
  D: TDynIntf;
begin
  try
    D := TDynIntf(V);
    Write('Intf cast of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('Intf cast of ' + Values, E);
  end;
  try
    D := V;
    Write('Intf of ', Values, ': ', Length(D));
    if Length(D) > 0 then Write(' ', Integer(D[0] = nil));
    WriteLn;
  except
    on E: Exception do Report('Intf of ' + Values, E);
  end;
end;

procedure TryAll(const Values: string);
begin
  TryShort(Values);
  TryStr10(Values);
  TryRec(Values);
  TryObj(Values);
  TryOldObj(Values);
  TryPtr(Values);
  TryPInt(Values);
  TryPCh(Values);
  TrySetB(Values);
  TrySetE(Values);
  TryProc(Values);
  TryMeth(Values);
  TryStat(Values);
  TryClassRef(Values);
  TryComp(Values);
  TryIntSub(Values);
  TryCharSub(Values);
  TryEnumSub(Values);
  TryCur(Values);
  TryExt(Values);
  TryIntf(Values);
end;

begin
  V := VarArrayOf([2, 3]);
  TryAll('numbers');
  V := VarArrayCreate([0, -1], varVariant);
  TryAll('none');
  V := 5;
  TryShort('5');
  TryRec('5');
  TryIntSub('5');
  V := Null;
  TrySetB('null');
  I := TInterfacedObject.Create;
  V := VarArrayCreate([0, 1], varVariant);
  V[0] := I;
  V[1] := I;
  TryIntf('interfaces');
  V := VarArrayCreate([0, 1], varUnknown);
  V[1] := I;
  TryIntf('varUnknown');
  V := Unassigned;
  I := nil;
  WriteLn('end');
end.

(* Output:
Short cast of numbers: EVariantTypeCastError Invalid variant type conversion
Short of numbers: EVariantTypeCastError Invalid variant type conversion
Str10 cast of numbers: EVariantTypeCastError Invalid variant type conversion
Str10 of numbers: EVariantTypeCastError Invalid variant type conversion
Rec cast of numbers: EVariantTypeCastError Invalid variant type conversion
Rec of numbers: EVariantTypeCastError Invalid variant type conversion
Obj cast of numbers: EVariantTypeCastError Invalid variant type conversion
Obj of numbers: EVariantTypeCastError Invalid variant type conversion
OldObj cast of numbers: EVariantTypeCastError Invalid variant type conversion
OldObj of numbers: EVariantTypeCastError Invalid variant type conversion
Ptr cast of numbers: EVariantTypeCastError Invalid variant type conversion
Ptr of numbers: EVariantTypeCastError Invalid variant type conversion
PInt cast of numbers: EVariantTypeCastError Invalid variant type conversion
PInt of numbers: EVariantTypeCastError Invalid variant type conversion
PCh cast of numbers: EVariantTypeCastError Invalid variant type conversion
PCh of numbers: EVariantTypeCastError Invalid variant type conversion
SetB cast of numbers: EVariantTypeCastError Invalid variant type conversion
SetB of numbers: EVariantTypeCastError Invalid variant type conversion
SetE cast of numbers: EVariantTypeCastError Invalid variant type conversion
SetE of numbers: EVariantTypeCastError Invalid variant type conversion
Proc cast of numbers: EVariantTypeCastError Invalid variant type conversion
Proc of numbers: EVariantTypeCastError Invalid variant type conversion
Meth cast of numbers: EVariantTypeCastError Invalid variant type conversion
Meth of numbers: EVariantTypeCastError Invalid variant type conversion
Stat cast of numbers: EVariantTypeCastError Invalid variant type conversion
Stat of numbers: EVariantTypeCastError Invalid variant type conversion
ClassRef cast of numbers: EVariantTypeCastError Invalid variant type conversion
ClassRef of numbers: EVariantTypeCastError Invalid variant type conversion
Comp cast of numbers: EVariantTypeCastError Invalid variant type conversion
Comp of numbers: EVariantTypeCastError Invalid variant type conversion
IntSub cast of numbers: EVariantTypeCastError Invalid variant type conversion
IntSub of numbers: EVariantTypeCastError Invalid variant type conversion
CharSub cast of numbers: EVariantTypeCastError Invalid variant type conversion
CharSub of numbers: EVariantTypeCastError Invalid variant type conversion
EnumSub cast of numbers: EVariantTypeCastError Invalid variant type conversion
EnumSub of numbers: EVariantTypeCastError Invalid variant type conversion
Cur cast of numbers: 2 2.00
Cur of numbers: 2 2.00
Ext cast of numbers: 2 2.00
Ext of numbers: 2 2.00
Intf cast of numbers: EVariantTypeCastError Could not convert variant of type (Byte) into type (Unknown)
Intf of numbers: EVariantTypeCastError Could not convert variant of type (Byte) into type (Unknown)
Short cast of none: EVariantTypeCastError Invalid variant type conversion
Short of none: EVariantTypeCastError Invalid variant type conversion
Str10 cast of none: EVariantTypeCastError Invalid variant type conversion
Str10 of none: EVariantTypeCastError Invalid variant type conversion
Rec cast of none: EVariantTypeCastError Invalid variant type conversion
Rec of none: EVariantTypeCastError Invalid variant type conversion
Obj cast of none: EVariantTypeCastError Invalid variant type conversion
Obj of none: EVariantTypeCastError Invalid variant type conversion
OldObj cast of none: EVariantTypeCastError Invalid variant type conversion
OldObj of none: EVariantTypeCastError Invalid variant type conversion
Ptr cast of none: EVariantTypeCastError Invalid variant type conversion
Ptr of none: EVariantTypeCastError Invalid variant type conversion
PInt cast of none: EVariantTypeCastError Invalid variant type conversion
PInt of none: EVariantTypeCastError Invalid variant type conversion
PCh cast of none: EVariantTypeCastError Invalid variant type conversion
PCh of none: EVariantTypeCastError Invalid variant type conversion
SetB cast of none: EVariantTypeCastError Invalid variant type conversion
SetB of none: EVariantTypeCastError Invalid variant type conversion
SetE cast of none: EVariantTypeCastError Invalid variant type conversion
SetE of none: EVariantTypeCastError Invalid variant type conversion
Proc cast of none: EVariantTypeCastError Invalid variant type conversion
Proc of none: EVariantTypeCastError Invalid variant type conversion
Meth cast of none: EVariantTypeCastError Invalid variant type conversion
Meth of none: EVariantTypeCastError Invalid variant type conversion
Stat cast of none: EVariantTypeCastError Invalid variant type conversion
Stat of none: EVariantTypeCastError Invalid variant type conversion
ClassRef cast of none: EVariantTypeCastError Invalid variant type conversion
ClassRef of none: EVariantTypeCastError Invalid variant type conversion
Comp cast of none: EVariantTypeCastError Invalid variant type conversion
Comp of none: EVariantTypeCastError Invalid variant type conversion
IntSub cast of none: EVariantTypeCastError Invalid variant type conversion
IntSub of none: EVariantTypeCastError Invalid variant type conversion
CharSub cast of none: EVariantTypeCastError Invalid variant type conversion
CharSub of none: EVariantTypeCastError Invalid variant type conversion
EnumSub cast of none: EVariantTypeCastError Invalid variant type conversion
EnumSub of none: EVariantTypeCastError Invalid variant type conversion
Cur cast of none: 0
Cur of none: 0
Ext cast of none: 0
Ext of none: 0
Intf cast of none: 0
Intf of none: 0
Short cast of 5: EVariantInvalidArgError Invalid argument
Short of 5: EVariantInvalidArgError Invalid argument
Rec cast of 5: EVariantInvalidArgError Invalid argument
Rec of 5: EVariantInvalidArgError Invalid argument
IntSub cast of 5: EVariantInvalidArgError Invalid argument
IntSub of 5: EVariantInvalidArgError Invalid argument
SetB cast of null: EVariantInvalidArgError Invalid argument
SetB of null: EVariantInvalidArgError Invalid argument
Intf cast of interfaces: 2 0
Intf of interfaces: 2 0
Intf cast of varUnknown: 2 1
Intf of varUnknown: 2 1
end
*)
