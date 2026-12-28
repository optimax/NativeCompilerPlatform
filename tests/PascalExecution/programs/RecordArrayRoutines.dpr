program RecordArrayRoutines;
{ CopyArray, InitializeArray and FinalizeArray of records, static arrays and custom managed records (TO-DO-PAS "Native
  Pascal: CopyArray, InitializeArray and FinalizeArray of Records and Static Arrays"), as dcc64 37.0's program runs them:
  records of strings, interfaces (counted), dynamic arrays, variants, references to routines and plain fields, nested
  records, static arrays of strings and of records, each element from the first assigned (the old values released, the
  plain fields copied too), made empty without being finalized (the plain fields left), and finalized (the plain fields
  left); custom managed records' Assign, Initialize and Finalize called, a record without Assign copied field by field,
  a record holding managed records calling theirs field by field (Finalize from the last field); a record of plain
  fields copied as bytes, and one of a plain procedural value copied and otherwise left (a delegate the platform counts in
  Native Pascal, copied as an assignment copies it); EInvalidPointer for a static array of elements neither records nor managed; nothing for a
  count of 0 or below; and the kinds TypeInfo and GetTypeKind give such records. }

{$APPTYPE CONSOLE}

uses
  SysUtils, TypInfo;

type
  TCounted = class(TInterfacedObject)
  public
    Tag: Integer;
    constructor Create(ATag: Integer);
    destructor Destroy; override;
  end;

  TRec = record
    N: Integer;
    S: string;
    I: IInterface;
    D: TArray<Integer>;
    B: Byte;
  end;

  TInner = record
    S: string;
    K: Integer;
  end;

  TOuter = record
    A: Integer;
    Inner: TInner;
    T: string;
    Arr: array[0..1] of TInner;
  end;

  TPair = array[0..1] of string;
  TGrid = array[0..1, 0..2] of string;

  TMixed = record
    V: Variant;
    P: TProc;
    W: WideString;
    A: AnsiString;
    N: Integer;
  end;

  TPlainProc = procedure;

  THook = record
    N: Integer;
    Hook: TPlainProc;
  end;

  TPlain = record
    X, Y: Integer;
  end;

  TPlains = array[0..1] of TPlain;
  TInts = array[0..2] of Integer;
  TIntGrid = array[0..1] of array[0..1] of Integer;
  TDoubles = array[0..1] of Double;
  TEmpty = record
  end;

  TM = record
    Id: Integer;
    S: string;
    class operator Initialize(out Dest: TM);
    class operator Finalize(var Dest: TM);
    class operator Assign(var Dest: TM; const [ref] Src: TM);
  end;

  TNoAssign = record
    Id: Integer;
    S: string;
    class operator Initialize(out Dest: TNoAssign);
    class operator Finalize(var Dest: TNoAssign);
  end;

  TOnlyAssign = record
    Id: Integer;
    class operator Assign(var Dest: TOnlyAssign; const [ref] Src: TOnlyAssign);
  end;

  THolder = record
    A: TM;
    T: string;
    B: TM;
    N: Integer;
  end;

  TMPair = array[0..1] of TM;

var
  Watch: Boolean;
  Counter: Integer;

constructor TCounted.Create(ATag: Integer);
begin
  inherited Create;
  Tag := ATag;
end;

destructor TCounted.Destroy;
begin
  WriteLn('  destroyed ', Tag);
  inherited;
end;

class operator TM.Initialize(out Dest: TM);
begin
  if Watch then
  begin
    Inc(Counter);
    WriteLn('  Initialize TM ', Dest.Id, ' S ', PNativeInt(@Dest.S)^, ' -> ', Counter);
    Dest.Id := Counter;
  end;
end;

class operator TM.Finalize(var Dest: TM);
begin
  if Watch then
    WriteLn('  Finalize TM ', Dest.Id, ' [', Dest.S, ']');
end;

class operator TM.Assign(var Dest: TM; const [ref] Src: TM);
begin
  if Watch then
    WriteLn('  Assign TM ', Dest.Id, ' := ', Src.Id, ' [', Src.S, ']');
  Dest.S := Src.S + '!';
end;

class operator TNoAssign.Initialize(out Dest: TNoAssign);
begin
  if Watch then
  begin
    Inc(Counter);
    WriteLn('  Initialize TNoAssign ', Dest.Id, ' -> ', Counter);
    Dest.Id := Counter;
  end;
end;

class operator TNoAssign.Finalize(var Dest: TNoAssign);
begin
  if Watch then
    WriteLn('  Finalize TNoAssign ', Dest.Id, ' [', Dest.S, ']');
end;

class operator TOnlyAssign.Assign(var Dest: TOnlyAssign; const [ref] Src: TOnlyAssign);
begin
  WriteLn('  Assign TOnlyAssign ', Dest.Id, ' := ', Src.Id);
  Dest.Id := Src.Id + 100;
end;

procedure Hooked;
begin
  WriteLn('  hooked');
end;

function KindName(Info: Pointer): string;
begin
  Result := GetEnumName(TypeInfo(TTypeKind), Ord(PTypeInfo(Info)^.Kind));
end;

procedure Attempt(const Name: string; Step: Integer; Info, Dest, Source: Pointer);
begin
  try
    case Step of
      0: CopyArray(Dest, Source, Info, 2);
      1: InitializeArray(Dest, Info, 2);
      2: FinalizeArray(Dest, Info, 2);
      3: CopyArray(Dest, Source, Info, 0);
      4: CopyArray(Dest, Source, Info, -1);
      5: InitializeArray(Dest, Info, 0);
      6: FinalizeArray(Dest, Info, 0);
    end;
    WriteLn(Name, ' ', Step, ' done');
  except
    on E: Exception do
      WriteLn(Name, ' ', Step, ' ', E.ClassName);
  end;
end;

var
  RA, RB: array[0..2] of TRec;
  OA, OB: array[0..1] of TOuter;
  PA, PB: array[0..2] of TPair;
  GA, GB: array[0..1] of TGrid;
  XA, XB: array[0..1] of TMixed;
  KA, KB: array[0..1] of THook;
  LA, LB: array[0..1] of TPlains;
  IA, IB: array[0..1] of TInts;
  JA, JB: array[0..1] of TIntGrid;
  DA, DB: array[0..1] of TDoubles;
  EA, EB: array[0..1] of TEmpty;
  MA, MB: array[0..2] of TM;
  NA, NB: array[0..1] of TNoAssign;
  QA, QB: array[0..1] of TOnlyAssign;
  HA, HB: array[0..1] of THolder;
  WA, WB: array[0..1] of TMPair;
  C1, C2: TCounted;
  K1, K2: IInterface;
  I: Integer;

begin
  WriteLn('kinds ', KindName(TypeInfo(TRec)), ' ', KindName(TypeInfo(TPair)), ' ', KindName(TypeInfo(TM)), ' ', KindName(TypeInfo(TOnlyAssign)), ' ',
    KindName(TypeInfo(THolder)), ' ', KindName(TypeInfo(TMPair)));
  WriteLn('type kinds ', Ord(GetTypeKind(TRec)), ' ', Ord(GetTypeKind(TM)), ' ', Ord(GetTypeKind(TOnlyAssign)), ' ', Ord(GetTypeKind(THolder)), ' ',
    Ord(GetTypeKind(TMPair)));

  C1 := TCounted.Create(1);
  C2 := TCounted.Create(2);
  K1 := C1;
  K2 := C2;
  RA[0].N := 10; RA[0].S := 'a' + IntToStr(1); RA[0].I := C1; RA[0].D := [1, 2]; RA[0].B := 7;
  RA[1].N := 11; RA[1].S := 'b' + IntToStr(2); RA[1].I := C2; RA[1].D := [3]; RA[1].B := 8;
  RA[2].N := 12; RA[2].S := 'c' + IntToStr(3); RA[2].I := C1; RA[2].D := nil; RA[2].B := 9;
  RB[0].S := 'old'; RB[0].I := C2; RB[0].N := 99;
  WriteLn('records ', C1.RefCount, ' ', C2.RefCount);
  CopyArray(@RB, @RA, TypeInfo(TRec), 3);
  WriteLn('copied ', C1.RefCount, ' ', C2.RefCount);
  for I := 0 to 2 do
    WriteLn('  ', RB[I].N, ' ', RB[I].S, ' ', RB[I].I = RA[I].I, ' ', Length(RB[I].D), ' ', RB[I].B);
  RA[0].D[0] := 55;
  WriteLn('  shared array ', RB[0].D[0]);
  FinalizeArray(@RB, TypeInfo(TRec), 2);
  WriteLn('finalized ', C1.RefCount, ' ', C2.RefCount);
  for I := 0 to 2 do
    WriteLn('  ', RB[I].N, ' [', RB[I].S, '] ', RB[I].I = nil, ' ', Length(RB[I].D), ' ', RB[I].B);
  RB[0].N := 123;
  RB[0].B := 45;
  PNativeInt(@RB[0].S)^ := 777;
  PNativeInt(@RB[0].I)^ := 888;
  PNativeInt(@RB[0].D)^ := 999;
  InitializeArray(@RB, TypeInfo(TRec), 1);
  WriteLn('initialized ', RB[0].N, ' ', PNativeInt(@RB[0].S)^, ' ', PNativeInt(@RB[0].I)^, ' ', PNativeInt(@RB[0].D)^, ' ', RB[0].B);

  OA[0].A := 1; OA[0].Inner.S := 'in' + IntToStr(0); OA[0].Inner.K := 5; OA[0].T := 't0'; OA[0].Arr[0].S := 'x0'; OA[0].Arr[1].S := 'y0';
  OA[0].Arr[1].K := 6;
  OA[1].A := 2; OA[1].Inner.S := 'in' + IntToStr(1); OA[1].Inner.K := 7; OA[1].T := 't1'; OA[1].Arr[0].S := 'x1'; OA[1].Arr[1].S := 'y1';
  CopyArray(@OB, @OA, TypeInfo(TOuter), 2);
  OA[0].Inner.S := 'changed';
  for I := 0 to 1 do
    WriteLn('nested ', OB[I].A, ' ', OB[I].Inner.S, ' ', OB[I].Inner.K, ' ', OB[I].T, ' ', OB[I].Arr[0].S, ' ', OB[I].Arr[1].S, ' ', OB[I].Arr[1].K);
  FinalizeArray(@OB, TypeInfo(TOuter), 2);
  for I := 0 to 1 do
    WriteLn('nested finalized ', OB[I].A, ' [', OB[I].Inner.S, '] ', OB[I].Inner.K, ' [', OB[I].T, '] [', OB[I].Arr[0].S, '] [', OB[I].Arr[1].S, '] ',
      OB[I].Arr[1].K);
  OB[0].A := 3; OB[0].Inner.K := 4; OB[0].Arr[1].K := 8;
  PNativeInt(@OB[0].Inner.S)^ := 1; PNativeInt(@OB[0].T)^ := 2; PNativeInt(@OB[0].Arr[0].S)^ := 3; PNativeInt(@OB[0].Arr[1].S)^ := 4;
  InitializeArray(@OB, TypeInfo(TOuter), 1);
  WriteLn('nested initialized ', OB[0].A, ' ', PNativeInt(@OB[0].Inner.S)^, ' ', OB[0].Inner.K, ' ', PNativeInt(@OB[0].T)^, ' ', PNativeInt(@OB[0].Arr[0].S)^,
    ' ', PNativeInt(@OB[0].Arr[1].S)^, ' ', OB[0].Arr[1].K);

  PA[0][0] := 'p00'; PA[0][1] := 'p01'; PA[1][0] := 'p10'; PA[1][1] := 'p11'; PA[2][0] := 'p20';
  CopyArray(@PB, @PA, TypeInfo(TPair), 3);
  PA[1][1] := 'zz';
  WriteLn('pairs ', PB[0][0], ' ', PB[0][1], ' ', PB[1][0], ' ', PB[1][1], ' ', PB[2][0], ' [', PB[2][1], ']');
  FinalizeArray(@PB, TypeInfo(TPair), 2);
  WriteLn('pairs finalized [', PB[0][0], '] [', PB[0][1], '] [', PB[1][0], '] [', PB[1][1], '] ', PB[2][0]);
  PNativeInt(@PB[0][0])^ := 5;
  PNativeInt(@PB[0][1])^ := 6;
  InitializeArray(@PB, TypeInfo(TPair), 1);
  WriteLn('pairs initialized ', PNativeInt(@PB[0][0])^, ' ', PNativeInt(@PB[0][1])^);
  GA[1][1, 2] := 'g12';
  GA[0][0, 0] := 'g00';
  CopyArray(@GB, @GA, TypeInfo(TGrid), 2);
  WriteLn('grid ', GB[0][0, 0], ' ', GB[1][1, 2], ' [', GB[1][0, 1], ']');
  FinalizeArray(@GB, TypeInfo(TGrid), 2);
  WriteLn('grid finalized [', GB[0][0, 0], '] [', GB[1][1, 2], ']');

  XA[0].V := 42;
  XA[0].P := procedure begin WriteLn('  called') end;
  XA[0].W := 'wide';
  XA[0].A := 'ansi';
  XA[0].N := 3;
  XA[1].V := 'text';
  CopyArray(@XB, @XA, TypeInfo(TMixed), 2);
  XA[0].V := 0;
  XB[0].P();
  WriteLn('mixed ', Integer(XB[0].V), ' ', XB[0].W, ' ', XB[0].A, ' ', XB[0].N, ' ', string(XB[1].V), ' ', Assigned(XB[1].P));
  FinalizeArray(@XB, TypeInfo(TMixed), 2);
  WriteLn('mixed finalized ', TVarData(XB[0].V).VType, ' ', Assigned(XB[0].P), ' [', XB[0].W, '] [', XB[0].A, '] ', XB[0].N);
  KA[0].N := 1;
  KA[0].Hook := Hooked;
  KA[1].N := 2;
  CopyArray(@KB, @KA, TypeInfo(THook), 2);
  KB[0].Hook();
  WriteLn('hooks ', KB[0].N, ' ', KB[1].N, ' ', Assigned(KB[1].Hook));
  InitializeArray(@KB, TypeInfo(THook), 2);
  FinalizeArray(@KB, TypeInfo(THook), 2);
  WriteLn('hooks left ', KB[0].N, ' ', Assigned(KB[0].Hook));

  LA[0][1].Y := 9;
  LA[1][1].X := 8;
  for I := 0 to 6 do
    Attempt('plain records', I, TypeInfo(TPlains), @LB, @LA);
  WriteLn('  ', LB[0][1].Y, ' ', LB[1][1].X, ' ', LA[0][1].Y);
  IA[1][2] := 6;
  for I := 0 to 2 do
    Attempt('integers', I, TypeInfo(TInts), @IB, @IA);
  JA[1][1][1] := 7;
  for I := 0 to 2 do
    Attempt('integer grid', I, TypeInfo(TIntGrid), @JB, @JA);
  for I := 0 to 2 do
    Attempt('doubles', I, TypeInfo(TDoubles), @DB, @DA);
  WriteLn('  ', IB[1][2], ' ', JB[1][1][1]);
  for I := 0 to 2 do
    Attempt('empty', I, TypeInfo(TEmpty), @EB, @EA);

  for I := 0 to 2 do
    MA[I].S := 'm' + IntToStr(I);
  MA[0].Id := 1; MA[1].Id := 2; MA[2].Id := 3;
  MB[0].Id := 4; MB[1].Id := 5; MB[2].Id := 6;
  Watch := True;
  WriteLn('copy TM');
  CopyArray(@MB, @MA, TypeInfo(TM), 3);
  for I := 0 to 2 do
    WriteLn('  MB ', MB[I].Id, ' ', MB[I].S);
  WriteLn('finalize TM');
  FinalizeArray(@MB, TypeInfo(TM), 3);
  for I := 0 to 2 do
    WriteLn('  MB ', MB[I].Id, ' [', MB[I].S, ']');
  WriteLn('initialize TM');
  MB[0].Id := 500;
  MB[1].Id := 501;
  PNativeInt(@MB[0].S)^ := 4242;
  InitializeArray(@MB, TypeInfo(TM), 2);
  for I := 0 to 2 do
    WriteLn('  MB ', MB[I].Id, ' [', MB[I].S, ']');
  for I := 3 to 6 do
    Attempt('TM', I, TypeInfo(TM), @MB, @MA);

  NA[0].S := 'n0'; NA[0].Id := 7;
  NA[1].S := 'n1'; NA[1].Id := 8;
  NB[0].S := 'old'; NB[0].Id := 9;
  WriteLn('copy TNoAssign');
  CopyArray(@NB, @NA, TypeInfo(TNoAssign), 2);
  for I := 0 to 1 do
    WriteLn('  NB ', NB[I].Id, ' ', NB[I].S);
  WriteLn('finalize TNoAssign');
  FinalizeArray(@NB, TypeInfo(TNoAssign), 2);
  WriteLn('initialize TNoAssign');
  InitializeArray(@NB, TypeInfo(TNoAssign), 2);

  QA[0].Id := 1;
  QA[1].Id := 2;
  QB[0].Id := 3;
  WriteLn('copy TOnlyAssign');
  CopyArray(@QB, @QA, TypeInfo(TOnlyAssign), 2);
  WriteLn('  QB ', QB[0].Id, ' ', QB[1].Id);
  FinalizeArray(@QB, TypeInfo(TOnlyAssign), 2);
  InitializeArray(@QB, TypeInfo(TOnlyAssign), 2);
  WriteLn('  QB ', QB[0].Id, ' ', QB[1].Id);

  HA[0].T := 'h0'; HA[0].A.S := 'a0'; HA[0].A.Id := 11; HA[0].B.S := 'b0'; HA[0].B.Id := 12; HA[0].N := 7;
  HA[1].T := 'h1'; HA[1].A.Id := 13; HA[1].B.Id := 14; HA[1].N := 8;
  HB[0].A.Id := 15; HB[0].B.Id := 16; HB[1].A.Id := 17; HB[1].B.Id := 18;
  WriteLn('copy THolder');
  CopyArray(@HB, @HA, TypeInfo(THolder), 2);
  for I := 0 to 1 do
    WriteLn('  HB ', HB[I].A.Id, ' ', HB[I].A.S, ' ', HB[I].T, ' ', HB[I].B.Id, ' ', HB[I].B.S, ' ', HB[I].N);
  WriteLn('finalize THolder');
  FinalizeArray(@HB, TypeInfo(THolder), 2);
  for I := 0 to 1 do
    WriteLn('  HB ', HB[I].A.Id, ' [', HB[I].A.S, '] [', HB[I].T, '] ', HB[I].B.Id, ' [', HB[I].B.S, '] ', HB[I].N);
  WriteLn('initialize THolder');
  InitializeArray(@HB, TypeInfo(THolder), 2);
  for I := 0 to 1 do
    WriteLn('  HB ', HB[I].A.Id, ' ', HB[I].B.Id, ' ', HB[I].N);

  WA[0][0].S := 'w00'; WA[0][0].Id := 19; WA[0][1].Id := 20; WA[1][0].Id := 21; WA[1][1].S := 'w11'; WA[1][1].Id := 22;
  WB[0][0].Id := 23; WB[0][1].Id := 24; WB[1][0].Id := 25; WB[1][1].Id := 26;
  WriteLn('copy TMPair');
  CopyArray(@WB, @WA, TypeInfo(TMPair), 2);
  WriteLn('finalize TMPair');
  FinalizeArray(@WB, TypeInfo(TMPair), 2);
  WriteLn('initialize TMPair');
  InitializeArray(@WB, TypeInfo(TMPair), 2);
  Watch := False;

  RA[0].I := nil; RA[1].I := nil; RA[2].I := nil; RB[2].I := nil;
  WriteLn('released ', C1.RefCount, ' ', C2.RefCount);
  K1 := nil;
  K2 := nil;
  WriteLn('done');
end.

(* Output:
kinds tkRecord tkArray tkMRecord tkMRecord tkMRecord tkArray
type kinds 14 22 22 14 13
records 3 3
copied 5 3
  10 a1 TRUE 2 7
  11 b2 TRUE 1 8
  12 c3 TRUE 0 9
  shared array 55
finalized 4 2
  10 [] TRUE 0 7
  11 [] TRUE 0 8
  12 [c3] FALSE 0 9
initialized 123 0 0 0 45
nested 1 in0 5 t0 x0 y0 6
nested 2 in1 7 t1 x1 y1 0
nested finalized 1 [] 5 [] [] [] 6
nested finalized 2 [] 7 [] [] [] 0
nested initialized 3 0 4 0 0 0 8
pairs p00 p01 p10 p11 p20 []
pairs finalized [] [] [] [] p20
pairs initialized 0 0
grid g00 g12 []
grid finalized [] []
  called
mixed 42 wide ansi 3 text FALSE
mixed finalized 0 FALSE [] [] 3
  hooked
hooks 1 2 FALSE
hooks left 1 TRUE
plain records 0 done
plain records 1 done
plain records 2 done
plain records 3 done
plain records 4 done
plain records 5 done
plain records 6 done
  9 8 9
integers 0 EInvalidPointer
integers 1 EInvalidPointer
integers 2 EInvalidPointer
integer grid 0 EInvalidPointer
integer grid 1 EInvalidPointer
integer grid 2 EInvalidPointer
doubles 0 EInvalidPointer
doubles 1 EInvalidPointer
doubles 2 EInvalidPointer
  0 0
empty 0 done
empty 1 done
empty 2 done
copy TM
  Assign TM 4 := 1 [m0]
  Assign TM 5 := 2 [m1]
  Assign TM 6 := 3 [m2]
  MB 4 m0!
  MB 5 m1!
  MB 6 m2!
finalize TM
  Finalize TM 4 [m0!]
  Finalize TM 5 [m1!]
  Finalize TM 6 [m2!]
  MB 4 []
  MB 5 []
  MB 6 []
initialize TM
  Initialize TM 500 S 0 -> 1
  Initialize TM 501 S 0 -> 2
  MB 1 []
  MB 2 []
  MB 6 []
TM 3 done
TM 4 done
TM 5 done
TM 6 done
copy TNoAssign
  NB 7 n0
  NB 8 n1
finalize TNoAssign
  Finalize TNoAssign 7 [n0]
  Finalize TNoAssign 8 [n1]
initialize TNoAssign
  Initialize TNoAssign 7 -> 3
  Initialize TNoAssign 8 -> 4
copy TOnlyAssign
  Assign TOnlyAssign 3 := 1
  Assign TOnlyAssign 0 := 2
  QB 101 102
  QB 101 102
copy THolder
  Assign TM 15 := 11 [a0]
  Assign TM 16 := 12 [b0]
  Assign TM 17 := 13 []
  Assign TM 18 := 14 []
  HB 15 a0! h0 16 b0! 7
  HB 17 ! h1 18 ! 8
finalize THolder
  Finalize TM 16 [b0!]
  Finalize TM 15 [a0!]
  Finalize TM 18 [!]
  Finalize TM 17 [!]
  HB 15 [] [] 16 [] 7
  HB 17 [] [] 18 [] 8
initialize THolder
  Initialize TM 15 S 0 -> 5
  Initialize TM 16 S 0 -> 6
  Initialize TM 17 S 0 -> 7
  Initialize TM 18 S 0 -> 8
  HB 5 6 7
  HB 7 8 8
copy TMPair
  Assign TM 23 := 19 [w00]
  Assign TM 24 := 20 []
  Assign TM 25 := 21 []
  Assign TM 26 := 22 [w11]
finalize TMPair
  Finalize TM 23 [w00!]
  Finalize TM 24 [!]
  Finalize TM 25 [!]
  Finalize TM 26 [w11!]
initialize TMPair
  Initialize TM 23 S 0 -> 9
  Initialize TM 24 S 0 -> 10
  Initialize TM 25 S 0 -> 11
  Initialize TM 26 S 0 -> 12
released 1 1
  destroyed 1
  destroyed 2
done
*)
