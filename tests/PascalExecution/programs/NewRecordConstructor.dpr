program NewRecordConstructor;
{ New of a pointer to a record type with the record's constructor's call (New(P, Create(1)), New(PC, Create(2))), as dcc64
  37.0 compiles it (TO-DO-PAS "Native Pascal: What dcc64 Reads After a System Routine's Extra Argument", its probes): the new
  record's managed fields begun, the constructor called on it, the pointer given the record after the constructor returns
  (nil in the constructor where it was nil before), not where the constructor raises. Written for these checks; dcc64
  37.0's output. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  PC = ^TC;
  TC = record
    X: Integer;
    S: string;
    constructor Create(A: Integer);
    constructor Fail(A: Integer);
  end;

var
  P, Q: PC;

constructor TC.Create(A: Integer);
begin
  WriteLn('Create ', A, ' P nil: ', P = nil, ' S before: "', S, '"');
  X := A;
  S := 'made' + IntToStr(A);
end;

constructor TC.Fail(A: Integer);
begin
  WriteLn('Fail ', A, ' P nil: ', P = nil);
  X := A;
  raise Exception.Create('failed');
end;

begin
  P := nil;
  New(P, Create(1));
  WriteLn(P^.X, ' ', P^.S);
  Q := New(PC, Create(2));
  WriteLn(Q^.X, ' ', Q^.S);
  Dispose(P);
  Dispose(Q);
  P := nil;
  try
    New(P, Fail(3));
  except
    on E: Exception do WriteLn('caught ', E.Message, ' P nil: ', P = nil);
  end;
  Q := nil;
  try
    Q := New(PC, Fail(4));
  except
    on E: Exception do WriteLn('caught ', E.Message, ' Q nil: ', Q = nil);
  end;
  WriteLn('done');
end.

(* Output:
Create 1 P nil: TRUE S before: ""
1 made1
Create 2 P nil: FALSE S before: ""
2 made2
Fail 3 P nil: TRUE
caught failed P nil: TRUE
Fail 4 P nil: TRUE
caught failed Q nil: TRUE
done
*)
