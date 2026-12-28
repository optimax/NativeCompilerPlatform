program ActiveXTypes;
{ Winapi.ActiveX's automation types that Delphi's Windows units name (TO-DO-PAS "Compile VCL: Microsoft's Windows Metadata
  and the Winapi Units Generated From It"): their sizes, a VARIANTARG's, a DECIMAL's and a SAFEARRAY's fields' offsets,
  and the fields a variant part overlays. dcc64 37.0 prints the same. }

{$APPTYPE CONSOLE}

uses
  System.Types, Winapi.Windows, Winapi.ActiveX;

var
  V: TVariantArg;
  D: TDecimal;
  S: TSafeArray;
  W: TBorderWidths;
  E: TOleEnum;
  B: TBStr;
  P: PBStr;

function Offset(Field, Base: Pointer): NativeInt;
begin
  Result := NativeInt(Field) - NativeInt(Base);
end;

begin
  WriteLn('sizes ', SizeOf(TVariantArg), ' ', SizeOf(TDecimal), ' ', SizeOf(TSafeArray), ' ', SizeOf(TSafeArrayBound), ' ',
    SizeOf(TClipFormat), ' ', SizeOf(TOleEnum), ' ', SizeOf(OLE_COLOR), ' ', SizeOf(SYSINT), ' ', SizeOf(SYSUINT), ' ',
    SizeOf(TBorderWidths), ' ', SizeOf(TOleBool), ' ', SizeOf(TOleDate), ' ', SizeOf(PBStr));
  WriteLn('variant ', Offset(@V.wReserved3, @V), ' ', Offset(@V.lVal, @V), ' ', Offset(@V.dblVal, @V), ' ', Offset(@V.byRef, @V), ' ',
    Offset(@V.pvRecord, @V), ' ', Offset(@V.pRecInfo, @V));
  WriteLn('decimal ', Offset(@D.scale, @D), ' ', Offset(@D.sign, @D), ' ', Offset(@D.Hi32, @D), ' ', Offset(@D.Lo32, @D), ' ',
    Offset(@D.Mid32, @D), ' ', Offset(@D.Lo64, @D), ' ', Offset(@D.signscale, @D));
  WriteLn('safearray ', Offset(@S.fFeatures, @S), ' ', Offset(@S.cbElements, @S), ' ', Offset(@S.cLocks, @S), ' ',
    Offset(@S.pvData, @S), ' ', Offset(@S.rgsabound, @S));
  FillChar(V, SizeOf(V), 0);
  V.vt := 3;
  V.lVal := -42;
  WriteLn('lVal ', V.vt, ' ', V.lVal, ' ', V.ulVal, ' ', V.intVal, ' ', V.bVal);
  V.dblVal := 1.5;
  WriteLn('dblVal ', V.dblVal:0:1, ' ', V.date:0:1, ' ', V.llVal);
  V.iVal := -1;
  WriteLn('vbool ', V.vbool, ' ', V.uiVal);
  FillChar(D, SizeOf(D), 0);
  D.scale := 2;
  D.sign := $80;
  D.Lo64 := 12345;
  WriteLn('decimal ', D.signscale, ' ', D.Lo32, ' ', D.Mid32);
  W := Rect(1, 2, 3, 4);
  E := 7;
  B := 'text';
  P := @B;
  WriteLn('others ', W.Left, ',', W.Top, ',', W.Right, ',', W.Bottom, ' ', E, ' ', P^);
end.

(* Output:
sizes 24 16 32 8 2 4 4 4 4 16 2 8 8
variant 6 8 8 8 8 16
decimal 2 3 4 8 12 8 2
safearray 2 4 8 16 24
lVal 3 -42 4294967254 -42 214
dblVal 1.5 1.5 4609434218613702656
vbool TRUE 65535
decimal 32770 12345 0
others 1,2,3,4 7 text
*)
