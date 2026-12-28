program ConstObjectArgs;
{ A constant object given as a var or out argument (TO-DO-PAS "Native Pascal: E2197 for a Constant Object Given as a
  var Argument"), E2197 on dcc64 37.0's lines: a const parameter, its field, element and string and an open array's
  element; a function's result, its field, element and string; a typed constant under the J- switch, its field and
  element; a value a class operator converts and its field; a literal and an expression. Inc of the same parts is
  E2064, and an object's field reached through a function's result is a variable. }

{$APPTYPE CONSOLE}
{$J-}

type
  TRec = record
    X: Integer;
    S: string;
    A: array[0..1] of Integer;
  end;

  TWrap = record
    V: Integer;
    class operator Implicit(N: Integer): TWrap;
  end;

  TObj = class
    F: TRec;
  end;

class operator TWrap.Implicit(N: Integer): TWrap;
begin
  Result.V := N;
end;

function GetRec: TRec;
begin
  Result.X := 1;
end;

function GetObj: TObj;
begin
  Result := nil;
end;

procedure TakeVar(var N: Integer);
begin
end;

procedure TakeOut(out N: Integer);
begin
end;

procedure TakeVarStr(var S: string);
begin
end;

procedure TakeVarRec(var R: TRec);
begin
end;

procedure TakeVarWrap(var W: TWrap);
begin
end;

const
  CR: TRec = (X: 1; S: 'a'; A: (1, 2));
  CI: Integer = 5;
  CA: array[0..1] of Integer = (1, 2);

procedure WithConst(const R: TRec; const N: Integer; const A: array of Integer);
begin
  TakeVar(R.X);
  TakeOut(R.X);
  TakeVar(N);
  TakeOut(N);
  TakeVarRec(R);
  TakeVar(R.A[0]);
  TakeVar(A[0]);
  Inc(R.X);
  Inc(N);
  TakeVarStr(R.S);
end;

begin
  TakeVar(GetRec.X);
  TakeOut(GetRec.X);
  TakeVarRec(GetRec);
  TakeVarStr(GetRec.S);
  TakeVar(GetRec.A[1]);
  Inc(GetRec.X);
  TakeVar(CR.X);
  TakeOut(CR.X);
  TakeVar(CI);
  TakeOut(CI);
  TakeVarRec(CR);
  TakeVar(CA[0]);
  Inc(CR.X);
  Inc(CI);
  TakeVarWrap(TWrap(5));
  TakeVar(TWrap(5).V);
  TakeVar(GetObj.F.X);
  TakeVar(5);
  TakeVar(CI + 1);
end.
