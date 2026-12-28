program SetLengthNegativeRaised;
{ A negative SetLength of a dynamic array with SysUtils (TO-DO-PAS "Native Pascal: A Negative SetLength of a Dynamic Array,
  Runtime Error 201 as dcc64"): ERangeError, the array kept, of a variable, a constant and the least Integer, of one and
  of several dimensions (a negative length reached after lengths above 0 only, before any is set), of records; the
  length 0 of a string. dcc64 37.0 prints the same. }
{$APPTYPE CONSOLE}
uses
  SysUtils;

type
  TRec = record
    S: string;
  end;

var
  D: array of Integer;
  M: array of array of Integer;
  C: array of array of array of Integer;
  R: array of TRec;
  S: string;
  N: Integer;

procedure Attempt(const What: string; Step: Integer);
begin
  try
    case Step of
      0: SetLength(D, N);
      1: SetLength(M, 2, N);
      2: SetLength(M, N, 2);
      3: SetLength(R, N);
      4: SetLength(D, -5);
      5: SetLength(D, Low(Integer));
      6: SetLength(M, 0, N);
      7: SetLength(C, 2, 0, N);
      8: SetLength(C, 2, 1, N);
    end;
    WriteLn(What, ': no error, ', Length(D), ' ', Length(M), ' ', Length(R), ' ', Length(C));
  except
    on E: Exception do WriteLn(What, ': ', E.ClassName, ', ', E.Message);
  end;
end;

begin
  N := -1;
  SetLength(D, 3);
  D[0] := 5;
  Attempt('D 3 to -1', 0);
  WriteLn('D after ', Length(D), ' ', D[0]);
  SetLength(D, 0);
  Attempt('D 0 to -1', 0);
  D := nil;
  Attempt('D nil to -1', 0);
  Attempt('M 2, -1', 1);
  WriteLn('M after ', Length(M));
  Attempt('M -1, 2', 2);
  Attempt('M 0, -1', 6);
  SetLength(R, 2);
  R[0].S := 'kept';
  Attempt('R -1', 3);
  WriteLn('R after ', Length(R), ' ', R[0].S);
  Attempt('D -5 constant', 4);
  Attempt('D Low(Integer)', 5);
  Attempt('C 2, 0, -1', 7);
  C := nil;
  Attempt('C 2, 1, -1', 8);
  WriteLn('C after ', Length(C));
  SetLength(S, N);
  WriteLn('string ', Length(S));
end.
(* Output:
D 3 to -1: ERangeError, Range check error
D after 3 5
D 0 to -1: ERangeError, Range check error
D nil to -1: ERangeError, Range check error
M 2, -1: ERangeError, Range check error
M after 0
M -1, 2: ERangeError, Range check error
M 0, -1: no error, 0 0 0 0
R -1: ERangeError, Range check error
R after 2 kept
D -5 constant: ERangeError, Range check error
D Low(Integer): ERangeError, Range check error
C 2, 0, -1: no error, 0 0 2 2
C 2, 1, -1: ERangeError, Range check error
C after 0
string 0
*)
