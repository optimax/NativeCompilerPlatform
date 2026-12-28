program ProceduralAddressesGiven;
{ P := @Q of a plain procedural value, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: @Q of a Plain Procedural Variable
  Given to Another"): @Q is the code Q holds, its routine's address, which P then holds; P calls the routine and @P is that
  code again, equal to @Q and to the routine's address, not to a value Q is given later; P = Q of functions calls both
  and compares their results; nil's code is nil; a const parameter's, a field's and an element's; given to a parameter;
  chained (Q := @P). The code kept in a Pointer and called back through a typecast. }
type
  TProc0 = procedure;
  TFunc0 = function: Integer;
  TFunc1 = function(X: Integer): Integer;
  TRec = record
    Proc: TProc0;
  end;

procedure Show; begin WriteLn('Show') end;
procedure Other; begin WriteLn('Other') end;
function Seven: Integer; begin WriteLn('Seven'); Result := 7 end;
function Twice(X: Integer): Integer; begin Result := X * 2 end;

procedure Take(P: TProc0);
begin
  P;
end;

procedure TakeConst(const Q: TProc0);
var
  P: TProc0;
begin
  P := @Q;
  P;
  WriteLn(@P = @Q, ' ', @P = @Show);
end;

var
  P, Q: TProc0;
  F, G: TFunc0;
  F1, G1: TFunc1;
  R: TRec;
  Ptr: Pointer;
  Arr: array[0..1] of TProc0;

begin
  Q := Show;
  P := @Q;
  P;
  WriteLn(@P = @Q, ' ', @P = @Show, ' ', @Q = @Show);
  WriteLn(Assigned(P), ' ', @P <> nil);
  Ptr := @P;
  WriteLn(Ptr = @Show, ' ', Ptr = @Q);
  TProc0(Ptr)();
  Q := Other;
  WriteLn(@P = @Q);
  P;
  G := Seven;
  F := @G;
  WriteLn(F = G);
  WriteLn(F);
  WriteLn(@F = @G, ' ', @F = @Seven);
  G1 := Twice;
  F1 := @G1;
  WriteLn(F1(21), ' ', @F1 = @G1, ' ', @F1 = @Twice);
  Ptr := @F1;
  WriteLn(TFunc1(Ptr)(5));
  Q := nil;
  P := @Q;
  WriteLn(Assigned(P), ' ', @P = nil);
  Q := Show;
  R.Proc := @Q;
  R.Proc;
  WriteLn(@R.Proc = @Q);
  Arr[0] := @Q;
  Arr[1] := @R.Proc;
  Arr[1];
  WriteLn(@Arr[0] = @Arr[1], ' ', @Arr[0] = @Show);
  Take(@Q);
  TakeConst(Show);
  P := @Q;
  Q := @P;
  Q;
  WriteLn(@Q = @Show);
end.

(* Output:
Show
TRUE TRUE TRUE
TRUE TRUE
TRUE TRUE
Show
FALSE
Show
Seven
Seven
TRUE
Seven
7
TRUE TRUE
42 TRUE TRUE
10
FALSE TRUE
Show
TRUE
Show
TRUE TRUE
Show
Show
TRUE TRUE
Show
TRUE
*)
