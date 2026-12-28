program VariantPartLayout;
{ Records' variant parts laid out as dcc64 37.0 lays them out (TO-DO-PAS "Native Pascal: A Variant Part Laid Out as
  Delphi's"), shapes of its probes: the variants start at the next offset that the greatest alignment of their own
  fields allows, after fields ending at any offset and a tag of any size, whatever the variants' first fields are
  (Delphi's TParaFormat2's shape too); a nested variant part is laid out by the same rule where its variant's fields
  end, and neither its fields nor a tag count in the record's alignment, so that a record may be 17 bytes with an Int64
  at 8; packed records and the $A switches cap the alignments. Each record's size, its alignment (its offset in a record
  after a Byte) and its fields' offsets; dcc64 prints the same. }
{$APPTYPE CONSOLE}
type
  TAt<T> = record C: Byte; R: T; end;
  TRec2 = record A: Word; B: Byte; end;
  TRec8 = record A: Int64; B: Byte; end;
  TA4 = record X: Byte; end align 4;
  // Delphi's TParaFormat2's shape: the variants start at 12, where their Integer may; nested, the Integer counts there not.
  P1 = record cbSize: Cardinal; dwMask: Cardinal; wNumbering: Word; case Integer of 0: (wReserved: Word); 1: (wEffects: Word; dxStartIndent: Integer); end;
  P2 = record cbSize: Cardinal; dwMask: Cardinal; wNumbering: Word; case Integer of 0: (wReserved: Word); 1: (wEffects: Word; case Integer of 0: (dxStartIndent: Integer)); end;
  // After fields ending at 1, 5 and 9, and after typed fields ending at 14.
  B1 = record P: array[0..0] of Byte; case Integer of 0: (W: Word); 1: (X: Word; I: Integer); end;
  B5 = record P: array[0..4] of Byte; case Integer of 0: (W: Word); 1: (X: Word; I: Integer); end;
  B9 = record P: array[0..8] of Byte; case Integer of 0: (B: Byte; Q: Int64); end;
  B14 = record Q: Int64; C: Cardinal; W: Word; case Integer of 0: (B: Byte); 1: (X: Byte; Y: Byte; I: Integer); end;
  // The variants' first fields: a record, an array, a Double, a ShortString, of different alignments, none.
  F1 = record A: Byte; case Integer of 0: (R: TRec2; B: Byte); 1: (C: Byte; Q: TRec8); end;
  F2 = record A: Word; case Integer of 0: (Arr: array[0..2] of Word); 1: (I: Integer); end;
  F3 = record A: Byte; case Integer of 0: (D: Double); 1: (S: ShortString); end;
  F4 = record A: Word; case Integer of 0: (B: Byte); 1: (W: Word); 2: (I: Integer); 3: (Q: Int64); end;
  F5 = record A: Byte; case Integer of 0: (); 1: (Q: Int64); end;
  // Tags: where their alignment allows, not counted in the record's.
  T1 = record A: Byte; case Tag: Int64 of 0: (B: Byte); end;
  T2 = record A: Byte; case Tag: Word of 0: (B: Byte); end;
  T3 = record case Tag: Int64 of 0: (W: Word); 1: (X: Word; I: Integer); end;
  // Nested variant parts: laid out by the same rule where their variant's fields end, counted in no alignment.
  N1 = record A: Byte; case Integer of 0: (B: Byte; case Integer of 0: (C: Int64; D: Byte)); end;
  N2 = record A: Word; case Integer of 0: (B: Word; case Integer of 0: (C: Int64; D: Byte)); 1: (E: Byte); end;
  N3 = record A: Cardinal; case Integer of 0: (B: Byte; case Integer of 0: (C: Int64; D: Byte)); end;
  N4 = record A: Byte; case Integer of 0: (case Integer of 0: (C: Integer; D: Byte)); 1: (E: Byte); end;
  N5 = record A: Byte; case Integer of 0: (B: Byte; case Integer of 0: (C: Byte; case Integer of 0: (D: Int64; F: Byte))); end;
  N6 = record A: Byte; case Integer of 0: (B: Byte; case Tag: Int64 of 0: (C: Byte)); end;
  N7 = record A: Byte; case Integer of 0: (B: Byte; case Integer of 0: (C: TA4)); end;
  N8 = record A: Word; case Integer of 0: (B: Byte; S: Byte; H: Cardinal; case Integer of 0: (L: Cardinal); 1: (Big: UInt64)); 1: (SS: Word); end;
  NA = array[0..1] of N1;
  // Packed records and the $A switches.
  K1 = packed record A: Cardinal; W: Word; case Integer of 0: (B: Byte; Q: Int64); 1: (X: Word); end;
{$A2}
  K2 = record A: Byte; case Integer of 0: (B: Byte; case Integer of 0: (C: Int64)); 1: (D: Byte); end;
  K3 = record A: Byte; case Integer of 0: (B: Byte; Q: Int64); 1: (W: Word); end;
{$A4}
  K4 = record A: Byte; case Integer of 0: (B: Byte; case Integer of 0: (C: TRec8)); 1: (D: TRec2); end;
  K5 = record A: Cardinal; W: Word; case Integer of 0: (B: Byte; Q: Int64); 1: (X: Word); end;
{$A-}
  K6 = record A: Cardinal; W: Word; case Integer of 0: (B: Byte; Q: Int64); 1: (X: Word); end;
{$A8}
var
  VP1: P1; VP2: P2; VB1: B1; VB5: B5; VB9: B9; VB14: B14; VF1: F1; VF2: F2; VF3: F3; VF4: F4; VF5: F5;
  VT1: T1; VT2: T2; VT3: T3; VN1: N1; VN2: N2; VN3: N3; VN4: N4; VN5: N5; VN6: N6; VN7: N7; VN8: N8;
  VK1: K1; VK2: K2; VK3: K3; VK4: K4; VK5: K5; VK6: K6;
