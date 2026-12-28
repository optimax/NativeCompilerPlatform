program SetLengthRaisingInitialize;
{ A SetLength whose new element's Initialize raises (TO-DO-PAS "Native Pascal: A SetLength Whose New Element's Initialize
  Raises, as dcc64" and "Native Pascal: A Raising SetLength of One Dimension, Its Old Records Finalized?", the user's
  answer (b)): the new elements begun before the raising one are finalized, each as a whole, from the first, after the
  raising element's own parts begun (a record's fields before the raising one); for an array that nothing else held,
  resized in place, the elements the variable held before are then finalized once, from the first, and the variable left
  nil (so nothing that was begun leaks, where dcc64 37.0 leaves the old elements unfinalized and the variable holding no
  array a program may read); a shared array's variable is left nil, its old array released, which its other holder keeps.
  A SetLength that raises nothing, growing or shrinking, initializes and finalizes as before. Init and Fin are the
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

  TR = record
    A: TA;
    B: TB;
  end;

  TS = record
    Name: string;
    A: TA;
  end;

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

procedure Unique;
var
  D: array of TA;
begin
  WriteLn('-- an array nothing else holds, 2 to 6, the fifth raising');
  RaiseAt := 0;
  SetLength(D, 2);
  RaiseAt := 3;
  try
    SetLength(D, 6);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of Unique');
end;

procedure FromNil;
var
  D: array of TA;
begin
  WriteLn('-- a nil array, 0 to 3, the second raising');
  RaiseAt := 2;
  try
    SetLength(D, 3);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('D ', Length(D));
  WriteLn('end of FromNil');
end;

procedure FirstRaises;
var
  D: array of TA;
begin
  WriteLn('-- 2 to 4, the first new one raising');
  RaiseAt := 0;
  SetLength(D, 2);
  RaiseAt := 1;
  try
    SetLength(D, 4);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of FirstRaises');
end;

procedure Shared;
var
  D, E: array of TA;
begin
  WriteLn('-- a shared array, 2 to 5, the fourth raising');
  RaiseAt := 0;
  SetLength(D, 2);
  E := D;
  RaiseAt := 2;
  try
    SetLength(D, 5);
  except
    on Ex: Exception do WriteLn('caught ', Ex.Message);
  end;
  WriteLn('D ', Length(D), ', E ', Length(E), ' ', E[0].X, ' ', E[1].X);
  E := nil;
  WriteLn('E released');
  WriteLn('end of Shared');
end;

procedure Records;
var
  D: array of TR;
begin
  WriteLn('-- records, 1 to 3, the third''s B raising');
  RaiseAt := 0;
  SetLength(D, 1);
  RaiseAt := 4;
  try
    SetLength(D, 3);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of Records');
end;

procedure WithStrings;
var
  D: array of TS;
begin
  WriteLn('-- records holding a string, 1 to 4, the fourth raising');
  RaiseAt := 0;
  SetLength(D, 1);
  D[0].Name := 'kept';
  RaiseAt := 3;
  try
    SetLength(D, 4);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  WriteLn('end of WithStrings');
end;

procedure NoneRaising;
var
  D: array of TA;
begin
  WriteLn('-- none raising, 1 to 3, then to 1');
  RaiseAt := 0;
  SetLength(D, 1);
  SetLength(D, 3);
  SetLength(D, 1);
  WriteLn('end of NoneRaising');
end;

procedure Again;
var
  D: array of TA;
begin
  WriteLn('-- a nil array raising, then set again');
  RaiseAt := 2;
  try
    SetLength(D, 2);
  except
    on E: Exception do WriteLn('caught ', E.Message);
  end;
  RaiseAt := 0;
  SetLength(D, 2);
  WriteLn('D ', Length(D), ' ', D[0].X, ' ', D[1].X);
  WriteLn('end of Again');
end;

begin
  Unique;
  FromNil;
  FirstRaises;
  Shared;
  Records;
  WithStrings;
  NoneRaising;
  Again;
  WriteLn('-- end');
end.

(* Output:
-- an array nothing else holds, 2 to 6, the fifth raising
Init A1
Init A2
Init A3
Init A4
Init A5 raises
Fin A3
Fin A4
Fin A1
Fin A2
caught boomA
end of Unique
-- a nil array, 0 to 3, the second raising
Init A6
Init A7 raises
Fin A6
caught boomA
D 0
end of FromNil
-- 2 to 4, the first new one raising
Init A8
Init A9
Init A10 raises
Fin A8
Fin A9
caught boomA
end of FirstRaises
-- a shared array, 2 to 5, the fourth raising
Init A11
Init A12
Init A13
Init A14 raises
Fin A13
caught boomA
D 0, E 2 11 12
Fin A11
Fin A12
E released
end of Shared
-- records, 1 to 3, the third's B raising
Init A15
Init B16
Init A17
Init B18
Init A19
Init B20 raises
Fin A19
Fin B18
Fin A17
Fin B16
Fin A15
caught boomB
end of Records
-- records holding a string, 1 to 4, the fourth raising
Init A21
Init A22
Init A23
Init A24 raises
Fin A22
Fin A23
Fin A21
caught boomA
end of WithStrings
-- none raising, 1 to 3, then to 1
Init A25
Init A26
Init A27
Fin A26
Fin A27
end of NoneRaising
Fin A25
-- a nil array raising, then set again
Init A28
Init A29 raises
Fin A28
caught boomA
Init A30
Init A31
D 2 30 31
end of Again
Fin A30
Fin A31
-- end
*)
