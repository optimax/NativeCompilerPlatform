program ParenthesizedMethodAddresses;
{ @ and Addr of a routine's name in parentheses, and a helper's type before a member's name, as dcc64 37.0 reports them
  (TO-DO-PAS "Native Pascal: @ of a Parenthesized Method and of a Helper's Method"): (Q) is Q's call, E2035 where none of
  its overloads is called without arguments, E2076 for an instance method named through its type, else E2036, a call
  being no variable; THelp.M is E2671 whatever M is, called or addressed. The legal cases beside them: a variable in
  parentheses, a helper's method named through an object or the type it extends, static ones through a value. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    procedure M(X: Integer);
    procedure M0;
    function F0: Integer;
    function F1(X: Integer): Integer;
    function F2(X, Y: Integer): Integer;
    procedure Over(X: Integer); overload;
    procedure Over; overload;
    class procedure CM(X: Integer);
    class procedure SM(X: Integer); static;
    procedure V; virtual;
  end;

  TRec = record
    A: Integer;
    procedure RM;
    function RF: Integer;
    class procedure RSM; static;
  end;

  THelp = class helper for TFoo
    procedure HM;
    procedure HM1(X: Integer);
    class procedure HCM;
    class procedure HSM; static;
    class function HSF: Integer; static;
  end;

  TRecHelp = record helper for TRec
    procedure RHM;
    class procedure RHSM; static;
  end;

  TIntHelp = record helper for Integer
    function Twice: Integer;
    class function Zero: Integer; static;
  end;

  TProcI = procedure(X: Integer);
  TMeth = procedure(X: Integer) of object;

procedure TFoo.M(X: Integer); begin end;
procedure TFoo.M0; begin end;
function TFoo.F0: Integer; begin Result := 1; end;
function TFoo.F1(X: Integer): Integer; begin Result := X; end;
function TFoo.F2(X, Y: Integer): Integer; begin Result := X + Y; end;
procedure TFoo.Over(X: Integer); begin end;
procedure TFoo.Over; begin end;
class procedure TFoo.CM(X: Integer); begin end;
class procedure TFoo.SM(X: Integer); begin end;
procedure TFoo.V; begin end;
procedure TRec.RM; begin end;
function TRec.RF: Integer; begin Result := A; end;
class procedure TRec.RSM; begin end;
procedure THelp.HM; begin end;
procedure THelp.HM1(X: Integer); begin end;
class procedure THelp.HCM; begin end;
class procedure THelp.HSM; begin end;
class function THelp.HSF: Integer; begin Result := 2; end;
procedure TRecHelp.RHM; begin end;
class procedure TRecHelp.RHSM; begin end;
function TIntHelp.Twice: Integer; begin Result := Self * 2; end;
class function TIntHelp.Zero: Integer; begin Result := 0; end;

procedure Show(X: Integer); begin end;
procedure Show0; begin end;
function Ret0: Integer; begin Result := 0; end;

var
  P: Pointer;
  O: TFoo;
  R: TRec;
  I: Integer;
  PI: TProcI;
  MM: TMeth;
begin
  O := TFoo.Create;
  // A routine's name in parentheses: its call.
  P := @(O.M);
  P := @(O.M0);
  P := @(O.F0);
  P := @(O.F1);
  P := @(O.F2);
  P := @(O.Over);
  P := @(O.CM);
  P := @(O.SM);
  P := @(TFoo.M);
  P := @(TFoo.M0);
  P := @(TFoo.SM);
  P := @(Show);
  P := @(Show0);
  P := @(Ret0);
  P := @((O.M));
  P := Addr((O.M));
  P := Addr((Show));
  PI := @(Show);
  MM := @(O.M);
  P := @(R.RM);
  P := @(TRec.RM);
  P := @(TRec.RF);
  P := @(R.RF);
  P := @(TRec.RSM);
  P := @(O.HM);
  P := @(O.HSM);
  P := @(TFoo.HSM);
  P := @(I.Twice);
  P := @(Integer.Zero);
  // A helper's type before a member's name.
  P := @THelp.HM;
  P := @THelp.HM1;
  P := @THelp.HCM;
  P := @THelp.HSM;
  P := @TRecHelp.RHM;
  P := @TRecHelp.RHSM;
  P := @TIntHelp.Twice;
  P := Addr(THelp.HM);
  P := @(THelp.HM);
  THelp.HSM;
  THelp.HCM;
  I := THelp.HSF;
  I := TIntHelp.Zero;
  // A helper's method named through a value, not static: E2036 (MethodAddressErrors).
  P := @O.HM;
  P := @R.RHM;
  // Legal: a variable in parentheses, a helper's methods through the type it extends, static ones through a value.
  P := @(O);
  P := @(R);
  P := @((R.A));
  P := @O.HSM;
  P := @R.RHSM;
  P := @TFoo.HM;
  P := @TFoo.HSM;
  P := @TRec.RHSM;
  PI := @Show;
  I := Integer.Zero;
end.