function O(F, B: Pointer): NativeInt; begin Result := NativeInt(F) - NativeInt(B); end;
begin
  WriteLn('P1 ', SizeOf(P1), ' a', SizeOf(TAt<P1>) - SizeOf(P1), ' wReserved', O(@VP1.wReserved, @VP1), ' dxStartIndent', O(@VP1.dxStartIndent, @VP1));
  WriteLn('P2 ', SizeOf(P2), ' a', SizeOf(TAt<P2>) - SizeOf(P2), ' wReserved', O(@VP2.wReserved, @VP2), ' dxStartIndent', O(@VP2.dxStartIndent, @VP2));
  WriteLn('B1 ', SizeOf(B1), ' a', SizeOf(TAt<B1>) - SizeOf(B1), ' W', O(@VB1.W, @VB1), ' I', O(@VB1.I, @VB1));
  WriteLn('B5 ', SizeOf(B5), ' a', SizeOf(TAt<B5>) - SizeOf(B5), ' W', O(@VB5.W, @VB5), ' I', O(@VB5.I, @VB5));
  WriteLn('B9 ', SizeOf(B9), ' a', SizeOf(TAt<B9>) - SizeOf(B9), ' B', O(@VB9.B, @VB9), ' Q', O(@VB9.Q, @VB9));
  WriteLn('B14 ', SizeOf(B14), ' a', SizeOf(TAt<B14>) - SizeOf(B14), ' B', O(@VB14.B, @VB14), ' Y', O(@VB14.Y, @VB14), ' I', O(@VB14.I, @VB14));
  WriteLn('F1 ', SizeOf(F1), ' a', SizeOf(TAt<F1>) - SizeOf(F1), ' R', O(@VF1.R, @VF1), ' B', O(@VF1.B, @VF1), ' C', O(@VF1.C, @VF1), ' Q', O(@VF1.Q, @VF1));
  WriteLn('F2 ', SizeOf(F2), ' a', SizeOf(TAt<F2>) - SizeOf(F2), ' Arr', O(@VF2.Arr, @VF2), ' I', O(@VF2.I, @VF2));
  WriteLn('F3 ', SizeOf(F3), ' a', SizeOf(TAt<F3>) - SizeOf(F3), ' D', O(@VF3.D, @VF3), ' S', O(@VF3.S, @VF3));
  WriteLn('F4 ', SizeOf(F4), ' a', SizeOf(TAt<F4>) - SizeOf(F4), ' B', O(@VF4.B, @VF4), ' W', O(@VF4.W, @VF4), ' I', O(@VF4.I, @VF4), ' Q', O(@VF4.Q, @VF4));
  WriteLn('F5 ', SizeOf(F5), ' a', SizeOf(TAt<F5>) - SizeOf(F5), ' Q', O(@VF5.Q, @VF5));
  WriteLn('T1 ', SizeOf(T1), ' a', SizeOf(TAt<T1>) - SizeOf(T1), ' Tag', O(@VT1.Tag, @VT1), ' B', O(@VT1.B, @VT1));
  WriteLn('T2 ', SizeOf(T2), ' a', SizeOf(TAt<T2>) - SizeOf(T2), ' Tag', O(@VT2.Tag, @VT2), ' B', O(@VT2.B, @VT2));
  WriteLn('T3 ', SizeOf(T3), ' a', SizeOf(TAt<T3>) - SizeOf(T3), ' W', O(@VT3.W, @VT3), ' I', O(@VT3.I, @VT3));
  WriteLn('N1 ', SizeOf(N1), ' a', SizeOf(TAt<N1>) - SizeOf(N1), ' B', O(@VN1.B, @VN1), ' C', O(@VN1.C, @VN1), ' D', O(@VN1.D, @VN1), ' NA ', SizeOf(NA));
  WriteLn('N2 ', SizeOf(N2), ' a', SizeOf(TAt<N2>) - SizeOf(N2), ' B', O(@VN2.B, @VN2), ' C', O(@VN2.C, @VN2), ' D', O(@VN2.D, @VN2), ' E', O(@VN2.E, @VN2));
  WriteLn('N3 ', SizeOf(N3), ' a', SizeOf(TAt<N3>) - SizeOf(N3), ' B', O(@VN3.B, @VN3), ' C', O(@VN3.C, @VN3), ' D', O(@VN3.D, @VN3));
  WriteLn('N4 ', SizeOf(N4), ' a', SizeOf(TAt<N4>) - SizeOf(N4), ' C', O(@VN4.C, @VN4), ' D', O(@VN4.D, @VN4), ' E', O(@VN4.E, @VN4));
  WriteLn('N5 ', SizeOf(N5), ' a', SizeOf(TAt<N5>) - SizeOf(N5), ' C', O(@VN5.C, @VN5), ' D', O(@VN5.D, @VN5), ' F', O(@VN5.F, @VN5));
  WriteLn('N6 ', SizeOf(N6), ' a', SizeOf(TAt<N6>) - SizeOf(N6), ' Tag', O(@VN6.Tag, @VN6), ' C', O(@VN6.C, @VN6));
  WriteLn('N7 ', SizeOf(N7), ' a', SizeOf(TAt<N7>) - SizeOf(N7), ' C', O(@VN7.C, @VN7));
  WriteLn('N8 ', SizeOf(N8), ' a', SizeOf(TAt<N8>) - SizeOf(N8), ' B', O(@VN8.B, @VN8), ' H', O(@VN8.H, @VN8), ' Big', O(@VN8.Big, @VN8), ' SS', O(@VN8.SS, @VN8));
  WriteLn('K1 ', SizeOf(K1), ' a', SizeOf(TAt<K1>) - SizeOf(K1), ' B', O(@VK1.B, @VK1), ' Q', O(@VK1.Q, @VK1));
  WriteLn('K2 ', SizeOf(K2), ' a', SizeOf(TAt<K2>) - SizeOf(K2), ' B', O(@VK2.B, @VK2), ' C', O(@VK2.C, @VK2), ' D', O(@VK2.D, @VK2));
  WriteLn('K3 ', SizeOf(K3), ' a', SizeOf(TAt<K3>) - SizeOf(K3), ' B', O(@VK3.B, @VK3), ' Q', O(@VK3.Q, @VK3), ' W', O(@VK3.W, @VK3));
  WriteLn('K4 ', SizeOf(K4), ' a', SizeOf(TAt<K4>) - SizeOf(K4), ' B', O(@VK4.B, @VK4), ' C', O(@VK4.C, @VK4), ' D', O(@VK4.D, @VK4));
  WriteLn('K5 ', SizeOf(K5), ' a', SizeOf(TAt<K5>) - SizeOf(K5), ' B', O(@VK5.B, @VK5), ' Q', O(@VK5.Q, @VK5), ' X', O(@VK5.X, @VK5));
  WriteLn('K6 ', SizeOf(K6), ' a', SizeOf(TAt<K6>) - SizeOf(K6), ' B', O(@VK6.B, @VK6), ' Q', O(@VK6.Q, @VK6), ' X', O(@VK6.X, @VK6));
end.

(* Output:
P1 20 a4 wReserved12 dxStartIndent16
P2 16 a4 wReserved10 dxStartIndent12
B1 12 a4 W4 I8
B5 16 a4 W8 I12
B9 32 a8 B16 Q24
B14 24 a8 B16 Y17 I20
F1 32 a8 R8 B12 C8 Q16
F2 12 a4 Arr4 I4
F3 264 a8 D8 S8
F4 16 a8 B8 W8 I8 Q8
F5 16 a8 Q8
T1 17 a1 Tag8 B16
T2 5 a1 Tag2 B4
T3 16 a4 W8 I12
N1 17 a1 B1 C8 D16 NA 34
N2 18 a2 B2 C8 D16 E2
N3 20 a4 B4 C8 D16
N4 9 a1 C4 D8 E1
N5 17 a1 C2 D8 F16
N6 17 a1 Tag8 C16
N7 8 a1 C4
N8 24 a4 B4 H8 Big16 SS4
K1 15 a1 B6 Q7
K2 10 a1 B1 C2 D1
K3 12 a2 B2 Q4 W2
K4 20 a2 B2 C4 D2
K5 20 a4 B8 Q12 X8
K6 15 a1 B6 Q7 X6
*)
