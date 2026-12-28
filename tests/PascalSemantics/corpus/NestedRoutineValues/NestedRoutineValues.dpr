program NestedRoutineValues;

{ A nested routine's name given as a procedural value (TO-DO-PAS "Native Pascal: E2094 for a Nested Routine Given as a
  Procedural Value"), as dcc64 37.0 reports it: E2094 where a plain procedural type takes it, assigned (to a variable, a
  field, a property, a function's result), as an argument (of the overload chosen too), as an open array's element, as
  a dynamic array's element of a procedure; nothing for a reference to type, after @, nor where a function's call is
  given (a dynamic array's element, an overload of an Integer); a procedural type that does not take it E2009 or E2010 as
  for any routine; (Local) and TF(Local) its call. }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TP = procedure;
  TPN = procedure(N: Integer);
  TRF = reference to function: Integer;
  TMF = function: Integer of object;

  TC = class
    FF: TF;
    procedure M;
    property PF: TF read FF write FF;
  end;

procedure TakeF(F: TF); begin end;
procedure TakeP(P: TP); begin end;
procedure TakeRF(F: TRF); begin end;
procedure TakeFs(const A: array of TF); begin end;
procedure TakeDF(A: TArray<TF>); begin end;
procedure TakePtr(P: Pointer); begin end;
procedure TakeMF(F: TMF); begin end;
procedure TakeOv(F: TF); overload; begin end;
procedure TakeOv(N: Integer); overload; begin end;
procedure TakeOv2(F: TF); overload; begin end;
procedure TakeOv2(P: TP); overload; begin end;

procedure TC.M;
  function InM: Integer;
  begin
    Result := 2;
  end;
var
  F: TF;
begin
  F := InM;
  FF := InM;
  PF := InM;
  TakeF(InM);
end;

function GetF: TF;
  function L2: Integer;
  begin
    Result := 3;
  end;
begin
  Result := L2;
end;

procedure Outer;
var
  F: TF;
  P: TP;
  RF: TRF;
  AF: TArray<TF>;
  AP: TArray<TP>;
  Ptr: Pointer;
  N: Integer;
  C: TC;

  function Local: Integer;

    function Inner: Integer;
    begin
      Result := 4;
    end;

  var
    G: TF;
  begin
    G := Inner;
    G := Local;
    Result := 1;
  end;

  procedure LocalP;
  begin
  end;

  procedure LocalN(N: Integer);
  begin
  end;

begin
  F := Local;
  P := LocalP;
  TakeF(Local);
  TakeP(LocalP);
  TakeRF(Local);
  RF := Local;
  TakeFs([Local]);
  TakeDF([Local]);
  AF := [Local];
  AP := [LocalP];
  F := @Local;
  Ptr := @Local;
  TakePtr(@Local);
  TakeF(@Local);
  TakeMF(Local);
  TakeOv(Local);
  TakeOv2(LocalP);
  F := TF(@Local);
  if Assigned(@Local) then WriteLn;
  N := Local;
  TakeP(LocalN);
  F := TF(Local);
  TakeF((Local));
  if @F = @Local then WriteLn;
  C.FF := Local;
  TakeOv2(Local);
end;

begin
  Outer;
end.
