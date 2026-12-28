program ProceduralOperators;

{ Procedural values beside an operator, as dcc64 37.0 takes them (TO-DO-PAS "Native Pascal: A Procedural Variable Beside
  an Operator as dcc64" and "Native Pascal: Procedural Values Compared Without @ as dcc64 Refuses Them"): a procedural
  variable, field, property, element or typecast, and a method's procedural result named through a value (O.GetF), are
  called there, = and <> included: of a parameterless procedure no value (P = Q E2015, P = nil E2008, 1 + P E2008), of
  parameters a call without them (PA = nil, M = N, 1 + FA, not PA: E2035), of a parameterless function its result
  (F = G, F = 1, MF = 1 compare the results; F = nil E2015). A function's result of a procedural type (GetP, GetP(),
  FPr's result, TFoo.CGetF, a method's bare name) is not called: E2008 for + and a comparison (GetP = nil, GetP = GetP),
  E2010 naming a string beside it, E2015 for in and other operators; = and <> of a reference to a routine's result and
  nil compare them. @P = @Q, @P = nil, @M = @N, @R = nil, @P = Ptr and Assigned(P) compare the values; @(P) and Addr((P))
  are the call in parentheses (E2036, E2035 for one of parameters). }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure;
  TProc1 = procedure(X: Integer);
  TFunc0 = function: Integer;
  TFunc1 = function(X: Integer): Integer;
  TFuncProc = function: TProc0;
  TMeth0 = procedure of object;
  TMeth1 = procedure(X: Integer) of object;
  TMFunc0 = function: Integer of object;
  TRef0 = reference to procedure;
  TRef1 = reference to procedure(X: Integer);
  TRefF0 = reference to function: Integer;

  TFoo = class
    FP: TProc0;
    FPA: TProc1;
    function GetPP: TProc0;
    function GetPA: TProc1;
    function GetF: TFunc0;
    function GetM: TMeth0;
    class function CGetF: TFunc0;
    procedure Test;
    property PP: TProc0 read FP;
  end;

function TFoo.GetPP: TProc0; begin Result := nil; end;
function TFoo.GetPA: TProc1; begin Result := nil; end;
function TFoo.GetF: TFunc0; begin Result := nil; end;
function TFoo.GetM: TMeth0; begin Result := nil; end;
class function TFoo.CGetF: TFunc0; begin Result := nil; end;

procedure Q0; begin end;
function G0: Integer; begin Result := 0; end;
function GetP: TProc0; begin Result := nil; end;
function GetPA: TProc1; begin Result := nil; end;
function GetF: TFunc0; begin Result := nil; end;
function GetR: TRef0; begin Result := nil; end;
function GetRF: TRefF0; begin Result := nil; end;

var
  B: Boolean;
  I: Integer;
  S: string;
  St: set of Byte;
  Ptr: Pointer;
  O: TFoo;
  P, P2: TProc0;
  PA, PA2: TProc1;
  F, F2: TFunc0;
  FA: TFunc1;
  FPr: TFuncProc;
  M, M2: TMeth0;
  MA, MA2: TMeth1;
  MF: TMFunc0;
  R, R2: TRef0;
  RA: TRef1;
  RF, RF2: TRefF0;
  Arr: array[0..1] of TProc0;

procedure TFoo.Test;
begin
  B := GetF = 1;
  B := Self.GetF = 1;
  B := GetPP = nil;
  B := FP = nil;
end;

begin
  B := P = P2;
  B := P <> P2;
  B := P = nil;
  B := nil = P;
  B := P <> nil;
  B := PA = PA2;
  B := PA = nil;
  B := F = F2;
  B := F = 1;
  B := F = nil;
  B := FA = nil;
  B := M = M2;
  B := M = nil;
  B := MA = MA2;
  B := MA = nil;
  B := MF = 1;
  B := R = R2;
  B := R = nil;
  B := RA = nil;
  B := RF = RF2;
  B := RF = nil;
  B := P = Q0;
  B := Q0 = P;
  B := P = 1;
  B := P = S;
  B := P < P2;
  I := 1 + P;
  I := 1 + F;
  I := 1 + FA;
  I := FA + 1;
  I := -FA;
  I := -P;
  B := not PA;
  B := O.FP = nil;
  B := O.FPA = nil;
  B := O.PP = nil;
  B := Arr[0] = nil;
  B := (P) = nil;
  B := TProc0(Ptr) = nil;
  B := TFunc0(Ptr) = 1;
  I := TFunc0(Ptr);
  I := TProc0(Ptr);
  I := TProc1(Ptr);
  B := @P = @P2;
  B := @P <> nil;
  B := @P = @Q0;
  B := @F = @F2;
  B := @PA = nil;
  B := @M = @M2;
  B := @M = nil;
  B := @MA = @MA2;
  B := @R = nil;
  B := @P = Ptr;
  B := @O.FP = nil;
  B := Assigned(P);
  B := Assigned(M);
  B := Assigned(R);
  B := @(P) = nil;
  B := @(PA) = nil;
  B := @(F) = nil;
  B := Addr((P)) = nil;
  B := GetP = nil;
  B := nil = GetP;
  B := GetP = GetP;
  B := GetP() = nil;
  B := GetPA = nil;
  B := GetF = 1;
  B := GetF() = 1;
  B := F = GetF;
  B := FPr = nil;
  B := FPr = FPr;
  I := FPr;
  B := GetP = P;
  B := GetP = Ptr;
  B := GetP = S;
  B := GetP in St;
  I := GetP + 1;
  I := GetP * 2;
  B := TFoo.CGetF = 1;
  B := GetR = nil;
  B := GetR <> nil;
  B := GetR = GetR;
  B := GetR = R;
  B := GetRF = 1;
  B := GetRF = nil;
  B := O.GetF = 1;
  B := O.GetF() = 1;
  B := O.CGetF = 1;
  B := O.GetPP = nil;
  B := O.GetPA = nil;
  B := O.GetM = O.GetM;
  B := O.GetM = M;
  I := O.GetF;
  I := O.GetPP;
  with O do B := GetF = 1;
  WriteLn(B, I, S);
end.
