program ProcedureValueRecordNames;

{ A procedure's value named alone, assigned to a record (an old-style object, TGUID) or a dynamic array, or given to a
  dynamic array's parameter, which dcc64 37.0 does not call there: E2010 naming its type (TO-DO-PAS "Native Pascal: A
  Procedural Variable Named Alone Given to a Record"): a procedural variable, field, property, element or pointer's
  target of a procedure, of parameters too, by its type's name ('Procedure', 'Procedure of object', 'TProc1'), a typecast
  to one; a routine's name of a procedure that is not overloaded 'Procedure', a method's 'Procedure of object' (a class
  method's too; a static one's and an instance method's named through its type 'Procedure'). A function's value is its
  call (E2035 where it needs arguments), and a call, a value in parentheses, overloads, an interface's method, a record's
  parameter and other types call a procedure's ('procedure, untyped pointer or untyped parameter', E2035). Written for
  these checks. }

{$APPTYPE CONSOLE}

type
  TRec = record
    X: Integer;
    procedure RM;
  end;
  TDyn = array of Integer;
  TArr = array[0..1] of Integer;
  TOld = object X: Integer; end;
  TProc0 = procedure;
  TProc1 = procedure(X: Integer);
  TFunc0 = function: Integer;
  TFunc1 = function(X: Integer): Integer;
  TMeth0 = procedure of object;
  TMeth1 = procedure(X: Integer) of object;
  TMFunc0 = function: Integer of object;
  TRef0 = reference to procedure;
  TRef1 = reference to procedure(X: Integer);
  TRefF0 = reference to function: Integer;
  TObj = class
    FP: TProc1;
    FR: TRec;
    procedure M0;
    procedure M1(X: Integer);
    class procedure CM;
    class procedure SM; static;
    function F1(X: Integer): Integer;
    property P: TProc1 read FP;
    property RP: TRec read FR write FR;
  end;
  IFoo = interface
    procedure IM;
  end;
  THold = record
    R: TRec;
  end;

procedure TRec.RM; begin end;
procedure TObj.M0; begin end;
procedure TObj.M1(X: Integer); begin end;
class procedure TObj.CM; begin end;
class procedure TObj.SM; begin end;
function TObj.F1(X: Integer): Integer; begin Result := X; end;

procedure Proc0; begin end;
procedure Proc1(X: Integer); begin end;
procedure ProcD(X: Integer = 0); begin end;
procedure Ov; overload; begin end;
procedure Ov(X: Integer); overload; begin end;
function Fn1(X: Integer): Integer; begin Result := X; end;
function FnD(X: Integer = 0): Integer; begin Result := X; end;
function GetProc: TProc1; begin Result := nil; end;

procedure TakeRec(R: TRec); begin end;
procedure TakeDyn(D: TDyn); begin end;
procedure TakeConstDyn(const D: TDyn); begin end;

function GiveRec: TRec;
var
  PA: procedure;
begin
  Result := PA;
  Exit(PA);
end;

procedure Nested;
  procedure Inner; begin end;
var
  R: TRec;
begin
  R := Inner;
end;

var
  R: TRec;
  D: TDyn;
  A: TArr;
  OO: TOld;
  G: TGUID;
  O: TObj;
  F: IFoo;
  H: THold;
  I: Integer;
  S: string;
  PA: procedure;
  PB: procedure(X: Integer);
  PD: procedure(X: Integer = 0);
  F0: function: Integer;
  MA: procedure of object;
  MB: procedure(X: Integer) of object;
  NP0: TProc0;
  NP1: TProc1;
  NF0: TFunc0;
  NF1: TFunc1;
  NM0: TMeth0;
  NM1: TMeth1;
  NMF0: TMFunc0;
  NR0: TRef0;
  NR1: TRef1;
  NRF0: TRefF0;
  AP: array[0..1] of TProc1;
  PP: ^TProc1;
  AR: array[0..1] of TRec;
begin
  R := PA;
  R := PB;
  R := PD;
  R := F0;
  R := MA;
  R := MB;
  R := NP0;
  R := NP1;
  R := NF0;
  R := NF1;
  R := NM0;
  R := NM1;
  R := NMF0;
  R := NR0;
  R := NR1;
  R := NRF0;
  R := O.FP;
  R := O.P;
  R := AP[0];
  R := PP^;
  R := TProc0(PA);
  R := TProc1(PA);
  R := TProc0(nil);
  R := GetProc;
  R := PA();
  R := (PA);
  R := Proc0;
  R := Proc1;
  R := ProcD;
  R := O.M0;
  R := O.M1;
  R := O.CM;
  R := TObj.CM;
  R := TObj.SM;
  R := TObj.M0;
  R := R.RM;
  R := O.F1;
  R := F.IM;
  R := Ov;
  R := Fn1;
  R := FnD;
  H.R := PA;
  O.RP := PA;
  AR[0] := PB;
  with H do R := MA;
  OO := PA;
  OO := PB;
  G := PA;
  G := MB;
  D := PA;
  D := PB;
  D := MA;
  D := Proc1;
  D := O.M0;
  D := Ov;
  TakeDyn(PA);
  TakeDyn(PB);
  TakeDyn(MA);
  TakeDyn(O.M0);
  TakeDyn(Proc1);
  TakeConstDyn(PA);
  TakeRec(PA);
  TakeRec(PB);
  TakeRec(MA);
  TakeRec(O.M0);
  TakeRec(Ov);
  A := PA;
  A := PB;
  I := PA;
  I := PB;
  I := MB;
  I := NR1;
  S := PB;
  S := NR0;
end.
