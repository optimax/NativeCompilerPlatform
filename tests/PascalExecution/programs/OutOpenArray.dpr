program OutOpenArray;

{ An open array given to an out parameter, its elements cleared by the caller before the call as dcc64 37.0's caller
  clears them (TO-DO-PAS "Native Pascal: An out Open Array's Elements Before the Call"), from the first, each as an out
  variable is: strings emptied, interfaces released, a record's string field emptied and its integer kept, integers not
  touched; a static array's, a dynamic array's. }

{$APPTYPE CONSOLE}

uses
  System.SysUtils;

type
  IFoo = interface
    ['{8B3C4D5E-3333-4444-8555-B66677778888}']
    function N: Integer;
  end;

  TFoo = class(TInterfacedObject, IFoo)
    FN: Integer;
    constructor Create(AN: Integer);
    destructor Destroy; override;
    function N: Integer;
  end;

  TManaged = record
    N: Integer;
    class operator Initialize(out R: TManaged);
    class operator Finalize(var R: TManaged);
  end;

  TPair = record
    S: string;
    K: Integer;
  end;

constructor TFoo.Create(AN: Integer);
begin
  inherited Create;
  FN := AN;
end;

destructor TFoo.Destroy;
begin
  WriteLn('destroy ', FN);
  inherited;
end;

function TFoo.N: Integer;
begin
  Result := FN;
end;

class operator TManaged.Initialize(out R: TManaged);
begin
  WriteLn('initialize');
  R.N := 0;
end;

class operator TManaged.Finalize(var R: TManaged);
begin
  WriteLn('finalize ', R.N);
end;

procedure Manageds(out A: array of TManaged);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    WriteLn('managed ', I, ' ', A[I].N);
end;

procedure Strings(out A: array of string);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    WriteLn('in ', I, ' [', A[I], ']');
  A[0] := 'set';
end;

procedure Interfaces(out A: array of IFoo);
var
  I: Integer;
begin
  WriteLn('interfaces called');
  for I := 0 to High(A) do
    WriteLn('in ', I, ' ', A[I] <> nil);
end;

procedure Pairs(out A: array of TPair);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    WriteLn('pair ', I, ' [', A[I].S, '] ', A[I].K);
end;

procedure Integers(out A: array of Integer);
var
  I: Integer;
begin
  for I := 0 to High(A) do
    WriteLn('int ', I, ' ', A[I]);
end;

var
  S: array[0..2] of string;
  D: TArray<string>;
  F: array[0..1] of IFoo;
  P: array[0..1] of TPair;
  N: array[0..1] of Integer;
  M: array[0..1] of TManaged;
begin
  S[0] := 'a';
  S[1] := 'b';
  S[2] := 'c';
  Strings(S);
  WriteLn('after ', S[0], ' [', S[1], '] [', S[2], ']');
  D := ['x', 'y'];
  Strings(D);
  WriteLn('dynamic ', D[0], ' [', D[1], ']');
  F[0] := TFoo.Create(1);
  F[1] := TFoo.Create(2);
  Interfaces(F);
  WriteLn('after interfaces');
  P[0].S := 'p';
  P[0].K := 5;
  P[1].S := 'q';
  P[1].K := 6;
  Pairs(P);
  N[0] := 7;
  N[1] := 8;
  Integers(N);
  M[0].N := 11;
  M[1].N := 12;
  Manageds(M);
  WriteLn('done');
end.

(* Output:
initialize
initialize
in 0 []
in 1 []
in 2 []
after set [] []
in 0 []
in 1 []
dynamic set []
destroy 1
destroy 2
interfaces called
in 0 FALSE
in 1 FALSE
after interfaces
pair 0 [] 5
pair 1 [] 6
int 0 7
int 1 8
finalize 11
finalize 12
initialize
initialize
managed 0 0
managed 1 0
done
finalize 0
finalize 0
*)
