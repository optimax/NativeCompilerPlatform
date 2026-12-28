program RaisingLocalInitialize;
{ A routine's local whose Initialize raises when the routine starts, as dcc64 37.0 ends what was begun before it
  (TO-DO-PAS "Native Pascal: A Local Record's Raising Initialize Ending the Locals Before It, as dcc64"): the locals
  before it are finalized, from the last, each as a whole (a record of Finalize alone too), and the value parameters the
  routine copies after them, the locals after it not; of the raising local itself, a static array's elements begun,
  each as a whole, from the last, of its innermost element type (a two-dimensional one's in one run, a large array's
  loop too), its records' fields not, nor a record's fields, whether it declares its own Initialize or not, but a static
  array's of a record's. New(P) begins P^ as a local is begun, the caller an out parameter's argument, and a record
  constructor its temporary. A routine that does not raise finalizes its locals as before. Init and Fin are the
  operators, with the record's serial number; Q raises at the Initialize its countdown names. Written for these
  checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

var
  Serial: Integer;
  RaiseAt: Integer;

type
  TA = record
    X: Integer;
    class operator Initialize(out D: TA);
    class operator Finalize(var D: TA);
  end;

  TB = record
    Y: Integer;
    class operator Initialize(out D: TB);
    class operator Finalize(var D: TB);
  end;

  TQ = record
    Z: Integer;
    class operator Initialize(out D: TQ);
    class operator Finalize(var D: TQ);
  end;

  // Finalize alone: its field is not set, so it writes none.
  TG = record
    W: Integer;
    class operator Finalize(var D: TG);
  end;

  TR = record
    A: TA;
    B: TB;
    C: TA;
  end;

  TN2 = record
    C: TA;
    B: TB;
  end;

  TNest = record
    A: TA;
    N: TN2;
  end;

  TR2 = record
    A: TA;
    Q: TQ;
  end;

  TRArr = record
    A: TA;
    Arr: array[0..3] of TQ;
    constructor Create(N: Integer);
  end;
  PRArr = ^TRArr;
  PR = ^TR;

  TROwn = record
    A: TA;
    B: TB;
    class operator Initialize(out D: TROwn);
    class operator Finalize(var D: TROwn);
  end;

  TROwnArr = record
    A: TA;
    Arr: array[0..3] of TQ;
    class operator Initialize(out D: TROwnArr);
  end;

  TR3 = record
    A: TA;
    Q: TQ;
    class operator Initialize(out D: TR3);
    class operator Finalize(var D: TR3);
  end;

  TR4 = record
    A: TA;
    Q: TQ;
    class operator Finalize(var D: TR4);
  end;

  TRArrIn = record
    Arr: array[0..1] of TQ;
  end;

  TQ4 = array[0..3] of TQ;

  TCounted = class(TInterfacedObject)
    destructor Destroy; override;
  end;

  THolder = class
    procedure Run;
  end;

class operator TA.Initialize(out D: TA);
begin
  Inc(Serial);
  D.X := Serial;
  WriteLn('Init A', D.X);
end;

class operator TA.Finalize(var D: TA);
begin
  WriteLn('Fin A', D.X);
end;

class operator TB.Initialize(out D: TB);
begin
  WriteLn('TB.Initialize raises');
  raise Exception.Create('boom');
end;

class operator TB.Finalize(var D: TB);
begin
  WriteLn('TB.Finalize');
end;

class operator TQ.Initialize(out D: TQ);
begin
  Inc(Serial);
  D.Z := Serial;
  Dec(RaiseAt);
  if RaiseAt = 0 then
  begin
    WriteLn('Init Q', D.Z, ' raises');
    raise Exception.Create('boomQ');
  end;
  WriteLn('Init Q', D.Z);
end;

class operator TQ.Finalize(var D: TQ);
begin
  WriteLn('Fin Q', D.Z);
end;

class operator TG.Finalize(var D: TG);
begin
  WriteLn('TG.Finalize');
end;

class operator TROwn.Initialize(out D: TROwn);
begin
  WriteLn('TROwn.Initialize');
end;

class operator TROwn.Finalize(var D: TROwn);
begin
  WriteLn('TROwn.Finalize');
end;

class operator TROwnArr.Initialize(out D: TROwnArr);
begin
  WriteLn('TROwnArr.Initialize');
end;

class operator TR3.Initialize(out D: TR3);
begin
  WriteLn('TR3.Initialize ', D.A.X);
end;

class operator TR3.Finalize(var D: TR3);
begin
  WriteLn('TR3.Finalize ', D.A.X);
end;

class operator TR4.Finalize(var D: TR4);
begin
  WriteLn('TR4.Finalize ', D.A.X);
end;

constructor TRArr.Create(N: Integer);
begin
  WriteLn('TRArr.Create ', N);
end;

destructor TCounted.Destroy;
begin
  WriteLn('TCounted.Destroy');
  inherited;
end;

procedure RecordRaising;
var
  C: TA;
  R: TR;
  A: TA;
begin
  WriteLn('body ', C.X, R.A.X, A.X);
end;

procedure ArrayRaising;
var
  C: TA;
  D: TA;
  Q: array[0..3] of TQ;
  A: TA;
begin
  WriteLn('body ', C.X, D.X, Q[0].Z, A.X);
end;

procedure OwnInitializeRaising;
var
  C: TA;
  R: TROwn;
  A: TA;
begin
  WriteLn('body ', C.X, R.A.X, A.X);
end;

procedure ArrayOfRecordsRaising;
var
  G: TG;
  C: TA;
  Arr: array[0..2] of TR2;
begin
  WriteLn('body ', C.X, Arr[0].A.X);
end;

procedure CountedBefore;
var
  S: string;
  I: IInterface;
  C: TA;
  B: TB;
begin
  S := 'x';
  I := TCounted.Create;
  WriteLn('body ', S, C.X);
end;

procedure CopiedParameter(P: TA);
var
  C: TA;
  B: TB;
begin
  WriteLn('body ', P.X, C.X);
end;

procedure CallCopiedParameter;
var
  P: TA;
begin
  WriteLn('calling');
  CopiedParameter(P);
end;

procedure TwoDimensions;
var
  C: TA;
  M: array[0..1, 0..2] of TQ;
begin
  WriteLn('body ', C.X, M[0, 0].Z);
end;

procedure RecordOfArray;
var
  C: TA;
  R: TRArr;
begin
  WriteLn('body ', C.X, R.A.X);
end;

procedure NestedRecord;
var
  C: TA;
  R: TNest;
begin
  WriteLn('body ', C.X, R.A.X);
end;

procedure ArrayOfOwnInitialize;
var
  C: TA;
  Arr: array[0..2] of TR3;
begin
  WriteLn('body ', C.X, Arr[0].A.X);
end;

procedure ArrayOfOwnFinalize;
var
  C: TA;
  Arr: array[0..2] of TR4;
begin
  WriteLn('body ', C.X, Arr[0].A.X);
end;

procedure ArrayOfRecordsOfArrays;
var
  C: TA;
  Arr: array[0..1] of TRArr;
begin
  WriteLn('body ', C.X, Arr[0].A.X);
end;

procedure OwnInitializeOfArray;
var
  C: TA;
  R: TROwnArr;
begin
  WriteLn('body ', C.X, R.A.X);
end;

procedure ArrayOfArrayRecords;
var
  C: TA;
  Arr: array[0..2] of TRArrIn;
begin
  WriteLn('body ', C.X, Arr[0].Arr[0].Z);
end;

procedure FinalizeAloneAfter;
var
  C: TA;
  B: TB;
  G: TG;
begin
  WriteLn('body ', C.X);
end;

procedure FinalizeAloneAround;
var
  F: TG;
  C: TA;
  G: TG;
  Q: TQ;
  H: TG;
begin
  WriteLn('body ', C.X, Q.Z);
end;

procedure BigArray;
var
  C: TA;
  Q: array[0..19] of TQ;
  A: TA;
begin
  WriteLn('body ', C.X, Q[0].Z, A.X);
end;

procedure NotRaising;
var
  C: TA;
  G: TG;
  Q: TQ;
  A: TA;
begin
  WriteLn('body ', C.X, Q.Z, A.X);
end;

procedure NewRecord;
var
  P: PR;
begin
  New(P);
  WriteLn('made ', P <> nil);
end;

procedure NewRecordOfArray;
var
  P: PRArr;
begin
  New(P);
  WriteLn('made ', P <> nil);
end;

procedure THolder.Run;
var
  C: TA;
  Q: TQ;
begin
  WriteLn('body ', C.X, Q.Z);
end;

procedure TakeArray(out A: TQ4);
begin
  WriteLn('TakeArray body');
end;

procedure TakeRecord(out R: TR2);
begin
  WriteLn('TakeRecord body');
end;

procedure OutArray;
var
  A: TQ4;
begin
  WriteLn('body ', A[0].Z);
  TakeArray(A);
end;

procedure OutRecord;
var
  R: TR2;
begin
  WriteLn('body ', R.A.X);
  TakeRecord(R);
end;

function ArrTotal(const R: TRArr): Integer;
begin
  Result := R.A.X + R.Arr[0].Z;
end;

procedure ConstructorTemporary;
var
  K: Integer;
begin
  K := ArrTotal(TRArr.Create(1));
  WriteLn('total ', K);
end;

procedure Call(const Name: string; K, At: Integer);
var
  H: THolder;
begin
  WriteLn('-- ', Name);
  RaiseAt := At;
  try
    case K of
      1: RecordRaising;
      2: ArrayRaising;
      3: OwnInitializeRaising;
      4: ArrayOfRecordsRaising;
      5: CountedBefore;
      6: CallCopiedParameter;
      7: TwoDimensions;
      8: RecordOfArray;
      9: NestedRecord;
      10: ArrayOfOwnInitialize;
      11: ArrayOfOwnFinalize;
      12: ArrayOfRecordsOfArrays;
      13: OwnInitializeOfArray;
      14: ArrayOfArrayRecords;
      15: FinalizeAloneAfter;
      16: FinalizeAloneAround;
      17: BigArray;
      18: NotRaising;
      19: NewRecord;
      20: NewRecordOfArray;
      21:
        begin
          H := THolder.Create;
          try
            H.Run;
          finally
            H.Free;
          end;
        end;
      22: OutArray;
      23: OutRecord;
      24: ConstructorTemporary;
    end;
    WriteLn('returned');
  except
    on E: Exception do
      WriteLn('caught ', E.ClassName, ': ', E.Message);
  end;
end;

begin
  Call('C, R raising, A', 1, 0);
  Call('C, D, a static array, its third raising, A', 2, 3);
  Call('C, a record with its own Initialize raising, A', 3, 0);
  Call('Finalize alone, C, a static array of records, the second''s Q raising', 4, 2);
  Call('a string, an interface, C, B raising', 5, 0);
  Call('a value parameter copied, C, B raising', 6, 0);
  Call('C, a two-dimensional static array, its fifth raising', 7, 5);
  Call('C, a record of a static array, its third raising', 8, 3);
  Call('C, a record of a record raising', 9, 0);
  Call('C, a static array of records with their own Initialize, the second''s Q raising', 10, 2);
  Call('C, a static array of records with their own Finalize, the second''s Q raising', 11, 2);
  Call('C, a static array of records of static arrays, the sixth Q raising', 12, 6);
  Call('C, a record with its own Initialize, of a static array, its third raising', 13, 3);
  Call('C, a static array of records of static arrays of 2, the fourth Q raising', 14, 4);
  Call('C, B raising, Finalize alone', 15, 0);
  Call('Finalize alone, C, Finalize alone, Q raising, Finalize alone', 16, 1);
  Call('C, a static array of 20, its eighteenth raising, A', 17, 18);
  Call('nothing raising', 18, 100);
  Call('New of a record raising', 19, 0);
  Call('New of a record of a static array, its third raising', 20, 3);
  Call('a method''s locals, Q raising', 21, 1);
  Call('an out parameter''s static array, its third raising', 22, 7);
  Call('an out parameter''s record, its Q raising', 23, 2);
  Call('a record constructor''s temporary, its third raising', 24, 3);
  WriteLn('-- end');
end.

(* Output:
-- C, R raising, A
Init A1
Init A2
TB.Initialize raises
Fin A1
caught Exception: boom
-- C, D, a static array, its third raising, A
Init A3
Init A4
Init Q5
Init Q6
Init Q7 raises
Fin Q6
Fin Q5
Fin A4
Fin A3
caught Exception: boomQ
-- C, a record with its own Initialize raising, A
Init A8
Init A9
TB.Initialize raises
Fin A8
caught Exception: boom
-- Finalize alone, C, a static array of records, the second's Q raising
Init A10
Init A11
Init Q12
Init A13
Init Q14 raises
Fin Q12
Fin A11
Fin A10
TG.Finalize
caught Exception: boomQ
-- a string, an interface, C, B raising
Init A15
TB.Initialize raises
Fin A15
caught Exception: boom
-- a value parameter copied, C, B raising
Init A16
calling
Init A17
Init A18
TB.Initialize raises
Fin A18
Fin A16
Fin A16
caught Exception: boom
-- C, a two-dimensional static array, its fifth raising
Init A19
Init Q20
Init Q21
Init Q22
Init Q23
Init Q24 raises
Fin Q23
Fin Q22
Fin Q21
Fin Q20
Fin A19
caught Exception: boomQ
-- C, a record of a static array, its third raising
Init A25
Init A26
Init Q27
Init Q28
Init Q29 raises
Fin Q28
Fin Q27
Fin A25
caught Exception: boomQ
-- C, a record of a record raising
Init A30
Init A31
Init A32
TB.Initialize raises
Fin A30
caught Exception: boom
-- C, a static array of records with their own Initialize, the second's Q raising
Init A33
Init A34
Init Q35
TR3.Initialize 34
Init A36
Init Q37 raises
TR3.Finalize 34
Fin Q35
Fin A34
Fin A33
caught Exception: boomQ
-- C, a static array of records with their own Finalize, the second's Q raising
Init A38
Init A39
Init Q40
Init A41
Init Q42 raises
TR4.Finalize 39
Fin Q40
Fin A39
Fin A38
caught Exception: boomQ
-- C, a static array of records of static arrays, the sixth Q raising
Init A43
Init A44
Init Q45
Init Q46
Init Q47
Init Q48
Init A49
Init Q50
Init Q51 raises
Fin Q50
Fin Q45
Fin Q46
Fin Q47
Fin Q48
Fin A44
Fin A43
caught Exception: boomQ
-- C, a record with its own Initialize, of a static array, its third raising
Init A52
Init A53
Init Q54
Init Q55
Init Q56 raises
Fin Q55
Fin Q54
Fin A52
caught Exception: boomQ
-- C, a static array of records of static arrays of 2, the fourth Q raising
Init A57
Init Q58
Init Q59
Init Q60
Init Q61 raises
Fin Q60
Fin Q58
Fin Q59
Fin A57
caught Exception: boomQ
-- C, B raising, Finalize alone
Init A62
TB.Initialize raises
Fin A62
caught Exception: boom
-- Finalize alone, C, Finalize alone, Q raising, Finalize alone
Init A63
Init Q64 raises
TG.Finalize
Fin A63
TG.Finalize
caught Exception: boomQ
-- C, a static array of 20, its eighteenth raising, A
Init A65
Init Q66
Init Q67
Init Q68
Init Q69
Init Q70
Init Q71
Init Q72
Init Q73
Init Q74
Init Q75
Init Q76
Init Q77
Init Q78
Init Q79
Init Q80
Init Q81
Init Q82
Init Q83 raises
Fin Q82
Fin Q81
Fin Q80
Fin Q79
Fin Q78
Fin Q77
Fin Q76
Fin Q75
Fin Q74
Fin Q73
Fin Q72
Fin Q71
Fin Q70
Fin Q69
Fin Q68
Fin Q67
Fin Q66
Fin A65
caught Exception: boomQ
-- nothing raising
Init A84
Init Q85
Init A86
body 848586
Fin A86
Fin Q85
TG.Finalize
Fin A84
returned
-- New of a record raising
Init A87
TB.Initialize raises
caught Exception: boom
-- New of a record of a static array, its third raising
Init A88
Init Q89
Init Q90
Init Q91 raises
Fin Q90
Fin Q89
caught Exception: boomQ
-- a method's locals, Q raising
Init A92
Init Q93 raises
Fin A92
caught Exception: boomQ
-- an out parameter's static array, its third raising
Init Q94
Init Q95
Init Q96
Init Q97
body 94
Fin Q94
Fin Q95
Fin Q96
Fin Q97
Init Q98
Init Q99
Init Q100 raises
Fin Q99
Fin Q98
Fin Q98
Fin Q99
Fin Q100
Fin Q97
caught Exception: boomQ
-- an out parameter's record, its Q raising
Init A101
Init Q102
body 101
Fin Q102
Fin A101
Init A103
Init Q104 raises
Fin Q104
Fin A103
caught Exception: boomQ
-- a record constructor's temporary, its third raising
Init A105
Init Q106
Init Q107
Init Q108 raises
Fin Q107
Fin Q106
caught Exception: boomQ
-- end
*)
