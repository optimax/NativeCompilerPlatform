program ConventionsBeforeOfObject;

{ A method pointer type with calling conventions between its parameters and of object (procedure(X: Integer) cdecl of
  object), as dcc64 37.0 takes it: the type's convention the last of those before of object and after it, a method's the
  last of its own, varargs none; a method of another convention given to it E2009 "Calling conventions differ". (TO-DO-PAS
  "Native Pascal: A Calling Convention Before of object in a Procedural Type, as dcc64", its probes.) }

{$APPTYPE CONSOLE}

type
  TC = procedure(X: Integer) cdecl of object;
  TLast = procedure(X: Integer) cdecl stdcall of object;
  TAfter = procedure(X: Integer) cdecl of object; stdcall;
  TSafe = procedure(X: Integer) safecall of object;
  TPascal = procedure(X: Integer) pascal of object;
  TVarArgs = procedure(X: Integer) varargs of object;

  TThing = class
    procedure GoC(X: Integer); cdecl;
    procedure GoS(X: Integer); stdcall;
    procedure GoR(X: Integer);
    procedure GoSC(X: Integer); stdcall; cdecl;
  end;

procedure TThing.GoC(X: Integer);
begin
end;

procedure TThing.GoS(X: Integer);
begin
end;

procedure TThing.GoR(X: Integer);
begin
end;

procedure TThing.GoSC(X: Integer);
begin
end;

procedure Take(M: TC);
begin
end;

var
  T: TThing;
  C: TC;
  L: TLast;
  A: TAfter;
  Safe: TSafe;
  P: TPascal;
  V: TVarArgs;
  M: procedure(X: Integer) stdcall of object;
begin
  T := TThing.Create;
  C := T.GoC;
  C := T.GoS;
  C := T.GoR;
  C := T.GoSC;
  L := T.GoS;
  L := T.GoC;
  A := T.GoS;
  A := T.GoC;
  Safe := T.GoR;
  P := T.GoR;
  V := T.GoR;
  V := T.GoC;
  M := T.GoS;
  M := T.GoC;
  Take(T.GoC);
  Take(T.GoS);
  C(1);
  L(2);
  A(3);
  Safe(4);
  P(5);
  V(6);
  M(7);
  T.Free;
end.
