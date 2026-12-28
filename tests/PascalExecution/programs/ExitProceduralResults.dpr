program ExitProceduralResults;
{ Exit's value in a function of a procedural result (TO-DO-PAS "Native Pascal: Exit of a Routine's Name in a Function
  Returning a Procedural Type"), as dcc64 37.0 takes it: a function's name whose result is of the type is its call, and
  so is a procedural variable of a function of that result; a routine's address, nil and an anonymous method are the
  result's (the corpus's ExitProceduralValues holds the errors). The output is dcc64's. }

{$APPTYPE CONSOLE}

type
  TF = function: Integer;
  TR = reference to function: Integer;

function G: Integer;
begin
  Result := 7;
end;

function GF: TF;
begin
  Result := G;
end;

var
  FF: function: TF;
  F: TF;
  R: TR;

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
  Exit(function: Integer begin Result := 9; end);
end;

begin
  FF := GF;
  F := ExitResultFunction();
  WriteLn(F);
  F := ExitResultVariable();
  WriteLn(F);
  F := ExitAddress();
  WriteLn(F);
  F := ExitNil();
  WriteLn(Assigned(F));
  R := ExitAnonymous();
  WriteLn(R());
end.

(* Output:
7
7
7
FALSE
9
*)
