program ValueOpenArrayManagedRecords;
{ A value open array parameter of custom managed records (TO-DO-PAS "Native Pascal: A Value Open Array Parameter of
  Custom Managed Records, as dcc64"): where the routine names it (or a routine nested in it does), its own copy, made as
  dcc64 37.0 makes it: the elements' bits, then each element begun, the first first (its fields' Initialize, then its own,
  meeting the argument's bits in what it has not begun), then each assigned its argument's element (Assign, or field by
  field), the copies made in the parameters' order; finalized after the routine's locals among the parameters it copies,
  from the last parameter, the copy's elements from the first, also where the body raises; where an element's Initialize
  raises, those begun before it finalized, from the last, and nothing more; where an Assign raises, nothing finalized. No
  copy where the routine never names it, or names it only to ask its length (Length, High, Low of it), a generic routine's
  instance too; a copy where it reads an element, passes it on, goes over the elements with for-in or takes an element's
  address. Whatever the argument: a static array, a dynamic array, a list (its elements passed as their bits, no operator
  called for them), a slice, a single variable, a function's result, a dynamic array a function returns, another value
  open array passed on. Records of Initialize and Finalize alone, of Assign alone, of Finalize alone, records holding one,
  and a static array of them as elements. Written for these checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Serial: Integer;
  FailInit, FailAssign: Integer;

type
  TR = record
    X: Integer;
    S: string;
    class operator Initialize(out D: TR);
    class operator Finalize(var D: TR);
    class operator Assign(var D: TR; const [ref] Src: TR);
  end;

  { Initialize and Finalize alone: the copy keeps the argument's bits. }
  TIF = record
    X: Integer;
    class operator Initialize(out D: TIF);
    class operator Finalize(var D: TIF);
  end;

  { Assign alone: it meets the argument's bits in the copy, its string nil. }
  TAs = record
    X: Integer;
    S: string;
    class operator Assign(var D: TAs; const [ref] Src: TAs);
  end;

  { Initialize reading what it begins: the argument's bits in the copy. }
  TIA = record
    X: Integer;
    class operator Initialize(out D: TIA);
    class operator Assign(var D: TIA; const [ref] Src: TIA);
  end;

  { Finalize alone. }
  TF = record
    X: Integer;
    class operator Finalize(var D: TF);
  end;

  { A record holding a managed one, of no operator of its own. }
  THolder = record
    Y: Integer;
    Inner: TR;
    Z: Integer;
  end;

  { A record holding a managed one, of its own Initialize and Finalize. }
  TOuter = record
    Inner: TR;
    Y: Integer;
    class operator Initialize(out D: TOuter);
    class operator Finalize(var D: TOuter);
  end;

  TTwo = array[0..1] of TR;

  TUtil = class
    class procedure Count<T>(A: array of T; const Name: string);
    class procedure First<T>(A: array of T; const Name: string);
  end;

var
  GIA: array[0..0] of TIA;
  GAs: array[0..1] of TAs;
  GF: array[0..0] of TF;
  GO: array[0..1] of TOuter;

class operator TR.Initialize(out D: TR);
begin
  Inc(Serial);
  D.X := Serial * 10;
  WriteLn('  Init ', D.X);
  if Serial = FailInit then
    raise Exception.Create('init failed');
end;

class operator TR.Finalize(var D: TR);
begin
  WriteLn('  Fin ', D.X);
end;

class operator TR.Assign(var D: TR; const [ref] Src: TR);
begin
  WriteLn('  Assign ', D.X, ' := ', Src.X);
  if (FailAssign <> 0) and (Src.X = FailAssign) then
    raise Exception.Create('assign failed');
  D.X := Src.X + 1;
  D.S := Src.S;
end;

class operator TIF.Initialize(out D: TIF);
begin
  Inc(Serial);
  D.X := Serial * 10;
  WriteLn('  IF.Init ', D.X);
end;

class operator TIF.Finalize(var D: TIF);
begin
  WriteLn('  IF.Fin ', D.X);
end;

class operator TAs.Assign(var D: TAs; const [ref] Src: TAs);
begin
  WriteLn('  As.Assign ', D.X, ' [', D.S, '] := ', Src.X);
  D.X := Src.X + 1;
  D.S := Src.S;
end;

class operator TIA.Initialize(out D: TIA);
begin
  WriteLn('  IA.Init ', D.X);
  D.X := D.X + 100;
end;

class operator TIA.Assign(var D: TIA; const [ref] Src: TIA);
begin
  WriteLn('  IA.Assign ', D.X, ' := ', Src.X);
  D.X := Src.X + 1;
end;

class operator TF.Finalize(var D: TF);
begin
  WriteLn('  F.Fin ', D.X);
end;

class operator TOuter.Initialize(out D: TOuter);
begin
  WriteLn('  O.Init ', D.Y, ' ', D.Inner.X);
  D.Y := D.Y + 1000;
end;

class operator TOuter.Finalize(var D: TOuter);
begin
  WriteLn('  O.Fin ', D.Y, ' ', D.Inner.X);
end;

function MakeR(X: Integer): TR;
begin
  WriteLn('  MakeR ', Result.X);
  Result.X := X;
end;

function MakeArr: TArray<TR>;
begin
  SetLength(Result, 1);
  WriteLn('  MakeArr');
end;

procedure P(A: array of TR);
var
  I: Integer;
begin
  WriteLn(' in P ', Length(A));
  for I := 0 to High(A) do
    WriteLn('  A[', I, '] ', A[I].X, ' ', A[I].S);
  WriteLn(' end P');
end;

procedure Unnamed(A: array of TR);
begin
  WriteLn(' in Unnamed');
end;

procedure Written(A: array of TR; const V: TR);
begin
  WriteLn(' in Written');
  A[0] := V;
  WriteLn(' after A[0] := V: ', A[0].X);
  A[0].X := 999;
  A[High(A)].S := 'w';
  WriteLn(' end Written ', A[High(A)].S);
end;

procedure PIF(A: array of TIF);
begin
  WriteLn(' in PIF ', A[0].X, ' ', A[1].X);
end;

procedure PAs(A: array of TAs);
begin
  WriteLn(' in PAs ', A[0].X, ' ', A[0].S, ' ', A[1].X);
end;

procedure PIA(A: array of TIA);
begin
  WriteLn(' in PIA ', A[0].X);
end;

procedure PF(A: array of TF);
begin
  WriteLn(' in PF ', A[0].X);
  A[0].X := 9;
end;

procedure PHolder(A: array of THolder);
begin
  WriteLn(' in PHolder ', A[0].Y, ' ', A[0].Inner.X, ' ', A[1].Y, ' ', A[1].Inner.X);
end;

procedure POuter(A: array of TOuter);
begin
  WriteLn(' in POuter ', A[0].Y, ' ', A[0].Inner.X, ' ', A[1].Y, ' ', A[1].Inner.X);
end;

procedure PTwo(A: array of TTwo);
begin
  WriteLn(' in PTwo ', A[0][0].X, ' ', A[0][1].X);
end;

procedure POrder(A: array of TR; B: TR; C: array of TR);
var
  L: TR;
begin
  WriteLn(' in POrder ', A[0].X, ' ', B.X, ' ', C[0].X, ' ', L.X);
end;

procedure PNested(A: array of TR);
  procedure Inner;
  begin
    WriteLn('  Inner ', A[0].X);
    A[0].X := 7;
  end;
begin
  WriteLn(' in PNested');
  Inner;
  WriteLn(' after Inner ', A[0].X);
end;

procedure PNestedOnly(A: array of TR);
  procedure Inner;
  begin
    WriteLn('  Inner ', A[0].X);
  end;
begin
  WriteLn(' in PNestedOnly');
  Inner;
end;

procedure PC(const A: array of TR);
begin
  WriteLn('  in PC ', A[0].X, ' ', A[High(A)].X);
end;

procedure PV(A: array of TR);
begin
  WriteLn('  in PV ', A[0].X);
end;

procedure PForward(A: array of TR);
begin
  WriteLn(' in PForward ', A[0].X);
  PC(A);
  PV(A);
  WriteLn(' end PForward');
end;

procedure PRaise(A: array of TR);
begin
  WriteLn(' in PRaise ', A[0].X);
  raise Exception.Create('body failed');
end;

procedure PEmpty(A: array of TR);
begin
  WriteLn(' in PEmpty ', Length(A));
end;

class procedure TUtil.Count<T>(A: array of T; const Name: string);
begin
  WriteLn(' in Count ', Name, ' ', Length(A));
end;

class procedure TUtil.First<T>(A: array of T; const Name: string);
var
  V: T;
begin
  V := A[0];
  WriteLn(' in First ', Name);
end;

procedure Lengths(A: array of TR);
begin
  WriteLn(' in Lengths ', Length(A), ' ', High(A), ' ', Low(A));
end;

procedure Passed(A: array of TR);
begin
  WriteLn(' in Passed');
  Lengths(A);
end;

procedure Loop(A: array of TR);
var
  R: TR;
begin
  WriteLn(' in Loop');
  for R in A do
    WriteLn('  item ', R.X);
end;

procedure Address(A: array of TR);
begin
  WriteLn(' in Address ', @A[0] <> nil);
end;

procedure Arguments;
var
  S: array[0..1] of TR;
  D: array of TR;
  R: TR;
begin
  WriteLn('-- Arguments');
  S[0].S := 's0';
  S[1].S := 's1';
  SetLength(D, 2);
  D[0].S := 'd0';
  D[1].S := 'd1';
  R.S := 'r';
  WriteLn('-- static');
  P(S);
  WriteLn('-- dynamic');
  P(D);
  WriteLn('-- list');
  P([R, S[0]]);
  WriteLn('-- slice');
  P(Slice(S, 1));
  WriteLn('-- single');
  P(R);
  WriteLn('-- single result');
  PV(MakeR(8));
  WriteLn('-- dynamic result');
  PV(MakeArr);
  WriteLn('-- empty');
  PEmpty([]);
  WriteLn('-- unnamed');
  Unnamed(S);
  WriteLn('-- written');
  Written(S, R);
  WriteLn(' S[0] after ', S[0].X, ' ', S[1].S);
  Written(D, R);
  WriteLn(' D[0] after ', D[0].X, ' ', D[1].S);
  WriteLn('-- end Arguments');
end;

procedure Kinds;
var
  SIF: array[0..1] of TIF;
  SH: array[0..1] of THolder;
  T: array[0..0] of TTwo;
begin
  WriteLn('-- Kinds');
  WriteLn('-- IF');
  PIF(SIF);
  WriteLn('-- IF list');
  PIF([SIF[1], SIF[0]]);
  WriteLn('-- As');
  PAs(GAs);
  WriteLn('-- IA');
  PIA(GIA);
  WriteLn('-- F');
  PF(GF);
  WriteLn(' GF after ', GF[0].X);
  WriteLn('-- Holder');
  SH[0].Y := 3;
  SH[1].Y := 4;
  PHolder(SH);
  WriteLn('-- Outer');
  GO[0].Y := 1;
  GO[1].Y := 2;
  POuter(GO);
  WriteLn('-- Two');
  PTwo(T);
  WriteLn('-- end Kinds');
end;

procedure Order;
var
  S: array[0..2] of TR;
  B, C: TR;
begin
  WriteLn('-- Order');
  POrder(S, B, [C]);
  WriteLn('-- Nested');
  PNested(S);
  WriteLn('-- NestedOnly');
  PNestedOnly(S);
  WriteLn('-- Forward');
  PForward(S);
  WriteLn('-- Raise');
  try
    PRaise(S);
  except
    on E: Exception do
      WriteLn(' caught ', E.Message);
  end;
  WriteLn('-- end Order');
end;

procedure Failures;
var
  S: array[0..3] of TR;
begin
  WriteLn('-- Failures');
  WriteLn('-- FailInit');
  FailInit := Serial + 4;
  try
    PV(S);
  except
    on E: Exception do
      WriteLn(' caught ', E.Message);
  end;
  FailInit := 0;
  WriteLn('-- FailAssign');
  FailAssign := S[2].X;
  try
    PV(S);
  except
    on E: Exception do
      WriteLn(' caught ', E.Message);
  end;
  FailAssign := 0;
  WriteLn('-- end Failures');
end;

procedure Usages;
var
  S: array[0..1] of TR;
begin
  WriteLn('-- Usages');
  WriteLn('-- Count');
  TUtil.Count<TR>(S, 'r');
  WriteLn('-- First');
  TUtil.First<TR>(S, 'r');
  WriteLn('-- Lengths');
  Lengths(S);
  WriteLn('-- Passed');
  Passed(S);
  WriteLn('-- Loop');
  Loop(S);
  WriteLn('-- Address');
  Address(S);
  WriteLn('-- end Usages');
end;

begin
  GAs[0].X := 1;
  GAs[0].S := 'a';
  GAs[1].X := 2;
  GIA[0].X := 3;
  GF[0].X := 5;
  Arguments;
  Kinds;
  Order;
  Failures;
  Usages;
  WriteLn('-- end');
end.

(* Output:
  IA.Init 0
  Init 10
  O.Init 0 10
  Init 20
  O.Init 0 20
  Init 30
  Init 40
  Init 50
-- Arguments
  Init 60
  Init 70
-- static
  Init 80
  Init 90
  Assign 80 := 30
  Assign 90 := 40
 in P 2
  A[0] 31 s0
  A[1] 41 s1
 end P
  Fin 31
  Fin 41
-- dynamic
  Init 100
  Init 110
  Assign 100 := 60
  Assign 110 := 70
 in P 2
  A[0] 61 d0
  A[1] 71 d1
 end P
  Fin 61
  Fin 71
-- list
  Init 120
  Init 130
  Assign 120 := 50
  Assign 130 := 30
 in P 2
  A[0] 51 r
  A[1] 31 s0
 end P
  Fin 51
  Fin 31
-- slice
  Init 140
  Assign 140 := 30
 in P 1
  A[0] 31 s0
 end P
  Fin 31
-- single
  Init 150
  Assign 150 := 50
 in P 1
  A[0] 51 r
 end P
  Fin 51
-- single result
  Init 160
  MakeR 160
  Init 170
  Assign 170 := 8
  in PV 9
  Fin 9
  Fin 8
-- dynamic result
  Init 180
  MakeArr
  Init 190
  Assign 190 := 180
  in PV 181
  Fin 181
-- empty
 in PEmpty 0
-- unnamed
 in Unnamed
-- written
  Init 200
  Init 210
  Assign 200 := 30
  Assign 210 := 40
 in Written
  Assign 31 := 50
 after A[0] := V: 51
 end Written w
  Fin 999
  Fin 41
 S[0] after 30 s1
  Init 220
  Init 230
  Assign 220 := 60
  Assign 230 := 70
 in Written
  Assign 61 := 50
 after A[0] := V: 51
 end Written w
  Fin 999
  Fin 71
 D[0] after 60 d1
-- end Arguments
  Fin 50
  Fin 30
  Fin 40
  Fin 180
  Fin 60
  Fin 70
  IF.Init 240
  IF.Init 250
  Init 260
  Init 270
  Init 280
  Init 290
-- Kinds
-- IF
  IF.Init 300
  IF.Init 310
 in PIF 240 250
  IF.Fin 240
  IF.Fin 250
-- IF list
  IF.Init 320
  IF.Init 330
 in PIF 250 240
  IF.Fin 250
  IF.Fin 240
-- As
  As.Assign 1 [] := 1
  As.Assign 2 [] := 2
 in PAs 2 a 3
-- IA
  IA.Init 3
  IA.Assign 103 := 3
 in PIA 4
-- F
 in PF 5
  F.Fin 9
 GF after 5
-- Holder
  Init 340
  Init 350
  Assign 340 := 260
  Assign 350 := 270
 in PHolder 3 261 4 271
  Fin 261
  Fin 271
-- Outer
  Init 360
  O.Init 1 360
  Init 370
  O.Init 2 370
  Assign 360 := 10
  Assign 370 := 20
 in POuter 1 11 2 21
  O.Fin 1 11
  Fin 11
  O.Fin 2 21
  Fin 21
-- Two
  Init 380
  Init 390
  Assign 380 := 280
  Assign 390 := 290
 in PTwo 281 291
  Fin 281
  Fin 291
-- end Kinds
  Fin 280
  Fin 290
  Fin 260
  Fin 270
  IF.Fin 240
  IF.Fin 250
  Init 400
  Init 410
  Init 420
  Init 430
  Init 440
-- Order
  Init 450
  Init 460
  Init 470
  Assign 450 := 400
  Assign 460 := 410
  Assign 470 := 420
  Init 480
  Assign 480 := 430
  Init 490
  Assign 490 := 440
  Init 500
 in POrder 401 431 441 500
  Fin 500
  Fin 441
  Fin 431
  Fin 401
  Fin 411
  Fin 421
-- Nested
  Init 510
  Init 520
  Init 530
  Assign 510 := 400
  Assign 520 := 410
  Assign 530 := 420
 in PNested
  Inner 401
 after Inner 7
  Fin 7
  Fin 411
  Fin 421
-- NestedOnly
  Init 540
  Init 550
  Init 560
  Assign 540 := 400
  Assign 550 := 410
  Assign 560 := 420
 in PNestedOnly
  Inner 401
  Fin 401
  Fin 411
  Fin 421
-- Forward
  Init 570
  Init 580
  Init 590
  Assign 570 := 400
  Assign 580 := 410
  Assign 590 := 420
 in PForward 401
  in PC 401 421
  Init 600
  Init 610
  Init 620
  Assign 600 := 401
  Assign 610 := 411
  Assign 620 := 421
  in PV 402
  Fin 402
  Fin 412
  Fin 422
 end PForward
  Fin 401
  Fin 411
  Fin 421
-- Raise
  Init 630
  Init 640
  Init 650
  Assign 630 := 400
  Assign 640 := 410
  Assign 650 := 420
 in PRaise 401
  Fin 401
  Fin 411
  Fin 421
 caught body failed
-- end Order
  Fin 440
  Fin 430
  Fin 400
  Fin 410
  Fin 420
  Init 660
  Init 670
  Init 680
  Init 690
-- Failures
-- FailInit
  Init 700
  Init 710
  Init 720
  Init 730
  Fin 720
  Fin 710
  Fin 700
 caught init failed
-- FailAssign
  Init 740
  Init 750
  Init 760
  Init 770
  Assign 740 := 660
  Assign 750 := 670
  Assign 760 := 680
 caught assign failed
-- end Failures
  Fin 660
  Fin 670
  Fin 680
  Fin 690
  Init 780
  Init 790
-- Usages
-- Count
 in Count r 2
-- First
  Init 800
  Init 810
  Assign 800 := 780
  Assign 810 := 790
  Init 820
  Assign 820 := 781
 in First r
  Fin 782
  Fin 781
  Fin 791
-- Lengths
 in Lengths 2 1 0
-- Passed
  Init 830
  Init 840
  Assign 830 := 780
  Assign 840 := 790
 in Passed
 in Lengths 2 1 0
  Fin 781
  Fin 791
-- Loop
  Init 850
  Init 860
  Assign 850 := 780
  Assign 860 := 790
  Init 870
 in Loop
  Assign 870 := 781
  item 782
  Assign 782 := 791
  item 792
  Fin 792
  Fin 781
  Fin 791
-- Address
  Init 880
  Init 890
  Assign 880 := 780
  Assign 890 := 790
 in Address TRUE
  Fin 781
  Fin 791
-- end Usages
  Fin 780
  Fin 790
-- end
  F.Fin 5
  O.Fin 1 10
  Fin 10
  O.Fin 2 20
  Fin 20
*)
