program ManagedRecords;
{ Delphi 10.4's custom managed records: Initialize when a variable of one comes to be (a global before the main block, a
  local when its routine starts), Finalize when it ends (a local's however its routine ends, Exit included, the locals in
  the reverse of their order; a global's after the main block), Assign when one is assigned another. A record whose fields
  are managed initializes, finalizes and assigns them field by field, as a static array of them does element by element,
  finalizing them from the first, as dcc64 37.0's does (TO-DO-PAS "Native Pascal: Managed Global Records Finalized in
  Declaration Order"); a record with Initialize alone starts with what it sets. }
type
  TTracked = record
    Value: Integer;
    Name: string;
    class operator Initialize(out Dest: TTracked);
    class operator Finalize(var Dest: TTracked);
    class operator Assign(var Dest: TTracked; const [ref] Src: TTracked);
    procedure Rename(const S: string);
  end;

  TPair = record
    Left, Right: TTracked;
    Count: Integer;
  end;

  TDefaulted = record
    N: Integer;
    class operator Initialize(out Dest: TDefaulted);
  end;

var
  Serial: Integer;
  Global: TTracked;

class operator TTracked.Initialize(out Dest: TTracked);
begin
  Inc(Serial);
  Dest.Value := Serial;
  Dest.Name := 'new';
  WriteLn('init ', Dest.Value);
end;

class operator TTracked.Finalize(var Dest: TTracked);
begin
  WriteLn('final ', Dest.Value, ' ', Dest.Name);
end;

class operator TTracked.Assign(var Dest: TTracked; const [ref] Src: TTracked);
begin
  WriteLn('assign ', Src.Value, ' to ', Dest.Value);
  Dest.Name := Src.Name + '*';
end;

procedure TTracked.Rename(const S: string);
begin
  Name := S;
end;

class operator TDefaulted.Initialize(out Dest: TDefaulted);
begin
  Dest.N := 42;
end;

procedure Locals;
var
  A, B: TTracked;
begin
  B.Rename('b');
  WriteLn('locals ', A.Value, ' ', B.Value);
  A := B;
  WriteLn('after ', A.Value, ' ', A.Name);
end;

procedure Leave(Early: Boolean);
var
  C: TTracked;
begin
  if Early then
  begin
    WriteLn('leaving ', C.Value);
    Exit;
  end;
  WriteLn('staying ', C.Value);
end;

procedure Pairs;
var
  P, Q: TPair;
begin
  P.Count := 7;
  P.Left.Rename('l');
  Q := P;
  WriteLn('pair ', Q.Count, ' ', Q.Left.Name, ' ', Q.Right.Name);
end;

procedure Arrays;
var
  Items: array[1..2] of TTracked;
  D: TDefaulted;
begin
  WriteLn('items ', Items[1].Value, ' ', Items[2].Value, ' ', D.N);
end;

begin
  WriteLn('main ', Global.Value);
  Locals;
  Leave(True);
  Leave(False);
  Pairs;
  Arrays;
  WriteLn('end');
end.

(* Output:
init 1
main 1
init 2
init 3
locals 2 3
assign 3 to 2
after 2 b*
final 3 b
final 2 b*
init 4
leaving 4
final 4 new
init 5
staying 5
final 5 new
init 6
init 7
init 8
init 9
assign 6 to 8
assign 7 to 9
pair 7 l* new*
final 9 new*
final 8 l*
final 7 new
final 6 l
init 10
init 11
items 10 11 42
final 10 new
final 11 new
end
final 1 new
*)
