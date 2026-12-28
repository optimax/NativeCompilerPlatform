program VariantLayouts;
{ Records' variant parts laid out as dcc64 37.0 lays them out (TO-DO-PAS "Native Pascal: Variant Parts Aligned as dcc64
  Aligns Them"): a variant part starts at the next offset the greatest alignment of its variants' own fields allows, a
  nested variant part's fields not among them, each nested part aligned so where it starts; a tag field before it; a
  variant whose only part is a nested one; Win64's TMessage's shape (WLo where W is). Sizes and fields' offsets; dcc64
  prints the same. }
{$APPTYPE CONSOLE}
type
  R1 = record A: Cardinal; case Integer of 0: (X: Int64); 1: (Y: Word); end;
  R2 = record A: Word; case Integer of 0: (B: Byte; C: Int64); 1: (D: Byte); end;
  R3 = record A: Word; case Integer of 0: (B: Byte; S: Byte; H: Cardinal; case Integer of 0: (L: Cardinal; M: Cardinal); 1: (L64: UInt64)); 1: (SS: Word); end;
  R4 = record A: Byte; case Integer of 0: (B: Word; case Integer of 0: (C: Int64)); 1: (D: Byte); end;
  R5 = record A: Byte; case Integer of 0: (case Integer of 0: (X: Int64); 1: (Y: Byte)); 1: (Z: Byte); end;
  R6 = record A: Byte; case Integer of 0: (B: Byte; C: Cardinal); 1: (D: Word; E: Int64); end;
  R7 = record A: Byte; case Tag: Word of 0: (B: Byte; C: Int64); 1: (D: Byte); end;
  R8 = record A: Cardinal; case Integer of 0: (W: NativeUInt; L: NativeInt); 1: (WLo: Word; WHi: Word; F: Cardinal); end;
var
  V1: R1; V2: R2; V3: R3; V4: R4; V5: R5; V6: R6; V7: R7; V8: R8;
function O(F, B: Pointer): NativeInt; begin Result := NativeInt(F) - NativeInt(B); end;
begin
  WriteLn('R1 ', SizeOf(R1), ' X', O(@V1.X, @V1), ' Y', O(@V1.Y, @V1));
  WriteLn('R2 ', SizeOf(R2), ' B', O(@V2.B, @V2), ' C', O(@V2.C, @V2), ' D', O(@V2.D, @V2));
  WriteLn('R3 ', SizeOf(R3), ' B', O(@V3.B, @V3), ' H', O(@V3.H, @V3), ' L', O(@V3.L, @V3), ' L64', O(@V3.L64, @V3), ' SS', O(@V3.SS, @V3));
  WriteLn('R4 ', SizeOf(R4), ' B', O(@V4.B, @V4), ' C', O(@V4.C, @V4), ' D', O(@V4.D, @V4));
  WriteLn('R5 ', SizeOf(R5), ' X', O(@V5.X, @V5), ' Y', O(@V5.Y, @V5), ' Z', O(@V5.Z, @V5));
  WriteLn('R6 ', SizeOf(R6), ' B', O(@V6.B, @V6), ' C', O(@V6.C, @V6), ' D', O(@V6.D, @V6), ' E', O(@V6.E, @V6));
  WriteLn('R7 ', SizeOf(R7), ' Tag', O(@V7.Tag, @V7), ' B', O(@V7.B, @V7), ' C', O(@V7.C, @V7), ' D', O(@V7.D, @V7));
  WriteLn('R8 ', SizeOf(R8), ' W', O(@V8.W, @V8), ' WLo', O(@V8.WLo, @V8), ' F', O(@V8.F, @V8));
end.

(* Output:
R1 16 X8 Y8
R2 24 B8 C16 D8
R3 24 B4 H8 L16 L6416 SS4
R4 16 B2 C8 D2
R5 16 X8 Y8 Z1
R6 24 B8 C12 D8 E16
R7 24 Tag2 B8 C16 D8
R8 24 W8 WLo8 F12
*)
