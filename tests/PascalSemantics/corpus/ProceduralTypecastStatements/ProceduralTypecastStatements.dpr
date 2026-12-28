program ProceduralTypecastStatements;

{ A typecast to a procedural type as a statement is its call without arguments, as dcc64 37.0 calls it (TO-DO-PAS "Native
  Pascal: A Typecast of an Untyped Pointer's Dereference to a Procedural Type"): a reference to type's is E2014, a
  signature's of parameters without defaults E2035, of a variable, an untyped pointer's dereference and a Pointer alike, on
  dcc64's lines; a signature without parameters, or of defaults only, is called. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TProc0 = procedure;
  TProc1 = procedure(X: Integer);
  TFunc1 = function(X: Integer): Integer;
  TRef0 = reference to procedure;
  TNotify1 = procedure(X: Integer) of object;
  TProcD = procedure(X: Integer = 1);

var
  P: TProc0;
  P1: TProc1;
  F1: TFunc1;
  R: TRef0;
  N1: TNotify1;
  PD: TProcD;
  Ptr: Pointer;
  Code: Pointer;

begin
  TRef0(R);
  TRef0(Ptr^);
  TRef0(Code);
  TProc1(Code);
  TProc1(P1);
  TFunc1(F1);
  TNotify1(N1);
  TProc1(Ptr^);
  TProcD(PD);
  TProcD(Code);
  TProc0(P);
  TProc0(Ptr^);
end.
