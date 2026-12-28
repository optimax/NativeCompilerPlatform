program UntypedProceduralTypecasts;
{ T(Ptr^) of an untyped pointer to a procedural type, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: A Typecast of an
  Untyped Pointer's Dereference to a Procedural Type"): the procedural variable where the pointer points, read and written,
  of a plain procedural type, a method pointer and a reference to type; called with and without parentheses and as a
  statement, given to a variable, to Assigned and to a parameter, assigned a routine, a method and an anonymous method; a
  variable's, a field's, an element's and a parameter's, the pointer kept in a record and passed to a routine. A typecast
  to a procedural type as a statement is its call without arguments, a parameter's default given, of a Pointer, a
  procedural value of the type and a function's, its result dropped (TProc0(Code);, TNotify(N);, TFunc0(F);). }
type
  TProc0 = procedure;
  TFunc1 = function(X: Integer): Integer;
  TRef0 = reference to procedure;
  TRefF1 = reference to function(X: Integer): Integer;
  TNotify = procedure of object;
  TFunc0 = function: Integer;
  TProcD = procedure(X: Integer = 1);
  TFoo = class
    Name: string;
    procedure Click;
  end;
  THolder = record
    Count: Integer;
    Proc: TProc0;
    Slot: Pointer;
  end;

procedure TFoo.Click; begin WriteLn('Click ', Name) end;
procedure Show; begin WriteLn('Show') end;
procedure Other; begin WriteLn('Other') end;
function Twice(X: Integer): Integer; begin Result := X * 2 end;
function Thrice(X: Integer): Integer; begin Result := X * 3 end;
function Seven: Integer; begin WriteLn('Seven'); Result := 7 end;
procedure ShowX(X: Integer = 1); begin WriteLn('ShowX ', X) end;

procedure CallAt(At: Pointer);
begin
  TProc0(At^)();
end;

procedure SetAt(At: Pointer; P: TProc0);
begin
  TProc0(At^) := P;
end;

procedure Run(P: TProc0);
begin
  P;
end;

procedure ThroughParameter(Q: TProc0);
var
  At: Pointer;
begin
  At := @@Q;
  TProc0(At^);
end;

var
  P, Q: TProc0;
  F: TFunc1;
  R: TRef0;
  RF: TRefF1;
  N, M: TNotify;
  O, O2: TFoo;
  Ptr: Pointer;
  Arr: array[0..1] of TProc0;
  H: THolder;
  K: Integer;
  Code: Pointer;
  F0: TFunc0;
  PD: TProcD;

begin
  P := Show;
  Ptr := @@P;
  TProc0(Ptr^);
  TProc0(Ptr^)();
  Q := TProc0(Ptr^);
  Q;
  WriteLn(@Q = @Show, ' ', Assigned(TProc0(Ptr^)));
  Run(TProc0(Ptr^));
  TProc0(Ptr^) := Other;
  P;
  TProc0(Ptr^) := nil;
  WriteLn(Assigned(P), ' ', Assigned(TProc0(Ptr^)));
  F := Twice;
  Ptr := @@F;
  WriteLn(TFunc1(Ptr^)(21));
  TFunc1(Ptr^) := Thrice;
  WriteLn(F(5), ' ', TFunc1(Ptr^)(7));
  K := 4;
  R := procedure begin WriteLn('Anon ', K) end;
  Ptr := @R;
  TRef0(Ptr^)();
  WriteLn(Assigned(TRef0(Ptr^)));
  TRef0(Ptr^) := procedure begin WriteLn('Replaced') end;
  R();
  RF := function(X: Integer): Integer begin Result := X + K end;
  Ptr := @RF;
  WriteLn(TRefF1(Ptr^)(10));
  O := TFoo.Create;
  O.Name := 'O';
  O2 := TFoo.Create;
  O2.Name := 'O2';
  N := O.Click;
  Ptr := @@N;
  TNotify(Ptr^)();
  TNotify(Ptr^);
  M := TNotify(Ptr^);
  M;
  TNotify(Ptr^) := O2.Click;
  N;
  WriteLn(Assigned(TNotify(Ptr^)));
  Arr[0] := Show;
  Arr[1] := Other;
  Ptr := @@Arr[1];
  TProc0(Ptr^)();
  H.Proc := Show;
  H.Slot := @@H.Proc;
  TProc0(H.Slot^)();
  CallAt(@@Arr[0]);
  SetAt(@@Arr[0], Other);
  Arr[0];
  ThroughParameter(Show);
  Code := @Show;
  TProc0(Code);
  P := Other;
  TProc0(P);
  TNotify(N);
  F0 := Seven;
  TFunc0(F0);
  Ptr := @@F0;
  TFunc0(Ptr^);
  PD := ShowX;
  TProcD(PD);
  Code := @ShowX;
  TProcD(Code);
  O.Free;
  O2.Free;
end.

(* Output:
Show
Show
Show
TRUE TRUE
Show
Other
FALSE FALSE
42
15 21
Anon 4
TRUE
Replaced
14
Click O
Click O
Click O
Click O2
TRUE
Other
Show
Show
Other
Show
Show
Other
Click O2
Seven
Seven
ShowX 1
ShowX 1
*)
