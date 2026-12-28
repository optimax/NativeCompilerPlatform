program InterfacedRefCount;
{ A TInterfacedObject's RefCount as dcc64 37.0 gives it (TO-DO-PAS "Native Pascal: A TInterfacedObject's RefCount Below
  Zero, as dcc64"): its count without the top bit, so that a count below 0 reads as a large one (-1 as 2147483647) and
  Low(Integer) as 0: a count taken below 0 by a constructor called on the object while an interface holds it (its
  AfterConstruction taking 1 again) and that interface then released, and counts a descendant sets. Written for these
  checks; dcc64 37.0's output at -O0 and -O2. }
{$APPTYPE CONSOLE}
uses
  System.SysUtils;

type
  TCounted = class(TInterfacedObject)
    destructor Destroy; override;
    procedure SetCount(N: Integer);
  end;

destructor TCounted.Destroy;
begin
  WriteLn('Destroy');
  inherited;
end;

procedure TCounted.SetCount(N: Integer);
begin
  FRefCount := N;
end;

const
  Counts: array[0..7] of Integer = (-1, -2, 0, 1, 2, Low(Integer), Low(Integer) + 1, High(Integer));

var
  C: TCounted;
  I: IInterface;
  K: Integer;
begin
  C := TCounted.Create;
  WriteLn('made ', C.RefCount);
  I := C;
  WriteLn('held ', C.RefCount);
  C.Create;
  WriteLn('created again ', C.RefCount);
  I := nil;
  WriteLn('released ', C.RefCount);
  for K := Low(Counts) to High(Counts) do
  begin
    C.SetCount(Counts[K]);
    WriteLn(Counts[K], ' ', C.RefCount);
  end;
  C.SetCount(0);
  C.Free;
  WriteLn('-- end');
end.

(* Output:
made 0
held 1
created again 0
released 2147483647
-1 2147483647
-2 2147483646
0 0
1 1
2 2
-2147483648 0
-2147483647 1
2147483647 2147483647
Destroy
-- end
*)
