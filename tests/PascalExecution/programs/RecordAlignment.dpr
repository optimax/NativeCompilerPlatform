program RecordAlignment;
{ Delphi 13's alignment of a record and noreturn (TO-DO-PAS "Aster: Delphi 13's Record Alignment and noreturn"): records
  declared with end align N, their sizes and their fields' offsets, held in records, in a packed record and in an array,
  copied; and a routine declared noreturn. As dcc64 37.0 lays them out (the TO-DO-PAS task of an end align N record's
  field capped by the A switch): a record's alignment is N, above or below its fields', and a record holding one caps
  it at the A switch's, 8 by default and 4 where it says 4, as any type. Written for these checks. }

type
  TVector = record
    Low, High: Int64;
  end align 16;

  PEntry = ^TEntry;
  TEntry = record
    Next: PEntry;
  end align(16);

  THolder = record
    B: Byte;
    E: TEntry;
    C: Byte;
  end;

  TWide = record
    A: Byte;
  end align 8;

  TPackedHolder = packed record
    B: Byte;
    E: TEntry;
  end;

  TLowered = record
    A: Int64;
  end align 4;

  TLoweredHolder = record
    B: Byte;
    L: TLowered;
  end;

{$A4}
  TFourHolder = record
    B: Byte;
    V: TVector;
  end;
{$A8}

procedure Stop(Code: Integer); noreturn;
begin
  WriteLn('stopping with ', Code);
  Halt(Code);
end;

procedure Quit(Code: Cardinal); stdcall; noreturn; external 'kernel32.dll' name 'ExitProcess';

var
  V, W: TVector;
  H: THolder;
  Items: array[0..2] of TEntry;
  P: TPackedHolder;
  Wide: TWide;
  LH: TLoweredHolder;
  FH: TFourHolder;
begin
  WriteLn('SizeOf: ', SizeOf(TVector), ' ', SizeOf(TEntry), ' ', SizeOf(THolder), ' ', SizeOf(TWide), ' ', SizeOf(TPackedHolder));
  WriteLn('offsets: ', NativeInt(@H.E) - NativeInt(@H), ' ', NativeInt(@H.C) - NativeInt(@H), ' ', NativeInt(@P.E) - NativeInt(@P));
  WriteLn('lowered: ', SizeOf(TLowered), ' ', SizeOf(TLoweredHolder), ' ', NativeInt(@LH.L) - NativeInt(@LH), ', under 4: ',
    SizeOf(TFourHolder), ' ', NativeInt(@FH.V) - NativeInt(@FH));
  LH.L.A := -5;
  FH.V.High := 12;
  WriteLn('written: ', LH.L.A, ' ', FH.V.High);
  WriteLn('elements: ', NativeInt(@Items[1]) - NativeInt(@Items[0]), ' ', SizeOf(Items));
  V.Low := 1;
  V.High := -2;
  W := V;
  WriteLn('copied: ', W.Low, ' ', W.High);
  Items[0].Next := @Items[1];
  Items[1].Next := @Items[2];
  Items[2].Next := nil;
  H.B := 7;
  H.E := Items[0];
  H.C := 9;
  WriteLn('held: ', H.B, ' ', H.E.Next = @Items[1], ' ', H.E.Next^.Next = @Items[2], ' ', H.E.Next^.Next^.Next = nil, ' ', H.C);
  P.B := 5;
  P.E := Items[1];
  Wide.A := 6;
  WriteLn('packed: ', P.B, ' ', P.E.Next = @Items[2], ', wide: ', Wide.A);
  if V.Low = 0 then Quit(4);
  Stop(3);
end.

(* Output:
SizeOf: 16 16 32 8 17
offsets: 8 24 1
lowered: 8 12 4, under 4: 20 4
written: -5 12
elements: 16 48
copied: 1 -2
held: 7 TRUE TRUE TRUE 9
packed: 5 TRUE, wide: 6
stopping with 3
*)
(* ExitCode: 3 *)
