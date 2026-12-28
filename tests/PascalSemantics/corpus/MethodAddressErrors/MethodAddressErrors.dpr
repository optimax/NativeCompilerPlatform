program MethodAddressErrors;

{ The address of a method named through a value (TO-DO-PAS "Native Pascal: E2036 for an Object's Method's Address Given
  to a Procedural Parameter"), on dcc64 37.0's lines: @ or Addr of a method that is not static, named through an object,
  Self, a class reference variable, a record, a with statement's object, or bare inside a method, is E2036 wherever it
  goes: an argument of any parameter (a plain procedural type, const, a method pointer, a Pointer, untyped const, var), a
  procedural variable, a method pointer, a Pointer. Named through its type (@TFoo.M, a virtual method's too, a record's
  method's) it is the method's code, and a static method's address is legal however it is named, as a routine's is.
  Written for these checks. }

type
  TProcI = procedure(X: Integer);
  TMeth = procedure(X: Integer) of object;

  TFoo = class
    procedure M(X: Integer);
    procedure V(X: Integer); virtual;
    class procedure CM(X: Integer);
    class procedure SM(X: Integer); static;
    procedure Test;
    class procedure ClassTest;
  end;

  TClassFoo = class of TFoo;

  TRec = record
    A: Integer;
    procedure RM;
  end;

procedure TFoo.M(X: Integer); begin end;
procedure TFoo.V(X: Integer); begin end;
class procedure TFoo.CM(X: Integer); begin end;
class procedure TFoo.SM(X: Integer); begin end;
procedure TRec.RM; begin end;
procedure PI(X: Integer); begin end;
procedure Take(P: TProcI); begin end;
procedure TakeConst(const P: TProcI); begin end;
procedure TakeM(P: TMeth); begin end;
procedure TakePtr(P: Pointer); begin end;
procedure TakeVar(var P: TProcI); begin end;
procedure TakeUntyped(const P); begin end;

procedure TFoo.Test;
var
  P: Pointer;
begin
  P := @M;
  P := @Self.M;
  P := @V;
  P := @CM;
  P := @SM;
  P := @TFoo.M;
  P := Addr(M);
  Writeln(P <> nil);
end;

class procedure TFoo.ClassTest;
var
  P: Pointer;
begin
  P := @CM;
  P := @Self.CM;
  P := @SM;
  Writeln(P <> nil);
end;

var
  AI: TProcI;
  AM: TMeth;
  P: Pointer;
  O: TFoo;
  C: TClassFoo;
  R: TRec;
begin
  O := TFoo.Create;
  C := TFoo;
  // Arguments.
  Take(@O.M);
  Take(@O.CM);
  TakeConst(@O.M);
  TakeM(@O.M);
  TakePtr(@O.M);
  TakeUntyped(@O.M);
  TakeVar(@O.M);
  Take(@TFoo.CM);
  Take(@TFoo.SM);
  Take(@TFoo.M);
  Take(@PI);
  TakePtr(@TFoo.M);
  // Assignments.
  AI := @O.M;
  AI := @O.CM;
  AM := @O.M;
  P := @O.M;
  P := @O.V;
  P := @C.CM;
  P := @R.RM;
  P := Addr(O.M);
  with O do
    P := @M;
  P := @O.Free;
  AI := @TFoo.M;
  P := @TFoo.M;
  P := @TFoo.V;
  P := @TRec.RM;
  P := @O.SM;
  P := @TObject.Free;
  Writeln(P <> nil);
end.
