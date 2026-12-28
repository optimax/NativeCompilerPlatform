program GenericProceduralArguments;

{$APPTYPE CONSOLE}

{ A routine's name given to a generic method's parameter of a generic procedural type's instance of its type parameter
  (TFunc<T>, TProc<T>, TPredicate<T>, a declared function, procedure, method pointer or reference to type of T) gives no
  type argument and is E2010 naming the parameter's type and the routine as dcc64 37.0 names a routine given as a value
  (TO-DO-PAS "Native Pascal: A Function Given to a TFunc<T> Parameter Named 'Procedure' in E2010", its probes), each on
  dcc64's line: 'Procedure' for a function, a procedure, an overloaded or a nested routine, whatever its parameters, also
  where another argument gives the type parameter; 'Procedure of object' for a method, a class method named through its
  type too; a precompiled unit's routine by its name ('Randomize', 'Random', 'TObject.Create'). A call ((Five), Five()) or
  an address (@Five) is a value of its type; an anonymous method gives nothing, E2531; Fn<Integer>(Five) takes it. }

uses System.SysUtils;

type
  TMyFunc<T> = function: T;
  TMyProc<T> = procedure(X: T);
  TMyMeth<T> = function: T of object;
  TMyRef<T> = reference to function(X: T): T;
  TC = class
    function MF: Integer;
    procedure MP(X: Integer);
    class function CF: Integer;
  end;
  TU = class
    class procedure Fn<T>(F: TFunc<T>);
    class procedure Pr<T>(P: TProc<T>);
    class procedure MyF<T>(F: TMyFunc<T>);
    class procedure MyP<T>(P: TMyProc<T>);
    class procedure MyM<T>(M: TMyMeth<T>);
    class procedure MyR<T>(R: TMyRef<T>);
    class procedure Pred1<T>(P: TPredicate<T>);
    class procedure Two<T>(F: TFunc<T>; X: T);
  end;

function TC.MF: Integer; begin Result := 1; end;
procedure TC.MP(X: Integer); begin end;
class function TC.CF: Integer; begin Result := 2; end;
class procedure TU.Fn<T>(F: TFunc<T>); begin end;
class procedure TU.Pr<T>(P: TProc<T>); begin end;
class procedure TU.MyF<T>(F: TMyFunc<T>); begin end;
class procedure TU.MyP<T>(P: TMyProc<T>); begin end;
class procedure TU.MyM<T>(M: TMyMeth<T>); begin end;
class procedure TU.MyR<T>(R: TMyRef<T>); begin end;
class procedure TU.Pred1<T>(P: TPredicate<T>); begin end;
class procedure TU.Two<T>(F: TFunc<T>; X: T); begin end;

function Five: Integer; begin Result := 5; end;
function Name: string; begin Result := 'x'; end;
procedure Proc; begin end;
procedure ProcI(X: Integer); begin end;
function Add(A, B: Integer): Integer; begin Result := A + B; end;
function Sq(X: Integer): Integer; begin Result := X * X; end;
function Ovl: Integer; overload; begin Result := 1; end;
function Ovl(X: Integer): Integer; overload; begin Result := X; end;

procedure Outer;
  function Local: Integer; begin Result := 1; end;
begin
  TU.Fn(Local);
end;

var
  C: TC;
  FI: TFunc<Integer>;
  PI: TProc<Integer>;
begin
  TU.Fn(Five);
  TU.Fn(Name);
  TU.Fn(Proc);
  TU.Fn(ProcI);
  TU.Fn(Add);
  TU.Fn(C.MF);
  TU.Fn(C.MP);
  TU.Fn(TC.CF);
  TU.Fn(function: Integer begin Result := 1; end);
  TU.Pr(ProcI);
  TU.Pr(Five);
  TU.Pr(Proc);
  TU.Pr(C.MP);
  TU.Pr(procedure(X: Integer) begin end);
  TU.MyF(Five);
  TU.MyF(Proc);
  TU.MyP(ProcI);
  TU.MyP(Five);
  TU.MyM(C.MF);
  TU.MyM(Five);
  TU.MyR(Sq);
  TU.MyR(Five);
  TU.Pred1(Five);
  TU.Fn(FI);
  TU.Pr(PI);
  TU.Fn(5);
  TU.Fn(nil);
  TU.Two(Five, 3);
  TU.Two(Sq, 3);
  TU.Fn<Integer>(Five);
  TU.Fn(Randomize);
  TU.Fn(Random);
  TU.Fn(Ovl);
  TU.Fn(@Five);
  TU.Fn((Five));
  TU.Fn(Five());
  TU.Fn(TObject.Create);
  TU.Fn(C.Free);
end.
