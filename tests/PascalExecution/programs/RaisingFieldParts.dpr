program RaisingFieldParts;
{ A class's field whose own initialization raises while its object is made, as dcc64 37.0 ends what of it was begun
  (TO-DO-PAS "Native Pascal: A Raising Field's Own Parts Ended as dcc64"): a record's fields begun before the raising one
  are finalized, from the last, each as a whole, at each depth, where the record declares no Initialize of its own; a
  static array's elements begun, each as a whole, from the first, of its innermost element type (a two-dimensional one's
  in one run), the loop of a large array's too; a record that declares its own Initialize ends none of its fields, nor a
  record of its, but its static arrays end their elements begun from the last; a record's own Finalize is not called on
  it. Then the fields of the class before the raising one, from the last (tests\PascalExecution' FieldInitializerRaises).
  Init and Fin are the operators, with the record's serial number; Q raises at the Initialize its countdown names.
  Written for these checks; dcc64 37.0's output at -O0 and -O2. }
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

  TF = record
    W: Integer;
    class operator Finalize(var D: TF);
  end;

  TCounted = class(TInterfacedObject)
    N: Integer;
    destructor Destroy; override;
  end;

  TI = record
    I: IInterface;
    class operator Initialize(out D: TI);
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
  end;

  TRF = record
    F: TF;
    S: string;
    B: TB;
  end;

  TRI = record
    I: TI;
    B: TB;
  end;

  TRFin = record
    A: TA;
    B: TB;
    class operator Finalize(var D: TRFin);
  end;

  TROwn = record
    A: TA;
    B: TB;
    class operator Initialize(out D: TROwn);
    class operator Finalize(var D: TROwn);
  end;

  TROwnN = record
    A: TA;
    N: TN2;
    class operator Initialize(out D: TROwnN);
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

  TRBig = record
    A: TA;
    Arr: array[0..19] of TQ;
  end;

  TROwnBig = record
    A: TA;
    Arr: array[0..19] of TQ;
    class operator Initialize(out D: TROwnBig);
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

class operator TF.Finalize(var D: TF);
begin
  WriteLn('TF.Finalize ', D.W);
end;

destructor TCounted.Destroy;
begin
  WriteLn('TCounted.Destroy ', N);
  inherited;
end;

class operator TI.Initialize(out D: TI);
var
  O: TCounted;
begin
  Inc(Serial);
  O := TCounted.Create;
  O.N := Serial;
  D.I := O;
  WriteLn('Init I', Serial);
end;

class operator TRFin.Finalize(var D: TRFin);
begin
  WriteLn('TRFin.Finalize');
end;

class operator TROwn.Initialize(out D: TROwn);
begin
  WriteLn('TROwn.Initialize');
end;

class operator TROwn.Finalize(var D: TROwn);
begin
  WriteLn('TROwn.Finalize');
end;

class operator TROwnN.Initialize(out D: TROwnN);
begin
  WriteLn('TROwnN.Initialize');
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

class operator TROwnBig.Initialize(out D: TROwnBig);
begin
  WriteLn('TROwnBig.Initialize');
end;

type
  CRecord = class
    P: TA;
    R: TR;
  end;
  CNested = class
    P: TA;
    R: TNest;
  end;
  CArray = class
    P: TA;
    Q: array[0..3] of TQ;
  end;
  CArrayOfRecords = class
    P: TA;
    Arr: array[0..2] of TR2;
  end;
  CRecordArray = class
    P: TA;
    R: TRArr;
  end;
  CCounted = class
    P: TA;
    R: TRF;
  end;
  CInterface = class
    P: TA;
    R: TRI;
  end;
  COwnFinalize = class
    P: TA;
    R: TRFin;
  end;
  COwn = class
    P: TA;
    R: TROwn;
  end;
  COwnNested = class
    P: TA;
    R: TROwnN;
  end;
  COwnArray = class
    P: TA;
    R: TROwnArr;
  end;
  CArrayOfOwn = class
    P: TA;
    Arr: array[0..2] of TR3;
  end;
  CArrayOfOwnFinalize = class
    P: TA;
    Arr: array[0..2] of TR4;
  end;
  CArrayOfArrays = class
    P: TA;
    Arr: array[0..2] of TRArrIn;
  end;
  CTwoDimensions = class
    P: TA;
    M: array[0..1, 0..2] of TQ;
  end;
  CBigArray = class
    P: TA;
    Q: array[0..19] of TQ;
  end;
  CBigRecord = class
    P: TA;
    R: TRBig;
  end;
  COwnBig = class
    P: TA;
    R: TROwnBig;
  end;
  CBigArrayOfRecords = class
    P: TA;
    Arr: array[0..17] of TR2;
  end;

procedure Make(const Name: string; K, At: Integer);
var
  O: TObject;
begin
  WriteLn('-- ', Name);
  O := nil;
  RaiseAt := At;
  try
    case K of
      1: O := CRecord.Create;
      2: O := CNested.Create;
      3: O := CArray.Create;
      4: O := CArrayOfRecords.Create;
      5: O := CRecordArray.Create;
      6: O := CCounted.Create;
      7: O := CInterface.Create;
      8: O := COwnFinalize.Create;
      9: O := COwn.Create;
      10: O := COwnNested.Create;
      11: O := COwnArray.Create;
      12: O := CArrayOfOwn.Create;
      13: O := CArrayOfOwnFinalize.Create;
      14: O := CArrayOfArrays.Create;
      15: O := CTwoDimensions.Create;
      16: O := CBigArray.Create;
      17: O := CBigRecord.Create;
      18: O := COwnBig.Create;
      19: O := CBigArrayOfRecords.Create;
    end;
    WriteLn('made');
  except
    on E: Exception do
      WriteLn('caught ', E.ClassName, ': ', E.Message);
  end;
  WriteLn('assigned ', O <> nil);
end;

begin
  Make('a record: A, B raising, C', 1, 0);
  Make('a record of a record', 2, 0);
  Make('a static array, its third raising', 3, 3);
  Make('a static array of records, the second''s Q raising', 4, 2);
  Make('a record of a static array, its third raising', 5, 3);
  Make('a record: a Finalize alone, a string, B raising', 6, 0);
  Make('a record: an interface, B raising', 7, 0);
  Make('a record with its own Finalize', 8, 0);
  Make('a record with its own Initialize', 9, 0);
  Make('a record with its own Initialize, of a record', 10, 0);
  Make('a record with its own Initialize, of a static array, its third raising', 11, 3);
  Make('a static array of records with their own Initialize, the second''s Q raising', 12, 2);
  Make('a static array of records with their own Finalize, the second''s Q raising', 13, 2);
  Make('a static array of records of static arrays, the fourth Q raising', 14, 4);
  Make('a two-dimensional static array, its fifth raising', 15, 5);
  Make('a static array of 20, its eighteenth raising', 16, 18);
  Make('a record of a static array of 20, its fourth raising', 17, 4);
  Make('a record with its own Initialize, of a static array of 20, its fourth raising', 18, 4);
  Make('a static array of 18 records, the seventeenth''s Q raising', 19, 17);
  WriteLn('-- end');
end.

(* Output:
-- a record: A, B raising, C
Init A1
Init A2
TB.Initialize raises
Fin A2
Fin A1
caught Exception: boom
assigned FALSE
-- a record of a record
Init A3
Init A4
Init A5
TB.Initialize raises
Fin A5
Fin A4
Fin A3
caught Exception: boom
assigned FALSE
-- a static array, its third raising
Init A6
Init Q7
Init Q8
Init Q9 raises
Fin Q7
Fin Q8
Fin A6
caught Exception: boomQ
assigned FALSE
-- a static array of records, the second's Q raising
Init A10
Init A11
Init Q12
Init A13
Init Q14 raises
Fin A13
Fin Q12
Fin A11
Fin A10
caught Exception: boomQ
assigned FALSE
-- a record of a static array, its third raising
Init A15
Init A16
Init Q17
Init Q18
Init Q19 raises
Fin Q17
Fin Q18
Fin A16
Fin A15
caught Exception: boomQ
assigned FALSE
-- a record: a Finalize alone, a string, B raising
Init A20
TB.Initialize raises
TF.Finalize 0
Fin A20
caught Exception: boom
assigned FALSE
-- a record: an interface, B raising
Init A21
Init I22
TB.Initialize raises
TCounted.Destroy 22
Fin A21
caught Exception: boom
assigned FALSE
-- a record with its own Finalize
Init A23
Init A24
TB.Initialize raises
Fin A24
Fin A23
caught Exception: boom
assigned FALSE
-- a record with its own Initialize
Init A25
Init A26
TB.Initialize raises
Fin A25
caught Exception: boom
assigned FALSE
-- a record with its own Initialize, of a record
Init A27
Init A28
Init A29
TB.Initialize raises
Fin A27
caught Exception: boom
assigned FALSE
-- a record with its own Initialize, of a static array, its third raising
Init A30
Init A31
Init Q32
Init Q33
Init Q34 raises
Fin Q33
Fin Q32
Fin A30
caught Exception: boomQ
assigned FALSE
-- a static array of records with their own Initialize, the second's Q raising
Init A35
Init A36
Init Q37
TR3.Initialize 36
Init A38
Init Q39 raises
TR3.Finalize 36
Fin Q37
Fin A36
Fin A35
caught Exception: boomQ
assigned FALSE
-- a static array of records with their own Finalize, the second's Q raising
Init A40
Init A41
Init Q42
Init A43
Init Q44 raises
Fin A43
TR4.Finalize 41
Fin Q42
Fin A41
Fin A40
caught Exception: boomQ
assigned FALSE
-- a static array of records of static arrays, the fourth Q raising
Init A45
Init Q46
Init Q47
Init Q48
Init Q49 raises
Fin Q48
Fin Q46
Fin Q47
Fin A45
caught Exception: boomQ
assigned FALSE
-- a two-dimensional static array, its fifth raising
Init A50
Init Q51
Init Q52
Init Q53
Init Q54
Init Q55 raises
Fin Q51
Fin Q52
Fin Q53
Fin Q54
Fin A50
caught Exception: boomQ
assigned FALSE
-- a static array of 20, its eighteenth raising
Init A56
Init Q57
Init Q58
Init Q59
Init Q60
Init Q61
Init Q62
Init Q63
Init Q64
Init Q65
Init Q66
Init Q67
Init Q68
Init Q69
Init Q70
Init Q71
Init Q72
Init Q73
Init Q74 raises
Fin Q57
Fin Q58
Fin Q59
Fin Q60
Fin Q61
Fin Q62
Fin Q63
Fin Q64
Fin Q65
Fin Q66
Fin Q67
Fin Q68
Fin Q69
Fin Q70
Fin Q71
Fin Q72
Fin Q73
Fin A56
caught Exception: boomQ
assigned FALSE
-- a record of a static array of 20, its fourth raising
Init A75
Init A76
Init Q77
Init Q78
Init Q79
Init Q80 raises
Fin Q77
Fin Q78
Fin Q79
Fin A76
Fin A75
caught Exception: boomQ
assigned FALSE
-- a record with its own Initialize, of a static array of 20, its fourth raising
Init A81
Init A82
Init Q83
Init Q84
Init Q85
Init Q86 raises
Fin Q85
Fin Q84
Fin Q83
Fin A81
caught Exception: boomQ
assigned FALSE
-- a static array of 18 records, the seventeenth's Q raising
Init A87
Init A88
Init Q89
Init A90
Init Q91
Init A92
Init Q93
Init A94
Init Q95
Init A96
Init Q97
Init A98
Init Q99
Init A100
Init Q101
Init A102
Init Q103
Init A104
Init Q105
Init A106
Init Q107
Init A108
Init Q109
Init A110
Init Q111
Init A112
Init Q113
Init A114
Init Q115
Init A116
Init Q117
Init A118
Init Q119
Init A120
Init Q121 raises
Fin A120
Fin Q89
Fin A88
Fin Q91
Fin A90
Fin Q93
Fin A92
Fin Q95
Fin A94
Fin Q97
Fin A96
Fin Q99
Fin A98
Fin Q101
Fin A100
Fin Q103
Fin A102
Fin Q105
Fin A104
Fin Q107
Fin A106
Fin Q109
Fin A108
Fin Q111
Fin A110
Fin Q113
Fin A112
Fin Q115
Fin A114
Fin Q117
Fin A116
Fin Q119
Fin A118
Fin A87
caught Exception: boomQ
assigned FALSE
-- end
*)
