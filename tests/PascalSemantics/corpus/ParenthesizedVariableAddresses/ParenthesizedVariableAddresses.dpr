program ParenthesizedVariableAddresses;
{ @ of a variable in parentheses, as dcc64 37.0 reports it (TO-DO-PAS "Native Pascal: @ of a Parenthesized Procedural
  Variable", settled by 6cde69e2c, "Native Pascal: @(FP) of a Function Variable"): a procedural variable or a method
  pointer in parentheses is its call, so @(F), @(R.F), @((F)) and @(M) are E2036 "Variable required" wherever they stand,
  as an assignment's target, a var, untyped or out argument, a value parameter's argument, an assignment's value, Inc's
  typecast and a comparison, where @F := P assigns the variable; @(I) of a variable of another type is its address, a
  value: E2064 as an assignment's target, E2197 as a var argument, taken as a value. On dcc64's lines and messages. }

{$APPTYPE CONSOLE}

type
  TProc = procedure;
  TRec = record
    F: TProc;
  end;

procedure Show;
begin
  WriteLn('show');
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

procedure TakeValue(X: Pointer);
begin
end;

var
  F: TProc;
  I: Integer;
  P: Pointer;
  R: TRec;
  M: procedure of object;
begin
  P := @Show;
  @(F) := P;
  @(R.F) := P;
  @((F)) := P;
  @(M) := P;
  @(I) := P;
  @(P) := P;
  TakeVar(@(F));
  TakeUntyped(@(F));
  TakeOut(@(R.F));
  TakeVar(@(I));
  TakeValue(@(F));
  TakeValue(@(I));
  P := @(F);
  P := @(I);
  P := @(R.F);
  Inc(PByte(@(F)));
  if @(F) = P then WriteLn('eq');
  @F := P;
  F;
end.
