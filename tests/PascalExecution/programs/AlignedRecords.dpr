program AlignedRecords;
(* Platform: Structs Aligned Beyond Their Fields (TO-DO-PAS): records declared with Delphi 13's end align N
  are placed at multiples of N on the stack (including recursive calls and inside try..finally), in globals
  and threadvars, as fields of a class (including after a Byte field and in derived classes), in dynamic
  arrays (including after SetLength grow/shrink), in static arrays, and nested inside $A16 records; both
  small and large (> 256 bytes) records, variant records, managed records with strings, and generic records;
  and Windows x64 SList APIs (InitializeSListHead / InterlockedPushEntrySList / InterlockedPopEntrySList)
  succeed with end align(16) header and entries in all four places. Unaligned fields inside $A8 and packed
  records stay at Delphi's offsets and pass safely by const/var reference. Written for these checks. *)

{$APPTYPE CONSOLE}

type
  PAlignEntry = ^TAlignEntry;
  TAlignEntry = record
    Next: PAlignEntry;
  end align(16);

  TSListHeader = record
    case Integer of
      0: (Alignment: UInt64; Region: UInt64);
      1: (Depth: Word);
  end align(16);

  TAlign16Byte = record
    A: Byte;
  end align 16;

  TAlign8Byte = record
    A: Byte;
  end align 8;

  TAlign4Byte = record
    A: Byte;
  end align 4;

  TAlign2Byte = record
    A: Byte;
  end align 2;

  TBig16 = record
    Tag: Integer;
    Data: array[0..299] of Byte;
  end align 16;

  TManaged16 = record
    S: string;
  end align 16;

  TGenAlign16<T> = record
    Value: T;
  end align 16;

  {$A16}
  THolderA16 = record
    B: Byte;
    E: TAlignEntry;
  end;
  {$A8}

  THolderA8 = record
    B: Byte;
    E: TAlignEntry;
  end;

  TPackedHolder = packed record
    B: Byte;
    E: TAlignEntry;
  end;

  TBaseHolder = class
    B0: Byte;
    E0: TAlignEntry;
  end;

  TDerivedHolder = class(TBaseHolder)
    B1: Byte;
    R16: TAlign16Byte;
    B2: Byte;
    Big: TBig16;
    B3: Byte;
    R8: TAlign8Byte;
    B4: Byte;
    M16: TManaged16;
    B5: Byte;
    G16: TGenAlign16<Byte>;
    Head: TSListHeader;
    Entry: TAlignEntry;
  end;

procedure InitializeSListHead(ListHead: Pointer); stdcall; external 'kernel32.dll';
function InterlockedPushEntrySList(ListHead, ListEntry: Pointer): Pointer; stdcall; external 'kernel32.dll';
function InterlockedPopEntrySList(ListHead: Pointer): Pointer; stdcall; external 'kernel32.dll';

var
  GB1: Byte;
  GE1: TAlignEntry;
  GB2: Byte;
  GR16: TAlign16Byte;
  GB3: Byte;
  GBig: TBig16;
  GB4: Byte;
  GR8: TAlign8Byte;
  GB5: Byte;
  GR4: TAlign4Byte;
  GB6: Byte;
  GR2: TAlign2Byte;
  GB7: Byte;
  GManaged: TManaged16;
  GB8: Byte;
  GGen: TGenAlign16<Byte>;
  GB9: Byte;
  GA16Holder: THolderA16;
  GHead: TSListHeader;
  GStaticArr: array[0..2] of TAlign16Byte;

threadvar
  TB1: Byte;
  TR16: TAlign16Byte;

function IsAligned(P: Pointer; N: NativeUInt): Boolean;
begin
  Result := (NativeUInt(P) mod N) = 0;
end;

function ReadConstEntry(const E: TAlignEntry): Pointer;
begin
  Result := E.Next;
end;

procedure WriteVarEntry(var E: TAlignEntry; P: PAlignEntry);
begin
  E.Next := P;
end;

procedure CheckStack(Depth: Integer; var AllOk: Boolean);
var
  B1: Byte;
  LE: TAlignEntry;
  B2: Byte;
  L16: TAlign16Byte;
  B3: Byte;
  LBig: TBig16;
  B4: Byte;
  L8: TAlign8Byte;
  B5: Byte;
  L4: TAlign4Byte;
  B6: Byte;
  L2: TAlign2Byte;
  B7: Byte;
  LM: TManaged16;
  B8: Byte;
  LG: TGenAlign16<Byte>;
  B9: Byte;
  LH: THolderA16;
  LArr: array[0..2] of TAlign16Byte;
  LHead: TSListHeader;
begin
  B1 := 1; B2 := 2; B3 := 3; B4 := 4; B5 := 5; B6 := 6; B7 := 7; B8 := 8; B9 := 9;
  try
    if not (IsAligned(@LE, 16) and IsAligned(@L16, 16) and IsAligned(@LBig, 16)
      and IsAligned(@L8, 8) and IsAligned(@L4, 4) and IsAligned(@L2, 2)
      and IsAligned(@LM, 16) and IsAligned(@LG, 16)
      and IsAligned(@LH, 16) and IsAligned(@LH.E, 16)
      and IsAligned(@LArr[0], 16) and IsAligned(@LArr[1], 16) and IsAligned(@LArr[2], 16)
      and IsAligned(@LHead, 16)) then
      AllOk := False;
    LM.S := 'stack';
    LBig.Tag := Depth;
    LBig.Data[299] := Byte(Depth + B1 + B2 + B3 + B4 + B5 + B6 + B7 + B8 + B9);
    InitializeSListHead(@LHead);
    InterlockedPushEntrySList(@LHead, @LE);
    if InterlockedPopEntrySList(@LHead) <> @LE then
      AllOk := False;
    if Depth > 0 then
      CheckStack(Depth - 1, AllOk);
  finally
    if LBig.Tag <> Depth then
      AllOk := False;
  end;
end;

var
  StackOk, GlobalOk, ClassOk, DynOk, SListOk, UnalignedOk: Boolean;
  Obj: TDerivedHolder;
  Dyn16: TArray<TAlign16Byte>;
  DynEntry: TArray<TAlignEntry>;
  DynBig: TArray<TBig16>;
  DynManaged: TArray<TManaged16>;
  DynGen: TArray<TGenAlign16<Byte>>;
  H8: THolderA8;
  HP: TPackedHolder;
  I: Integer;
begin
  GB1 := 1; GB2 := 2; GB3 := 3; GB4 := 4; GB5 := 5; GB6 := 6; GB7 := 7; GB8 := 8; GB9 := 9;
  TB1 := 1; TR16.A := 2;
  GManaged.S := 'global';
  GlobalOk := IsAligned(@GE1, 16) and IsAligned(@GR16, 16) and IsAligned(@GBig, 16)
    and IsAligned(@GR8, 8) and IsAligned(@GR4, 4) and IsAligned(@GR2, 2)
    and IsAligned(@GManaged, 16) and IsAligned(@GGen, 16)
    and IsAligned(@GA16Holder, 16) and IsAligned(@GA16Holder.E, 16)
    and IsAligned(@GHead, 16) and IsAligned(@TR16, 16)
    and IsAligned(@GStaticArr[0], 16) and IsAligned(@GStaticArr[1], 16) and IsAligned(@GStaticArr[2], 16);
  WriteLn('global ', GlobalOk, ' ', GB1 + GB2 + GB3 + GB4 + GB5 + GB6 + GB7 + GB8 + GB9 + TB1 + TR16.A);

  StackOk := True;
  CheckStack(3, StackOk);
  WriteLn('stack ', StackOk);

  Obj := TDerivedHolder.Create;
  try
    Obj.M16.S := 'class';
    Obj.Big.Tag := 99;
    ClassOk := IsAligned(@Obj.E0, 16) and IsAligned(@Obj.R16, 16) and IsAligned(@Obj.Big, 16)
      and IsAligned(@Obj.R8, 8) and IsAligned(@Obj.M16, 16) and IsAligned(@Obj.G16, 16)
      and IsAligned(@Obj.Head, 16) and IsAligned(@Obj.Entry, 16)
      and (Obj.M16.S = 'class') and (Obj.Big.Tag = 99);
    WriteLn('class ', ClassOk);

    DynOk := True;
    SetLength(Dyn16, 4);
    for I := 0 to High(Dyn16) do
      if not IsAligned(@Dyn16[I], 16) then DynOk := False;
    SetLength(Dyn16, 8);
    for I := 0 to High(Dyn16) do
      if not IsAligned(@Dyn16[I], 16) then DynOk := False;
    SetLength(Dyn16, 2);
    for I := 0 to High(Dyn16) do
      if not IsAligned(@Dyn16[I], 16) then DynOk := False;

    SetLength(DynEntry, 3);
    for I := 0 to High(DynEntry) do
      if not IsAligned(@DynEntry[I], 16) then DynOk := False;

    SetLength(DynBig, 3);
    for I := 0 to High(DynBig) do
    begin
      if not IsAligned(@DynBig[I], 16) then DynOk := False;
      DynBig[I].Tag := I + 10;
    end;
    if (DynBig[0].Tag <> 10) or (DynBig[2].Tag <> 12) then DynOk := False;

    SetLength(DynManaged, 3);
    for I := 0 to High(DynManaged) do
    begin
      if not IsAligned(@DynManaged[I], 16) then DynOk := False;
      DynManaged[I].S := 'dyn';
    end;

    SetLength(DynGen, 3);
    for I := 0 to High(DynGen) do
      if not IsAligned(@DynGen[I], 16) then DynOk := False;
    WriteLn('dynarray ', DynOk);

    // Real Windows x64 SList across global, class field, and dynamic array entries.
    InitializeSListHead(@GHead);
    InterlockedPushEntrySList(@GHead, @GE1);
    InterlockedPushEntrySList(@GHead, @Obj.Entry);
    InterlockedPushEntrySList(@GHead, @DynEntry[1]);
    SListOk := (InterlockedPopEntrySList(@GHead) = @DynEntry[1])
      and (InterlockedPopEntrySList(@GHead) = @Obj.Entry)
      and (InterlockedPopEntrySList(@GHead) = @GE1)
      and (InterlockedPopEntrySList(@GHead) = nil);
    InitializeSListHead(@Obj.Head);
    InterlockedPushEntrySList(@Obj.Head, @DynEntry[0]);
    if InterlockedPopEntrySList(@Obj.Head) <> @DynEntry[0] then SListOk := False;
    WriteLn('slist ', SListOk);
  finally
    Obj.Free;
  end;

  // Unaligned fields in {$A8} and packed records keep Delphi offsets and pass safely by const/var.
  H8.B := 1;
  WriteVarEntry(H8.E, @GE1);
  HP.B := 2;
  WriteVarEntry(HP.E, @GE1);
  UnalignedOk := (NativeInt(@H8.E) - NativeInt(@H8) = 8)
    and (NativeInt(@HP.E) - NativeInt(@HP) = 1)
    and (NativeInt(@GA16Holder.E) - NativeInt(@GA16Holder) = 16)
    and (ReadConstEntry(H8.E) = @GE1)
    and (ReadConstEntry(HP.E) = @GE1);
  WriteLn('unaligned ', UnalignedOk);
end.

(* Output:
global TRUE 48
stack TRUE
class TRUE
dynarray TRUE
slist TRUE
unaligned TRUE
*)
