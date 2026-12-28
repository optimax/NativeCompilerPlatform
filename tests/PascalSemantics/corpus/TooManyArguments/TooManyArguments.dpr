program TooManyArguments;

{ More arguments than a call's routines take (TO-DO-PAS "Native Pascal: E2034 for Too Many Arguments"), as dcc64 37.0
  reports them: E2034 at each argument beyond the most parameters any of the routines has, overloaded or not (Random's,
  a method's, a constructor's, a class method's, an interface's, inherited's, a procedural value's, a method pointer's
  and a method reference's), none of those arguments bound (an undeclared name among them reported nothing), and the
  call resolved with the others: a routine that is not overloaded has its arguments checked first (E2010), overloads
  whose counts the arguments fall between are E2250, and a routine that is not overloaded given too few a wrong argument's
  error alone, not E2035. }

{$APPTYPE CONSOLE}

type
  TProcI = procedure(X: Integer);
  TMeth = procedure(X: Integer) of object;
  TRef = reference to procedure(X: Integer);

  TFoo = class
    procedure M(X: Integer); overload;
    procedure M; overload;
    procedure S(X: Integer); virtual;
    constructor Create(X: Integer); overload;
    constructor Create; overload;
    class procedure CM(X: Integer); overload;
    class procedure CM(const X: string); overload;
  end;

  TChild = class(TFoo)
    procedure S(X: Integer); override;
  end;

  IBar = interface
    procedure M(X: Integer); overload;
    procedure M; overload;
    procedure S(X: Integer);
  end;

procedure TFoo.M(X: Integer); begin end;
procedure TFoo.M; begin end;
procedure TFoo.S(X: Integer); begin end;
constructor TFoo.Create(X: Integer); begin end;
constructor TFoo.Create; begin end;
class procedure TFoo.CM(X: Integer); begin end;
class procedure TFoo.CM(const X: string); begin end;

procedure TChild.S(X: Integer);
begin
  inherited S(X,
    X);
end;

procedure Ov(A: Integer); overload; begin end;
procedure Ov(A, B: Integer); overload; begin end;
procedure Mix(A: Integer); overload; begin end;
procedure Mix(A, B, C: Integer); overload; begin end;
procedure Def(A: Integer; B: Integer = 0); overload; begin end;
procedure Def(const A: string); overload; begin end;
procedure Single(A: Integer); begin end;
procedure Pair(A, B: Integer); begin end;

var
  F: TFoo;
  B: IBar;
  P: TProcI;
  MP: TMeth;
  R: TRef;
  I: Integer;

begin
  Random(1, 2);
  I := Random(1, 2);
  Ov(1, 2, 3);
  Ov(1,
    2,
    3,
    4);
  Mix(1, 2);
  Mix(1, 2, 3, 4);
  Def(1, 2, 3);
  Single(1, 2);
  Single(1,
    2 +
    3);
  F.M(1, 2);
  F.S(1, 2);
  F := TFoo.Create(1, 2);
  TFoo.CM(1, 2);
  B.M(1, 2);
  B.S(1, 2);
  P(1, 2);
  MP(1, 2);
  R(1, 2);
  Ov(1, 2, Missing1);
  Ov(Missing2,
    2,
    3);
  Pair(
    1,
    'a',
    3);
  Pair('a');
  WriteLn(I);
end.
