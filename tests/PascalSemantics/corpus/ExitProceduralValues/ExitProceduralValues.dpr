program ExitProceduralValues;

{ Exit's value in a function of a procedural result, as dcc64 37.0 reads it (TO-DO-PAS "Native Pascal: Exit of a Routine's
  Name in a Function Returning a Procedural Type"): as where a type takes no procedural value, so that a routine's name, a
  nested routine's, a method's, a procedural variable, a pointer's target and a typecast to a procedural type are their
  call: E2010 naming the result's type and the call's result's ('Integer', 'string'), 'procedure, untyped pointer or
  untyped parameter' for a procedure's, E2035 for a function of parameters; a function whose result is of the type, a
  routine's address, nil and an anonymous method are the result's, as Result := G takes G. }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TFS = function: string;
  TP = procedure;
  TFA = function(X: Integer): Integer;
  TR = reference to function: Integer;
  TRP = reference to procedure;
  TM = function: Integer of object;
  TObj = class
    function M: Integer;
    procedure MP;
    class function CM: Integer; static;
  end;

function TObj.M: Integer;
begin
  Result := 1;
end;

procedure TObj.MP;
begin
end;

class function TObj.CM: Integer;
begin
  Result := 1;
end;

function G: Integer;
begin
  Result := 1;
end;

function GS: string;
begin
  Result := '';
end;

function GA(X: Integer): Integer;
begin
  Result := X;
end;

procedure P0;
begin
end;

function GF: TF;
begin
  Result := G;
end;

var
  FV: TF;
  PV: TP;
  RV: TR;
  MV: TM;
  FF: function: TF;
  PF: ^TF;
  O: TObj;

function ResultOfG: TF;
begin
  Result := G;
end;

function ExitG: TF;
begin
  Exit(G);
end;

function ExitNested: TF;

  function L3: Integer;
  begin
    Result := 3;
  end;

begin
  Exit(L3);
end;

function ExitProcedure: TP;
begin
  Exit(P0);
end;

function ExitWithParameters: TFA;
begin
  Exit(GA);
end;

function ExitOtherSignature: TFA;
begin
  Exit(G);
end;

function ExitVariable: TF;
begin
  Exit(FV);
end;

function ExitString: TF;
begin
  Exit(GS);
end;

function ExitReference: TR;
begin
  Exit(G);
end;

function ExitReferenceVariable: TR;
begin
  Exit(RV);
end;

function ExitMethod: TM;
begin
  Exit(O.M);
end;

function ExitMethodVariable: TM;
begin
  Exit(MV);
end;

function ExitProcedureVariable: TP;
begin
  Exit(PV);
end;

function ExitMethodProcedure: TP;
begin
  Exit(O.MP);
end;

function ExitClassMethod: TF;
begin
  Exit(TObj.CM);
end;

function ExitTarget: TF;
begin
  Exit(PF^);
end;

function ExitTypecast: TF;
begin
  Exit(TF(@G));
end;

function ExitProcedureReference: TRP;
begin
  Exit(P0);
end;

function ExitResultFunction: TF;
begin
  Exit(GF);
end;

function ExitResultVariable: TF;
begin
  Exit(FF);
end;

function ExitAddress: TF;
begin
  Exit(@G);
end;

function ExitNil: TF;
begin
  Exit(nil);
end;

function ExitAnonymous: TR;
begin
  Exit(function: Integer begin Result := 1; end);
end;

function ExitAnonymousProcedure: TRP;
begin
  Exit(procedure begin end);
end;

begin
end.
