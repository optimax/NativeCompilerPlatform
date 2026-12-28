program NotVariableArgs;
{ A value that is no variable given as a var, out or untyped var argument (TO-DO-PAS "Native Pascal: E2197 for a
  Constant Object Given as a var Argument"), E2197 on dcc64 37.0's lines: an expression, a call with and without
  parentheses, a System routine's result, a typecast to a type of another size, a property, a true constant, a string
  literal and a join, nil and an address. A variable's typecast to a type of its size is the variable; Inc of a
  constant, an expression, a call and a property is E2064. }

{$APPTYPE CONSOLE}

type
  TObj = class
  private
    FN: Integer;
    function GetN: Integer;
  public
    property N: Integer read FN write FN;
    property M: Integer read GetN;
  end;

function TObj.GetN: Integer;
begin
  Result := FN;
end;

function GetInt: Integer;
begin
  Result := 1;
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

procedure TakeVarP(var P: Pointer);
begin
end;

procedure TakeUntyped(var X);
begin
end;

const
  K = 5;
  KS = 'abc';

var
  X: Integer;
  B: Byte;
  O: TObj;
  S: string;
  P: Pointer;
begin
  TakeVar(X + 1);
  TakeVar(Abs(X));
  TakeVar(GetInt);
  TakeVar(GetInt());
  TakeVar(Byte(X));
  TakeVar(Integer(B));
  TakeVar(O.N);
  TakeVar(O.M);
  TakeVar(K);
  TakeOut(K);
  TakeVarStr(KS);
  TakeVarStr('x');
  TakeVarStr(S + 'x');
  TakeVarP(nil);
  TakeVarP(@X);
  TakeUntyped(5);
  TakeUntyped(X + 1);
  TakeUntyped(GetInt);
  TakeUntyped(O.N);
  TakeVar(Ord(X));
  TakeVar(Integer(X));
  TakeOut(X + 1);
  Inc(K);
  Inc(X + 1);
  Inc(GetInt);
  Inc(O.N);
end.
