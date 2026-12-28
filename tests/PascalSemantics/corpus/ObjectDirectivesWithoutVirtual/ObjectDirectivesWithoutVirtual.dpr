program ObjectDirectivesWithoutVirtual;
{ message, static, abstract and final on an old-style object type's method that does not take them (TO-DO-PAS "Native
  Pascal: message, static, abstract and final Without virtual in an Object Method"), on dcc64 37.0's lines and with its
  codes. abstract and final want a virtual method (E2167, E2351 at the directive). static wants a class method that is not
  virtual (E2376): once on a method that is no class method, once more on one that is virtual too, once on a virtual class
  method. message wants a procedure of one var or out parameter that is no class method (E2138 at message). E2037 and
  E2376 are errors of the method's symbol: dcc64 reports the first at the line of the method's name, each later one where
  its reading is (a directive, or the token after the method's directives, where it finds another calling convention than
  the ancestor's). An abstract method that is not virtual is abstract all the same (E2136 at its body), and the methods
  given static are left without one (E2065). A message method in an object type takes a second constant, message 5; 6;
  (TO-DO-PAS "Native Pascal: An Object Message Method's Second Constant"), so that E2029 Expression expected but 'END'
  found follows each message method here. Written for these checks. }

{$APPTYPE CONSOLE}

type
  TDirectives = object
    procedure A1; abstract;
    procedure A2; stdcall; abstract;
    procedure F1; final;
    procedure F2; cdecl; final;
    procedure S1; static;
    class procedure S2; static;
    procedure S3; virtual; static;
    procedure S4; static; static;
    class procedure S5; virtual; static;
    procedure V1; virtual; abstract;
    procedure V2; virtual; final;
  end;

  TNoParameter = object
    procedure M; message 1;
  end;

  TValue = object
    procedure M(A: Integer); message 2;
  end;

  TFunction = object
    function M(var A): Integer; message 3;
  end;

  TClassMethod = object
    class procedure M(var A); message 4;
  end;

  TBase = object
    procedure W; virtual;
    procedure C; virtual;
  end;

  TDer = object(TBase)
    procedure W;
      static;
    procedure C;
      virtual;
      static;
      stdcall;
    procedure N;
  end;

procedure TDirectives.A1; begin end;
procedure TDirectives.A2; begin end;
procedure TDirectives.F1; begin end;
procedure TDirectives.F2; begin end;
class procedure TDirectives.S2; begin end;
procedure TDirectives.V2; begin end;

procedure TNoParameter.M; begin end;
procedure TValue.M(A: Integer); begin end;
function TFunction.M(var A): Integer; begin M := 0; end;
class procedure TClassMethod.M(var A); begin end;

procedure TBase.W; begin end;
procedure TBase.C; begin end;
procedure TDer.N; begin end;

begin
end.
