program HelperMethodAddresses;
{ A helper's method's address as a Pointer (TO-DO-PAS "Native Pascal: A Helper's Method's Address as a Pointer"), as dcc64
  37.0 gives it: a class helper's method named through its class (@TFoo.HM), its code, called with the object first; a
  helper's static method however named (@TFoo.HSM, @O.HSM, @TRec.RHSM, @R.RHSM, @Integer.Zero, @I.Zero), a routine's; a
  record helper's method (@TRec.RHM, @TRec.RHF) and a type helper's (@Integer.Twice, @Integer.Bump, @string.Len2), code
  that takes Self first, the extended value's address, so that Bump changes the variable; equal for one method however
  named; and a TMethod whose code is a record or type helper's method's address and whose data is the value's, called
  through a method pointer. }

{$APPTYPE CONSOLE}

type
  TFoo = class
    N: Integer;
  end;

  THelp = class helper for TFoo
    procedure HM(X: Integer);
    class procedure HCM(X: Integer);
    class procedure HSM(X: Integer); static;
    class function HSS(const T: string): string; static;
  end;

  TRec = record
    A: Integer;
  end;

  TRecHelp = record helper for TRec
    procedure RHM(X: Integer);
    function RHF(X: Integer): Integer;
    class procedure RHSM(X: Integer); static;
  end;

  TIntHelp = record helper for Integer
    function Twice: Integer;
    procedure Bump(K: Integer);
    class function Zero: Integer; static;
  end;

  TStrHelp = record helper for string
    function Len2: Integer;
  end;

  TProcI = procedure(X: Integer);
  TFnS = function(const T: string): string;
  TFn0 = function: Integer;
  TRecProc = procedure(Self: Pointer; X: Integer);
  TRecFn = function(Self: Pointer; X: Integer): Integer;
  TSelfFn = function(Self: Pointer): Integer;
  TSelfProc = procedure(Self: Pointer; K: Integer);
  TObjProc = procedure(Self: TObject; X: Integer);
  TRHM = procedure(X: Integer) of object;

procedure THelp.HM(X: Integer); begin Writeln('HM ', N, ' ', X); end;
class procedure THelp.HCM(X: Integer); begin Writeln('HCM ', X); end;
class procedure THelp.HSM(X: Integer); begin Writeln('HSM ', X); end;
class function THelp.HSS(const T: string): string; begin Result := 'HSS ' + T; end;
procedure TRecHelp.RHM(X: Integer); begin Writeln('RHM ', A, ' ', X); end;
function TRecHelp.RHF(X: Integer): Integer; begin Result := A * 10 + X; end;
class procedure TRecHelp.RHSM(X: Integer); begin Writeln('RHSM ', X); end;
function TIntHelp.Twice: Integer; begin Result := Self * 2; end;
procedure TIntHelp.Bump(K: Integer); begin Self := Self + K; end;
class function TIntHelp.Zero: Integer; begin Result := 0; end;
function TStrHelp.Len2: Integer; begin Result := Length(Self) * 2; end;

var
  P, Q: Pointer;
  O: TFoo;
  R: TRec;
  I: Integer;
  S: string;
  M: TMethod;
begin
  O := TFoo.Create;
  O.N := 7;
  R.A := 4;
  I := 21;
  S := 'abc';
  P := @TFoo.HM;
  TObjProc(P)(O, 1);
  P := @TFoo.HSM;
  TProcI(P)(2);
  P := @O.HSM;
  TProcI(P)(3);
  P := @TFoo.HSS;
  Writeln(TFnS(P)('x'));
  P := @TRec.RHM;
  TRecProc(P)(@R, 5);
  P := @TRec.RHF;
  Writeln(TRecFn(P)(@R, 6));
  P := @TRec.RHSM;
  TProcI(P)(7);
  P := @R.RHSM;
  TProcI(P)(8);
  P := @Integer.Twice;
  Writeln(TSelfFn(P)(@I));
  P := @Integer.Bump;
  TSelfProc(P)(@I, 4);
  Writeln(I);
  P := @Integer.Zero;
  Writeln(TFn0(P)());
  P := @I.Zero;
  Writeln(TFn0(P)());
  P := @string.Len2;
  Writeln(TSelfFn(P)(@S));
  Q := @TRec.RHM;
  Writeln(P <> Q, ' ', Q = @TRec.RHM, ' ', Addr(TRec.RHM) = Q);
  M.Code := @TRec.RHM;
  M.Data := @R;
  TRHM(M)(9);
  M.Code := @Integer.Bump;
  M.Data := @I;
  TRHM(M)(100);
  Writeln(I);
end.

(* Output:
HM 7 1
HSM 2
HSM 3
HSS x
RHM 4 5
46
RHSM 7
RHSM 8
42
25
0
0
6
TRUE TRUE TRUE
RHM 4 9
125
*)
