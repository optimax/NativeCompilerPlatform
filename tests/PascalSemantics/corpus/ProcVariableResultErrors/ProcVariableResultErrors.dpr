program ProcVariableResultErrors;

{ A procedural value read where its call is taken (TO-DO-PAS "Native Pascal: A Function's Procedural Variable Read as
  Its Result"), on dcc64 37.0's lines: an untyped Pointer assigned a procedure's variable (E2010, the value named as
  dcc64 names it), a function's of another result (E2010) and a function's of parameters (E2035); a Pointer variable
  given for a var parameter (E2033); a typecast to a type that is no procedural type, record or static array of a
  procedural value of parameters, a method's among them (E2035), and of a procedure's (E2089). TMethod(N) and TRec8(E)
  take the variable itself. }

uses Classes;

type
  TProc0 = procedure;
  TGetInt = function: Integer;
  TPtrOf = function(N: Integer): Pointer;
  TRec8 = record P: Pointer; end;

procedure Nothing;
begin
end;

function Seven: Integer;
begin
  Result := 7;
end;

function PtrOf(N: Integer): Pointer;
begin
  Result := nil;
end;

procedure TakeVar(var P: Pointer);
begin
end;

var
  E: TProc0;
  G: TGetInt;
  Q: TPtrOf;
  N: TNotifyEvent;
  P: Pointer;
  F2: function: Pointer;
  M: TMethod;
  R: TRec8;
begin
  E := Nothing;
  G := Seven;
  Q := PtrOf;
  N := nil;
  F2 := nil;
  P := E;
  P := G;
  P := Q;
  TakeVar(F2);
  P := Pointer(Q);
  P := Pointer(N);
  P := Pointer(E);
  P := PChar(E);
  M := TMethod(N);
  R := TRec8(E);
end.
