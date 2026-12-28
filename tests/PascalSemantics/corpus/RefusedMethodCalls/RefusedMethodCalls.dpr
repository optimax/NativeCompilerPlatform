program RefusedMethodCalls;

{$APPTYPE CONSOLE}

// Calls of a type's methods where one was refused for an earlier one's key (E2252), as dcc64 37.0 takes them (TO-DO-PAS
// "Native Pascal: A Method Refused With E2252 Still Among a Call's Overloads"): the refused method is one of the call's
// overloads, E2251 where it ties, the first of those that tie the call's (its result checked), a method refused for
// another key (E2254, E2267) none; a call's overloads in dcc64's order, which its related methods' lines show where flood
// control leaves its E2251 out: the first declared, then the others from the last back, a more visible one in front.
// dcc64's lines. Written for these checks.

type
  IShow = interface
    procedure C1(X: Integer); overload;
    procedure C1(X: Integer); overload;
  end;

  TC = class
    procedure M(X: Integer); overload;
    procedure M(X: Integer); overload;
    function F(X: Integer): Integer; overload;
    function F(X: Integer): string; overload;
    procedure P(X: Integer); overload;
    procedure P(var X: Integer); overload;
    procedure Q(X: Integer); overload;
    procedure Q(X: string); overload;
    procedure Q(X: string); overload;
    procedure A1;
    procedure A1(X: Integer);
    procedure A2(X: Integer);
    procedure A2(X: string); overload;
    procedure A3(X: Integer); overload;
    procedure A3(X: Integer);
    class procedure K(X: Integer); overload;
    procedure K(X: Integer); overload;
    procedure W(A: Integer = 0); overload;
    procedure W(A: string = ''); overload;
    procedure W(A: Double = 0); overload;
  end;

  TV = class
  private
    procedure V(A: Integer = 0); overload;
  public
    procedure V(A: string = ''); overload;
    procedure U;
  end;

procedure TC.M(X: Integer); begin end;
function TC.F(X: Integer): Integer; begin Result := 0; end;
procedure TC.P(X: Integer); begin end;
procedure TC.Q(X: Integer); begin end;
procedure TC.Q(X: string); begin end;
procedure TC.A1; begin end;
procedure TC.A2(X: Integer); begin end;
procedure TC.A3(X: Integer); begin end;
class procedure TC.K(X: Integer); begin end;
procedure TC.W(A: Integer); begin end;
procedure TC.W(A: string); begin end;
procedure TC.W(A: Double); begin end;

procedure TV.V(A: Integer); begin end;
procedure TV.V(A: string); begin end;
procedure TV.U;
var
  I: Integer;
begin
  V(1);
  V();
  I := 'a';V();
end;

procedure W(A: Integer = 0); overload; begin end;
procedure W(A: string = ''); overload; begin end;
procedure W(A: Double = 0); overload; begin end;

var
  C: TC;
  S: IShow;
  I: Integer;
  T: string;

begin
  C.M(1);
  I := C.F(1);
  T := C.F(1);
  C.P(I);
  C.P(1);
  C.Q('a');
  C.A1(5);
  C.A2('a');
  C.A3(1);
  C.K(1);
  TC.K(1);
  S.C1(1);
  I := 'a';C.Q('a');
  I := 'a';C.M(1);
  I := 'a';C.W();
  I := 'a';W();
end.
