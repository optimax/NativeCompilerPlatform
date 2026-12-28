program CodeAddressesFolded;

{ Code addresses where the linker folds identical code (TO-DO-PAS "Native Pascal: Code Addresses Under Identical Code
  Folding"): routines, methods and overrides of the same body keep addresses of their own wherever a program takes or
  compares them, as with Delphi: procedural values and their addresses, published methods found by name and their
  names found by address, a table of codes and names, method pointers' codes, and overrides of the same body reached
  through their objects. }

{$APPTYPE CONSOLE}

type
  {$M+}
  TFirst = class
  public
    procedure Idle;
  published
    procedure Click(Sender: TObject);
    procedure Change(Sender: TObject);
  end;

  TSecond = class
  public
    procedure Idle;
  published
    procedure Press(Sender: TObject);
  end;
  {$M-}

  TBase = class
    function Run(X: Integer): Integer; virtual;
  end;

  TLeft = class(TBase)
    function Run(X: Integer): Integer; override;
  end;

  TRight = class(TBase)
    function Run(X: Integer): Integer; override;
  end;

  TNotifyEvent = procedure(Sender: TObject) of object;
  TIntEvent = function(X: Integer): Integer of object;
  TIntFunc = function(X: Integer): Integer;

  TPair = record
    Code: Pointer;
    Name: string;
  end;

procedure TFirst.Idle;
begin
end;

procedure TFirst.Click(Sender: TObject);
begin
end;

procedure TFirst.Change(Sender: TObject);
begin
end;

procedure TSecond.Idle;
begin
end;

procedure TSecond.Press(Sender: TObject);
begin
end;

function TBase.Run(X: Integer): Integer;
begin
  Result := X + 1;
end;

function TLeft.Run(X: Integer): Integer;
begin
  Result := X * 5 - 2;
end;

function TRight.Run(X: Integer): Integer;
begin
  Result := X * 5 - 2;
end;

function R1(X: Integer): Integer;
begin
  Result := X * 7 + 3;
end;

function R2(X: Integer): Integer;
begin
  Result := X * 7 + 3;
end;

function Overrides(O: TBase): Boolean;
var
  E: TIntEvent;
begin
  E := O.Run;
  Result := TMethod(E).Code <> @TBase.Run;
end;

var
  A: TFirst;
  B: TSecond;
  L, R, N: TBase;
  P1, P2, P3: Pointer;
  Pairs: array[0..1] of TPair;
  Handler, Other: TNotifyEvent;
  LeftRun, RightRun, LeftAgain: TIntEvent;
  F, G, H: TIntFunc;
begin
  F := R1;
  G := R2;
  H := R1;
  Writeln(@F = @G, ' ', @F = @H, ' ', F(2), ' ', G(2));
  A := TFirst.Create;
  B := TSecond.Create;
  Writeln(A.MethodName(A.MethodAddress('Click')));
  Writeln(A.MethodName(A.MethodAddress('Change')));
  Writeln(B.MethodName(B.MethodAddress('Press')));
  Writeln(A.MethodName(@TFirst.Click), ' ', A.MethodName(@TFirst.Change), ' ', B.MethodName(@TSecond.Press));
  Writeln(B.MethodName(@TFirst.Click) = '', ' ', A.MethodName(@TSecond.Press) = '');
  Writeln(@TFirst.Click = @TSecond.Press, ' ', @TFirst.Click = @TFirst.Change, ' ', @TFirst.Click = @TFirst.Click);
  P1 := @R1;
  P2 := @R2;
  P3 := @R1;
  Writeln(P1 = P2, ' ', P1 = P3);
  Pairs[0].Code := @R1;
  Pairs[0].Name := 'R1';
  Pairs[1].Code := @R2;
  Pairs[1].Name := 'R2';
  if Pairs[0].Code = P2 then Writeln(Pairs[0].Name) else Writeln(Pairs[1].Name);
  Handler := A.Click;
  Other := A.Change;
  Writeln(@Handler = @Other, ' ', A.MethodName(TMethod(Handler).Code), ' ', A.MethodName(TMethod(Other).Code));
  L := TLeft.Create;
  R := TRight.Create;
  N := TBase.Create;
  LeftRun := L.Run;
  RightRun := R.Run;
  LeftAgain := L.Run;
  Writeln(TMethod(LeftRun).Code = TMethod(RightRun).Code, ' ', TMethod(LeftRun).Code = TMethod(LeftAgain).Code, ' ',
    LeftRun(3), ' ', RightRun(3));
  Writeln(Overrides(L), ' ', Overrides(R), ' ', Overrides(N));
  A.Idle;
  B.Idle;
  Writeln(R1(1), ' ', R2(1), ' ', N.Run(1));
  A.Free;
  B.Free;
  L.Free;
  R.Free;
  N.Free;
end.

(* Output:
FALSE TRUE 17 17
Click
Change
Press
Click Change Press
TRUE TRUE
FALSE FALSE TRUE
FALSE TRUE
R2
FALSE Click Change
FALSE TRUE 13 13
TRUE TRUE FALSE
10 10 2
*)
