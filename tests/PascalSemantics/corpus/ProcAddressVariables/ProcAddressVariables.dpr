program ProcAddressVariables;
{ @F of a procedural variable is the variable seen as a Pointer, as dcc64 37.0 takes it (TO-DO-PAS "Native Pascal: E2197
  for a Constant Object Given as a var Argument"): an assignment's target, a var, out and untyped var argument and a
  typecast that Inc takes, of a variable, a record's field and a method pointer. The address of a variable of any other
  type, and of a typed constant under the J- switch, is a value: E2064 as a target, E2197 as a var argument. }

{$APPTYPE CONSOLE}

type
  TProc = procedure;
  TRec = record
    F: TProc;
  end;

procedure Show;
begin
end;

procedure TakeVar(var X: Pointer);
begin
end;

procedure TakeUntyped(var X);
begin
end;

procedure TakeOut(out X: Pointer);
begin
end;

const
  C: TProc = nil;

var
  F: TProc;
  I: Integer;
  P: Pointer;
  R: TRec;
  M: procedure of object;
begin
  P := @Show;
  @F := P;
  @R.F := P;
  @M := P;
  TakeVar(@F);
  TakeUntyped(@F);
  TakeOut(@R.F);
  Inc(PByte(@F));
  @I := P;
  @P := P;
  @C := P;
  TakeVar(@I);
  TakeVar(@C);
end.
