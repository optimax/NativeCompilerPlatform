program UnusedManagedRecordLocals;

{$APPTYPE CONSOLE}

{ A routine's local nothing uses of a custom managed record (one that declares the class operator Initialize or Finalize),
  or of a record, a nested record or a static array holding one in place, which dcc64 37.0 initializes or finalizes and
  gives no H2164 (TO-DO-PAS "Native Pascal: H2164 for an Unused Local of a Custom Managed Record, as dcc64", its probes);
  H2164 of a dynamic array of one, of a record of Assign alone, of a record holding a string, of an Integer, and of the
  program's globals of these types. Written for these checks; the lines are dcc64 37.0's. }

type
  TA = record
    N: Integer;
    class operator Initialize(out Dest: TA);
  end;

  TF = record
    N: Integer;
    class operator Finalize(var Dest: TF);
  end;

  TB = record
    N: Integer;
    class operator Assign(var Dest: TB; const [ref] Src: TB);
  end;

  TR = record
    A: TA;
    K: Integer;
  end;

  TN = record
    R: TR;
  end;

  TS = record
    S: string;
  end;

class operator TA.Initialize(out Dest: TA);
begin
  Dest.N := 0;
end;

class operator TF.Finalize(var Dest: TF);
begin
end;

class operator TB.Assign(var Dest: TB; const [ref] Src: TB);
begin
end;

var
  G: TA;
  GK: array[0..1] of TA;

procedure Locals;
var
  A: TA;
  F: TF;
  R: TR;
  N: TN;
  Arr: array[0..1] of TA;
  AF: array[0..1, 0..2] of TF;
  D: array of TA;
  B: TB;
  S: TS;
  I: Integer;
begin
  var Z: TA;
end;

function Value: Integer;
var
  A: TA;
begin
  Result := 1;
end;

begin
  Locals;
  Value;
end.
