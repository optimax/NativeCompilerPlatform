program ErroneousTypeArguments;

{$APPTYPE CONSOLE}

{ A var or out parameter of an undeclared type, and a variable of one given to a var parameter, as dcc64 37.0 reports
  them (TO-DO-PAS "Native Pascal: E2033 Naming 'erroneous type' for a Parameter of an Undeclared Type", its probes), each
  on dcc64's line: a variable of a known type given to one is E2033 naming 'erroneous type' first, a variable of an
  undeclared type given to a var Integer E2033 'Integer and erroneous type', both undeclared nothing; an open array of
  one E2010 'array of erroneous type'; a constant or an expression E2197; a const or value parameter of one takes any
  value. A type in error that has a name is named (TBad). }

type
  TBad = array[1..'z'] of Integer;
  TCls = class
    procedure M(var X: TMissing5);
  end;

procedure TakeV(var X: TMissing); begin end;
procedure TakeO(out X: TMissing2); begin end;
procedure TakeC(const X: TMissing3); begin end;
procedure TakeP(X: TMissing4); begin end;
procedure TakeB(var X: TBad); begin end;
procedure TakeI(var X: Integer); begin end;
procedure TakeArr(var X: array of TMissing7); begin end;
procedure TCls.M(var X: TMissing5); begin end;

procedure InRoutine(P: TMissing9);
var
  N: Integer;
begin
  TakeI(P);
  TakeV(N);
end;

var
  I: Integer;
  S: string;
  B: TBad;
  L: TMissing8;
  O: TCls;
  A: array of Integer;
  R: record F: Integer; end;
begin
  TakeV(I);
  TakeV(S);
  TakeV(5);
  TakeO(I);
  TakeC(I);
  TakeP(I);
  TakeB(I);
  TakeI(L);
  TakeV(L);
  O.M(I);
  TakeArr(A);
  TakeV(R.F);
  TakeV(A);
  TakeV(O);
  TakeV(nil);
  TakeV(I + 1);
end.
