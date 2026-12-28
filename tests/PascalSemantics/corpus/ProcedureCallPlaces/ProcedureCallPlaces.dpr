program ProcedureCallPlaces;

{ A procedure's call and a routine's name where Assigned, High and Low, with, raise, a typecast to a procedural type and
  Exit take them (TO-DO-PAS "Native Pascal: A Procedure's Call in Assigned, High, with, raise, a Typecast and Exit"), as
  dcc64 37.0 reports them: Assigned of a routine's name E2036, of a procedure's call E2008; High and Low of a procedure's
  call, name or procedural value E2008; with of one E2018; raise of one, and of any value that is no object, E2021; each of
  them of a routine's name or a procedural value of parameters E2035; a typecast of a routine's name or a procedure's call
  to a procedural type E2089, of a procedure's to Pointer too (of a routine of parameters E2035); Exit's value outside a
  function, in a procedure, a constructor, a destructor and a program's main block, E2025. The legal cases beside them.
  Each error on dcc64's line. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  TProc0 = procedure;
  TProc1 = procedure(A: Integer);
  TFunc0 = function: Integer;
  TFuncE = function: Exception;
  TMeth0 = procedure of object;
  TRef0 = reference to procedure;
  TClassE = class of Exception;

  TFoo = class
    constructor Create;
    destructor Destroy; override;
    procedure M;
    class procedure CM;
    function F: Integer;
    class function CF: Integer;
  end;

constructor TFoo.Create;
begin
  Exit(5);
end;

destructor TFoo.Destroy;
begin
  Exit(5);
end;

procedure TFoo.M; begin end;

class procedure TFoo.CM;
begin
  Exit(5);
end;

function TFoo.F: Integer; begin Result := 0; end;
class function TFoo.CF: Integer; begin Result := 0; end;

procedure Q; begin end;
procedure QA(A: Integer); begin end;
function F0: Integer; begin Result := 0; end;
function FE: Exception; begin Result := nil; end;
function FO: TFoo; begin Result := nil; end;

procedure InProc;
begin
  Exit(Q);
end;

procedure InProc5;
begin
  Exit(5);
end;

function Outer: Integer;
  procedure Inner;
  begin
    Exit(5);
  end;
begin
  Exit(5);
end;

var
  O: TFoo;
  PV: TProc0;
  P1: TProc1;
  FV: TFunc0;
  EV: TFuncE;
  MV: TMeth0;
  RV: TRef0;
  B: Boolean;
  I: Integer;
  P: Pointer;
  N: IInterface;
  CR: TClassE;
  V: Variant;

begin
  B := Assigned(Q);
  B := Assigned(Q());
  B := Assigned((Q));
  B := Assigned(O.M);
  B := Assigned(TFoo.CM);
  B := Assigned(Randomize);
  B := Assigned(QA);
  B := Assigned(F0);
  B := Assigned(O.F);
  B := Assigned(TFoo.CF);
  B := Assigned(FO);
  B := Assigned(FE);
  B := Assigned(TFoo.Create);
  B := Assigned(PV());
  B := Assigned(F0());
  B := Assigned(PV);
  B := Assigned(P1);
  B := Assigned(FV);
  B := Assigned(@Q);
  I := High(Q);
  I := High(Q());
  I := Low(Q);
  I := High(O.M);
  I := High(PV);
  I := High(QA);
  I := High(P1);
  I := High(F0);
  I := High(FV);
  I := SizeOf(Q);
  I := SizeOf(PV);
  with Q do ;
  with Q() do ;
  with O.M do ;
  with PV do ;
  with QA do ;
  with P1 do ;
  with Randomize do ;
  with F0 do ;
  with FV do ;
  with FO do ;
  raise Q;
  raise Q();
  raise O.M;
  raise PV;
  raise QA;
  raise P1;
  raise F0;
  raise F0();
  raise 5;
  raise 'abc';
  raise Exception;
  raise nil;
  raise N;
  raise CR;
  raise V;
  raise FE;
  raise EV;
  raise O;
  PV := TProc0(Q);
  PV := TProc0(Q());
  PV := TProc0((Q));
  PV := TProc0(O.M);
  PV := TProc0(QA);
  PV := TProc0(Randomize);
  PV := TProc0(F0);
  P1 := TProc1(Q);
  FV := TFunc0(Q);
  FV := TFunc0(F0);
  FV := TFunc0(O.F);
  EV := TFuncE(FE);
  MV := TMeth0(O.M);
  MV := TMeth0(Q);
  RV := TRef0(Q);
  P := Pointer(Q);
  P := Pointer(QA);
  PV := TProc0(PV);
  PV := TProc0(FV);
  FV := TFunc0(FV);
  PV := TProc0(P1);
  PV := TProc0(@Q);
  FV := TFunc0(@F0);
  I := Integer(F0);
  Exit(Q);
  Exit(5);
  Exit(Q());
  Exit(PV);
  Exit(QA);
end.
