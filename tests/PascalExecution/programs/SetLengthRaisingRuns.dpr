program SetLengthRaisingRuns;
{ A SetLength whose new element's Initialize raises, of a static array element type and of several dimensions (TO-DO-PAS
  "Native Pascal: A Raising SetLength's Static Array Elements and Its Several Dimensions Ended as dcc64" and "Native
  Pascal: A Raising SetLength of One Dimension, Its Old Records Finalized?", the user's answer (b)). Of a static array
  element type (a pair, a grid, a nest of pairs, pairs of records), the elements added are begun as one run of their
  innermost elements: where one raises, its own parts begun are finalized (a record's fields before the raising one, none
  of a record that declares its own Initialize), then the innermost elements of the run begun before it, from the first,
  each as a whole, whatever element they are in, and for an array that nothing else held, resized in place (Pairs,
  PairsFirst), the old innermost elements it held before, from the first, leaving the variable nil (where dcc64 37.0
  leaves the old elements unfinalized); a record holding a static array is no run, its raising element's own elements
  finalized before the elements added before it. Of several dimensions, where an array's SetLength raises, what that
  SetLength began is finalized as of one dimension, then the variable's array is ended as the exception leaves, before
  the handler: each of its arrays released, the first first, those it kept and those it set before the raising one alike,
  and the variable is left nil where it held no array or a shared one, the other holders keeping theirs. Where the
  variable's array was its own, dcc64 leaves it holding no array a program may read; the program writes nil over it
  (PPointer(@D)^ := nil) so that dcc64 does not end it again, where npas's variable is nil already. Init and Fin are the
  operators, with the record's serial number; the countdown RaiseAt names the Initialize that raises. Written for these
  checks; npas's output at -O0 and -O2. }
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

  TPair = array[0..1] of TA;
  TGrid = array[0..1, 0..1] of TA;
  TNest = array[0..1] of TPair;

  TR = record
    A: TA;
    B: TB;
  end;
  TRPair = array[0..1] of TR;

  TRP = record
    P: array[0..1] of TA;
  end;

  TQ = record
    A: TA;
    B: TB;
    class operator Initialize(out D: TQ);
    class operator Finalize(var D: TQ);
  end;
  TQPair = array[0..1] of TQ;

  TSA = record
    S: string;
    A: TA;
  end;
  TSATriple = array[0..2] of TSA;

  TRow = array of TA;
  TPairRow = array of TPair;

class operator TA.Initialize(out D: TA);
begin
  Inc(Serial);
  D.X := Serial;
  Dec(RaiseAt);
  if RaiseAt = 0 then
  begin
    WriteLn('Init A', D.X, ' raises');
    raise Exception.Create('boomA');
  end;
  WriteLn('Init A', D.X);
end;

class operator TA.Finalize(var D: TA);
begin
  WriteLn('Fin A', D.X);
end;

class operator TB.Initialize(out D: TB);
begin
  Inc(Serial);
  D.Y := Serial;
  Dec(RaiseAt);
  if RaiseAt = 0 then
  begin
    WriteLn('Init B', D.Y, ' raises');
    raise Exception.Create('boomB');
  end;
  WriteLn('Init B', D.Y);
end;

class operator TB.Finalize(var D: TB);
begin
  WriteLn('Fin B', D.Y);
end;

class operator TQ.Initialize(out D: TQ);
begin
  WriteLn('Init Q');
end;

class operator TQ.Finalize(var D: TQ);
begin
  WriteLn('Fin Q');
end;

procedure Pairs;
var
  D: array of TPair;
begin
  WriteLn('-- pairs, 1 to 3, the third''s second raising');
  RaiseAt := 0;
  SetLength(D, 1);
  RaiseAt := 4;
  try
    SetLength(D, 3);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of Pairs');
end;

procedure PairsFirst;
var
  D: array of TPair;
begin
  WriteLn('-- pairs, 1 to 3, the third''s first raising');
  RaiseAt := 0;
  SetLength(D, 1);
  RaiseAt := 3;
  try
    SetLength(D, 3);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of PairsFirst');
end;

procedure PairsShared;
var
  D, E: array of TPair;
begin
  WriteLn('-- pairs shared, 1 to 3, the third''s second raising');
  RaiseAt := 0;
  SetLength(D, 1);
  E := D;
  RaiseAt := 4;
  try
    SetLength(D, 3);
  except
    on Ex: Exception do WriteLn('caught ', Ex.Message);
  end;
  WriteLn('D ', Length(D), ' E ', Length(E));
  E := nil;
  WriteLn('end of PairsShared');
end;

procedure PairsNil;
var
  D: array of TPair;
begin
  WriteLn('-- pairs nil, 0 to 2, the second''s second raising');
  RaiseAt := 4;
  try
    SetLength(D, 2);
  except
    on Ex: Exception do WriteLn('caught ', Ex.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of PairsNil');
end;

procedure Grids;
var
  D: array of TGrid;
begin
  WriteLn('-- grids, 0 to 2, the second''s third raising');
  RaiseAt := 7;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of Grids');
end;

procedure Nests;
var
  D: array of TNest;
begin
  WriteLn('-- nests, 0 to 2, the second''s third raising');
  RaiseAt := 7;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of Nests');
end;

procedure RecordPairs;
var
  D: array of TRPair;
begin
  WriteLn('-- record pairs, 0 to 2, the second''s second''s B raising');
  RaiseAt := 8;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of RecordPairs');
end;

procedure RecordPairsA;
var
  D: array of TRPair;
begin
  WriteLn('-- record pairs, 0 to 2, the second''s second''s A raising');
  RaiseAt := 7;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of RecordPairsA');
end;

procedure RecordsOfPairs;
var
  D: array of TRP;
begin
  WriteLn('-- records of pairs, 0 to 2, the second''s second raising');
  RaiseAt := 4;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of RecordsOfPairs');
end;

procedure OwnPairs;
var
  D: array of TQPair;
begin
  WriteLn('-- pairs of records with Initialize, 0 to 2, the second''s second''s B raising');
  RaiseAt := 8;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of OwnPairs');
end;

procedure StringTriples;
var
  D: array of TSATriple;
begin
  WriteLn('-- triples of records holding a string, 0 to 2, the second''s second raising');
  RaiseAt := 5;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of StringTriples');
end;

procedure PairsNoneRaising;
var
  D: array of TPair;
begin
  WriteLn('-- pairs, none raising, 1 to 2, then to 1');
  RaiseAt := 0;
  SetLength(D, 1);
  SetLength(D, 2);
  SetLength(D, 1);
  WriteLn('end of PairsNoneRaising');
end;

procedure TwoByTwo;
var
  D: array of TRow;
begin
  WriteLn('-- nil, 2 by 2, the second array''s first raising');
  RaiseAt := 3;
  try
    SetLength(D, 2, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of TwoByTwo');
end;

procedure ThreeByTwo;
var
  D: array of TRow;
begin
  WriteLn('-- nil, 3 by 2, the third array''s second raising');
  RaiseAt := 6;
  try
    SetLength(D, 3, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of ThreeByTwo');
end;

procedure FirstRow;
var
  D: array of TRow;
begin
  WriteLn('-- nil, 2 by 2, the first array''s second raising, then set again');
  RaiseAt := 2;
  try
    SetLength(D, 2, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  RaiseAt := 0;
  SetLength(D, 1, 1);
  WriteLn('D ', Length(D), ' ', D[0][0].X);
  WriteLn('end of FirstRow');
end;

procedure KeptRow;
var
  D: array of TRow;
begin
  WriteLn('-- one row of 2, to 3 by 2, the third array''s first raising');
  RaiseAt := 0;
  SetLength(D, 1, 2);
  RaiseAt := 3;
  try
    SetLength(D, 3, 2);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of KeptRow');
end;

procedure GrownRow;
var
  D: array of TRow;
begin
  WriteLn('-- one row of 1, to 2 by 3, the second array''s third raising');
  RaiseAt := 0;
  SetLength(D, 1, 1);
  RaiseAt := 5;
  try
    SetLength(D, 2, 3);
  except
    on E: Exception do
    begin
      WriteLn('caught ', E.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('end of GrownRow');
end;

procedure ThreeDims;
var
  D: array of array of TRow;
begin
  WriteLn('-- nil, 2 by 2 by 2, [1][0][1] raising');
  RaiseAt := 6;
  try
    SetLength(D, 2, 2, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of ThreeDims');
end;

procedure ThreeDimsLate;
var
  D: array of array of TRow;
begin
  WriteLn('-- nil, 2 by 2 by 2, [1][1][0] raising');
  RaiseAt := 7;
  try
    SetLength(D, 2, 2, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of ThreeDimsLate');
end;

procedure SharedOuter;
var
  D, E: array of TRow;
begin
  WriteLn('-- 3 rows of 1 shared, to 3 by 2, the second row''s new one raising');
  RaiseAt := 0;
  SetLength(D, 3, 1);
  E := D;
  RaiseAt := 2;
  try
    SetLength(D, 3, 2);
  except
    on Ex: Exception do WriteLn('caught ', Ex.Message);
  end;
  WriteLn('D ', Length(D), ' E ', Length(E));
  E := nil;
  WriteLn('E released');
  WriteLn('end of SharedOuter');
end;

procedure SharedOuterNew;
var
  D, E: array of TRow;
begin
  WriteLn('-- 1 row of 1 shared, to 3 by 1, the third row raising');
  RaiseAt := 0;
  SetLength(D, 1, 1);
  E := D;
  RaiseAt := 2;
  try
    SetLength(D, 3, 1);
  except
    on Ex: Exception do WriteLn('caught ', Ex.Message);
  end;
  WriteLn('D ', Length(D), ' E ', Length(E));
  E := nil;
  WriteLn('E released');
  WriteLn('end of SharedOuterNew');
end;

procedure SharedRaisingRow;
var
  D: array of TRow;
  R: TRow;
begin
  WriteLn('-- 2 rows of 1, the second shared, to 2 by 2, the second row''s new one raising');
  RaiseAt := 0;
  SetLength(D, 2, 1);
  R := D[1];
  RaiseAt := 2;
  try
    SetLength(D, 2, 2);
  except
    on Ex: Exception do
    begin
      WriteLn('caught ', Ex.Message);
      PPointer(@D)^ := nil;
    end;
  end;
  WriteLn('R ', Length(R), ' ', R[0].X);
  R := nil;
  WriteLn('R released');
  WriteLn('end of SharedRaisingRow');
end;

procedure PairRows;
var
  D: array of TPairRow;
begin
  WriteLn('-- nil, 2 by 2 of pairs, [1][1][1] raising');
  RaiseAt := 8;
  try
    SetLength(D, 2, 2);
  except
    on Ex: Exception do WriteLn('caught ', Ex.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of PairRows');
end;

procedure RowsNoneRaising;
var
  D: array of TRow;
begin
  WriteLn('-- rows, none raising, 2 by 1, then 1 by 2');
  RaiseAt := 0;
  SetLength(D, 2, 1);
  SetLength(D, 1, 2);
  WriteLn('end of RowsNoneRaising');
end;

begin
  Pairs;
  PairsFirst;
  PairsShared;
  PairsNil;
  Grids;
  Nests;
  RecordPairs;
  RecordPairsA;
  RecordsOfPairs;
  OwnPairs;
  StringTriples;
  PairsNoneRaising;
  TwoByTwo;
  ThreeByTwo;
  FirstRow;
  KeptRow;
  GrownRow;
  ThreeDims;
  ThreeDimsLate;
  SharedOuter;
  SharedOuterNew;
  SharedRaisingRow;
  PairRows;
  RowsNoneRaising;
  WriteLn('-- end');
end.

(* Output:
-- pairs, 1 to 3, the third's second raising
Init A1
Init A2
Init A3
Init A4
Init A5
Init A6 raises
Fin A3
Fin A4
Fin A5
Fin A1
Fin A2
caught boomA
end of Pairs
-- pairs, 1 to 3, the third's first raising
Init A7
Init A8
Init A9
Init A10
Init A11 raises
Fin A9
Fin A10
Fin A7
Fin A8
caught boomA
end of PairsFirst
-- pairs shared, 1 to 3, the third's second raising
Init A12
Init A13
Init A14
Init A15
Init A16
Init A17 raises
Fin A14
Fin A15
Fin A16
caught boomA
D 0 E 1
Fin A12
Fin A13
end of PairsShared
-- pairs nil, 0 to 2, the second's second raising
Init A18
Init A19
Init A20
Init A21 raises
Fin A18
Fin A19
Fin A20
caught boomA
D 0
end of PairsNil
-- grids, 0 to 2, the second's third raising
Init A22
Init A23
Init A24
Init A25
Init A26
Init A27
Init A28 raises
Fin A22
Fin A23
Fin A24
Fin A25
Fin A26
Fin A27
caught boomA
end of Grids
-- nests, 0 to 2, the second's third raising
Init A29
Init A30
Init A31
Init A32
Init A33
Init A34
Init A35 raises
Fin A29
Fin A30
Fin A31
Fin A32
Fin A33
Fin A34
caught boomA
end of Nests
-- record pairs, 0 to 2, the second's second's B raising
Init A36
Init B37
Init A38
Init B39
Init A40
Init B41
Init A42
Init B43 raises
Fin A42
Fin B37
Fin A36
Fin B39
Fin A38
Fin B41
Fin A40
caught boomB
end of RecordPairs
-- record pairs, 0 to 2, the second's second's A raising
Init A44
Init B45
Init A46
Init B47
Init A48
Init B49
Init A50 raises
Fin B45
Fin A44
Fin B47
Fin A46
Fin B49
Fin A48
caught boomA
end of RecordPairsA
-- records of pairs, 0 to 2, the second's second raising
Init A51
Init A52
Init A53
Init A54 raises
Fin A53
Fin A51
Fin A52
caught boomA
end of RecordsOfPairs
-- pairs of records with Initialize, 0 to 2, the second's second's B raising
Init A55
Init B56
Init Q
Init A57
Init B58
Init Q
Init A59
Init B60
Init Q
Init A61
Init B62 raises
Fin Q
Fin B56
Fin A55
Fin Q
Fin B58
Fin A57
Fin Q
Fin B60
Fin A59
caught boomB
end of OwnPairs
-- triples of records holding a string, 0 to 2, the second's second raising
Init A63
Init A64
Init A65
Init A66
Init A67 raises
Fin A63
Fin A64
Fin A65
Fin A66
caught boomA
end of StringTriples
-- pairs, none raising, 1 to 2, then to 1
Init A68
Init A69
Init A70
Init A71
Fin A70
Fin A71
end of PairsNoneRaising
Fin A68
Fin A69
-- nil, 2 by 2, the second array's first raising
Init A72
Init A73
Init A74 raises
Fin A72
Fin A73
caught boomA
D 0
end of TwoByTwo
-- nil, 3 by 2, the third array's second raising
Init A75
Init A76
Init A77
Init A78
Init A79
Init A80 raises
Fin A79
Fin A75
Fin A76
Fin A77
Fin A78
caught boomA
D 0
end of ThreeByTwo
-- nil, 2 by 2, the first array's second raising, then set again
Init A81
Init A82 raises
Fin A81
caught boomA
D 0
Init A83
D 1 83
end of FirstRow
Fin A83
-- one row of 2, to 3 by 2, the third array's first raising
Init A84
Init A85
Init A86
Init A87
Init A88 raises
Fin A84
Fin A85
Fin A86
Fin A87
caught boomA
end of KeptRow
-- one row of 1, to 2 by 3, the second array's third raising
Init A89
Init A90
Init A91
Init A92
Init A93
Init A94 raises
Fin A92
Fin A93
Fin A89
Fin A90
Fin A91
caught boomA
end of GrownRow
-- nil, 2 by 2 by 2, [1][0][1] raising
Init A95
Init A96
Init A97
Init A98
Init A99
Init A100 raises
Fin A99
Fin A95
Fin A96
Fin A97
Fin A98
caught boomA
D 0
end of ThreeDims
-- nil, 2 by 2 by 2, [1][1][0] raising
Init A101
Init A102
Init A103
Init A104
Init A105
Init A106
Init A107 raises
Fin A105
Fin A106
Fin A101
Fin A102
Fin A103
Fin A104
caught boomA
D 0
end of ThreeDimsLate
-- 3 rows of 1 shared, to 3 by 2, the second row's new one raising
Init A108
Init A109
Init A110
Init A111
Init A112 raises
Fin A108
Fin A111
caught boomA
D 0 E 3
Fin A108
Fin A109
Fin A110
E released
end of SharedOuter
-- 1 row of 1 shared, to 3 by 1, the third row raising
Init A113
Init A114
Init A115 raises
Fin A113
Fin A114
caught boomA
D 0 E 1
Fin A113
E released
end of SharedOuterNew
-- 2 rows of 1, the second shared, to 2 by 2, the second row's new one raising
Init A116
Init A117
Init A118
Init A119 raises
Fin A116
Fin A118
caught boomA
R 1 117
Fin A117
R released
end of SharedRaisingRow
-- nil, 2 by 2 of pairs, [1][1][1] raising
Init A120
Init A121
Init A122
Init A123
Init A124
Init A125
Init A126
Init A127 raises
Fin A124
Fin A125
Fin A126
Fin A120
Fin A121
Fin A122
Fin A123
caught boomA
D 0
end of PairRows
-- rows, none raising, 2 by 1, then 1 by 2
Init A128
Init A129
Fin A129
Init A130
end of RowsNoneRaising
Fin A128
Fin A130
-- end
*)
